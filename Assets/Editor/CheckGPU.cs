using UnityEditor;
using UnityEngine;

public static class GPUChecker {

	[MenuItem("Tools/Check GPU")]
	private static void Check() {
		Debug.Log(SystemInfo.graphicsDeviceName);
		Debug.Log(SystemInfo.graphicsDeviceType);
		Debug.Log(SystemInfo.graphicsDeviceVersion);
	}

}