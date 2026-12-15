using System;
using UnityEngine;
using UnityEngine.UI;

public class FadeView : MonoBehaviour
{
    [SerializeField] private Image solid;
    [SerializeField] private float fadeTime = .5f;

    private float startAlpha;
    private float targetAlpha;
    private float elapsed;
    private bool isFading;
    private Action onComplete;

    public bool IsFading => isFading;

    // 화면이 밝아짐 (solid 알파 1 → 0)
    public void FadeIn(Action onComplete = null)
    {
        StartFade(1f, 0f, onComplete);
    }

    // 화면이 어두워짐 (solid 알파 0 → 1)
    public void FadeOut(Action onComplete = null)
    {
        StartFade(0f, 1f, onComplete);
    }

    private void StartFade(float from, float to, Action callback)
    {
        solid.enabled = true;
        solid.raycastTarget = true;          // 페이드 중 클릭 막기

        startAlpha = from;
        targetAlpha = to;
        elapsed = 0f;
        onComplete = callback;
        isFading = true;
        SetAlpha(from);                      // 생성 직후 시작 알파로 맞춤

        if (fadeTime <= 0f)
            Finish();
    }

    private void Update()
    {
        if (!isFading) return;

        // 씬 로드 직후 큰 프레임 시간이 한 번에 반영되지 않도록 제한
        elapsed += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
        float t = Mathf.Clamp01(elapsed / fadeTime);
        SetAlpha(Mathf.Lerp(startAlpha, targetAlpha, t));

        if (t >= 1f)
            Finish();
    }

    private void Finish()
    {
        isFading = false;
        SetAlpha(targetAlpha);

        Action callback = onComplete;
        onComplete = null;
        callback?.Invoke();

        // 밝아짐이 끝나면 스스로 삭제 (어두워짐은 씬 전환 시 자동 삭제)
        if (targetAlpha <= 0f)
            Destroy(gameObject);
    }

    private void SetAlpha(float alpha)
    {
        Color c = solid.color;
        c.a = alpha;
        solid.color = c;
    }
}