using UnityEngine;

internal sealed class AudioSourceGain : MonoBehaviour
{
    private volatile float gain = 1f;

    public void SetGain(float value) => gain = value;

    private void OnAudioFilterRead(float[] samples, int channels)
    {
        float multiplier = gain;
        for (int i = 0; i < samples.Length; i++)
            samples[i] *= multiplier;
    }
}
