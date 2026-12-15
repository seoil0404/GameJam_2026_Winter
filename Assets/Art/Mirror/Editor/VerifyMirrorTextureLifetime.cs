using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

internal static class VerifyMirrorTextureLifetime
{
    private const string PathPrefix = "Temp/MirrorTextureLifetime";

    [InitializeOnLoadMethod]
    private static void Initialize() => EditorApplication.update += Poll;

    private static void Poll()
    {
        string request = PathPrefix + ".request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        File.Delete(request);
        if (!EditorApplication.isPlaying)
        {
            EditorApplication.EnterPlaymode();
            EditorApplication.playModeStateChanged += OnEnteredPlayMode;
        }
        else
        {
            Verify();
        }
    }

    private static void OnEnteredPlayMode(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode)
            return;

        EditorApplication.playModeStateChanged -= OnEnteredPlayMode;
        EditorApplication.delayCall += Verify;
    }

    private static void Verify()
    {
        var aTarget = new RenderTexture(512, 288, 24);
        var bTarget = new RenderTexture(640, 400, 24);
        var aResized = new RenderTexture(768, 432, 24);
        var a = MakeCamera("Reflection validation Game View", CameraType.Game);
        var b = MakeCamera("Reflection validation Scene View", CameraType.SceneView);
        string loggedException = null;
        void RecordLog(string message, string trace, LogType type)
        {
            if (type == LogType.Exception && trace.Contains("PlanarMirror"))
                loggedException = message + Environment.NewLine + trace;
        }

        Application.logMessageReceived += RecordLog;
        try
        {
            var front = GameObject.Find("Mutual Reflection Mirrors/Mirror A/Mirror A");
            var face = front.GetComponent<MeshRenderer>();
            RenderTexture firstGame = RenderAndRead(a, aTarget, face);
            RenderTexture firstScene = RenderAndRead(b, bTarget, face);
            Require(firstGame != firstScene, "Views share a reflection texture");
            for (int i = 0; i < 3; i++)
            {
                Require(RenderAndRead(a, aTarget, face) == firstGame, "Game view texture was replaced");
                Require(RenderAndRead(b, bTarget, face) == firstScene, "Scene view texture was replaced");
            }

            RenderTexture resized = RenderAndRead(a, aResized, face);
            Require(resized != firstGame && (!firstGame || !firstGame.IsCreated()), "Old Game view texture was not released");
            Require(RenderAndRead(b, bTarget, face) == firstScene, "Resize invalidated the other camera");
            UnityEngine.Object.DestroyImmediate(b.gameObject);
            Require(RenderAndRead(a, aResized, face) == resized, "Camera teardown invalidated the remaining camera");
            Require(!firstScene || !firstScene.IsCreated(), "Destroyed camera's reflection is still allocated");

            var mirror = front.GetComponentInParent<PlanarMirror>();
            mirror.enabled = false;
            Require(!resized || !resized.IsCreated(), "Disabled mirror still owns a reflection texture");
            mirror.enabled = true;
            RenderAndRead(a, aTarget, face);
            Require(loggedException == null, loggedException);
            File.WriteAllText(PathPrefix + ".result", $"PASS in Play Mode in {SceneManager.GetActiveScene().path}: alternating Game/Scene cameras, resolution changes, camera disposal, mirror disable/enable");
            var gameView = EditorWindow.GetWindow(typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView"));
            gameView.Focus();
            ScreenCapture.CaptureScreenshot(PathPrefix + ".png");
        }
        catch (Exception error)
        {
            File.WriteAllText(PathPrefix + ".result", error.ToString());
        }
        finally
        {
            Application.logMessageReceived -= RecordLog;
            if (a) UnityEngine.Object.DestroyImmediate(a.gameObject);
            if (b) UnityEngine.Object.DestroyImmediate(b.gameObject);
            UnityEngine.Object.DestroyImmediate(aTarget);
            UnityEngine.Object.DestroyImmediate(bTarget);
            UnityEngine.Object.DestroyImmediate(aResized);
        }
    }

    private static Camera MakeCamera(string name, CameraType type)
    {
        Camera source = Camera.main;
        var camera = new GameObject(name).AddComponent<Camera>();
        camera.CopyFrom(source);
        camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
        camera.enabled = false;
        camera.cameraType = type;
        return camera;
    }

    private static RenderTexture RenderAndRead(Camera camera, RenderTexture target, MeshRenderer face)
    {
        RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
        var properties = new MaterialPropertyBlock();
        face.GetPropertyBlock(properties);
        var texture = properties.GetTexture("_PlanarReflection") as RenderTexture;
        Require(properties.GetFloat("_PlanarValid") == 1 && texture && texture.IsCreated(), $"{camera.name} has no valid reflection");
        Require(texture.width == target.width / 2 && texture.height == target.height / 2, "Reflection size mismatch");
        return texture;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
