using FrameWork;
using UnityEngine;

public class SettingsSystem : FWSystem
{
    [SerializeField] FPSSettings fps;
    float timer;
    int frameCount;
    float timeAccum;

    public override void Init()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = fps.highFps;
    }

    public override void DeInit() { }

    public override void UpdateSystem()
    {
        //DynamicFPS();
    }

    void DynamicFPS()
    {
        timer += Time.unscaledDeltaTime;
        timeAccum += Time.unscaledDeltaTime;
        frameCount++;

        if (timer >= fps.checkInterval)
        {
            float avgMs = (timeAccum / frameCount) * 1000f;
            if (avgMs > fps.fpsThreshold && Application.targetFrameRate != fps.lowFps)
                Application.targetFrameRate = fps.lowFps;
            else if (avgMs <= fps.fpsThreshold && Application.targetFrameRate != fps.highFps)
                Application.targetFrameRate = fps.highFps;

            timer = 0f;
            timeAccum = 0f;
            frameCount = 0;
        }
    }

    [System.Serializable]
    private class FPSSettings
    {
        public int highFps = 60;
        public int lowFps = 30;
        public float checkInterval = 5f;
        public float fpsThreshold = 20f;
    }
}
