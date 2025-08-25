// Attach this to a GameObject with a Text or TMP_Text component to display FPS.
// Supports both UnityEngine.UI.Text and TMPro.TMP_Text.

using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class FpsDisplay : MonoBehaviour
{
    [Header("Update")]
    public float updateInterval = 0.5f;

    [Header("Smoothing")]
    public int avgSampleCount = 100;

    float accumTime;
    int frames;
    float timeLeft;

    // Rolling average
    float[] samples;
    int index;
    int filled;

    TMP_Text tmpText;

    void Start()
    {
        tmpText = GetComponent<TMP_Text>();
        timeLeft = updateInterval;

        if (avgSampleCount < 1) avgSampleCount = 1;
        samples = new float[avgSampleCount];
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        timeLeft -= dt;
        accumTime += dt;
        frames++;

        float fpsInstant = 1f / dt;
        samples[index] = fpsInstant;
        index = (index + 1) % samples.Length;
        if (filled < samples.Length) filled++;
        if (timeLeft <= 0f)
        {
            float avg = 0f;
            for (int i = 0; i < filled; i++) avg += samples[i];
            avg /= Mathf.Max(1, filled);

            SetText(string.Format("{0:0} FPS (avg)", avg));
            timeLeft = updateInterval;
            accumTime = 0f;
            frames = 0;
        }
    }

    void SetText(string s)
    {
        if (tmpText != null) { tmpText.text = s; return; }
    }
}
