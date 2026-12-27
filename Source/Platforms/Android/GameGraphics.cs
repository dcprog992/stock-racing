using UnityEngine;

public static class GameGraphics
{
    public const string Key="Speedway.Graphics";
    public static int Level=>Mathf.Clamp(PlayerPrefs.GetInt(Key,1),0,2);
    public static string Name(int level)=>level==0?"МИНИМУМ":level==2?"УЛЬТРА":"СРЕДНЕ";
    public static void Set(int level){PlayerPrefs.SetInt(Key,Mathf.Clamp(level,0,2));PlayerPrefs.Save();Apply();}
    const string FrameLimitKey = "StockRacing.FrameLimit";
    const string CounterKey = "StockRacing.ShowFPS";
    public static int FrameLimit => Mathf.Clamp(PlayerPrefs.GetInt(FrameLimitKey,120)/30,1,4)*30;
    public static bool ShowFps { get; private set; }

    public static void SetFrameLimit(float step)
    {
        int fps = Mathf.Clamp(Mathf.RoundToInt(step),1,4)*30;
        PlayerPrefs.SetInt(FrameLimitKey,fps);
        ApplyFrameLimit();
    }

    // Keep an explicit lower cap. Prefer the fastest compatible cadence and
    // request the panel's real rate (e.g. 119.88 Hz), not a rounded mode ID.
    internal static float PreferredRate(int limit, float[] rates)
    {
        if (limit <= 60 || rates == null) return 0f;
        float chosen = 0f;
        int best = 60;
        foreach (float rate in rates)
        {
            if (!float.IsFinite(rate) || rate <= 0f) continue;
            int hz = (int)System.Math.Round(rate);
            int cadence = hz / System.Math.Max(1, (hz + limit - 1) / limit);
            if (cadence > best || (cadence == best && rate < chosen))
            {
                best = cadence;
                chosen = rate;
            }
        }
        return chosen;
    }

    internal static void ApplyFrameLimit()
    {
        int fps = FrameLimit;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = fps;
#if UNITY_ANDROID && !UNITY_EDITOR
        UnityEngine.Android.AndroidApplication.InvokeOnUIThread(() =>
        {
            try
            {
                var activity = UnityEngine.Android.AndroidApplication.currentActivity;
                if (activity == null) return;
                using var window = activity.Call<AndroidJavaObject>("getWindow");
                using var manager = activity.Call<AndroidJavaObject>("getWindowManager");
                using var display = manager.Call<AndroidJavaObject>("getDefaultDisplay");
                if (window == null || display == null) return;
                using var attributes = window.Call<AndroidJavaObject>("getAttributes");
                float preferred = PreferredRate(fps, display.Call<float[]>("getSupportedRefreshRates"));
                if (attributes.Get<float>("preferredRefreshRate") == preferred &&
                    attributes.Get<int>("preferredDisplayModeId") == 0) return;
                attributes.Set("preferredDisplayModeId", 0);
                attributes.Set("preferredRefreshRate", preferred);
                window.Call("setAttributes", attributes);
            }
            catch (AndroidJavaException e)
            {
                Debug.LogWarning("Display refresh request unavailable: " + e.Message);
            }
        });
#endif
    }

    public static void SetCounter(bool show)
    {
        ShowFps = show;
        PlayerPrefs.SetInt(CounterKey,show ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void Apply()
    {
        int q=Level;
        ApplyFrameLimit();
        ShowFps=PlayerPrefs.GetInt(CounterKey,0)!=0;
        QualitySettings.antiAliasing=q==0?0:q==1?2:4;
        QualitySettings.shadows=q==0?ShadowQuality.Disable:ShadowQuality.All;
        QualitySettings.shadowResolution=q==2?ShadowResolution.High:ShadowResolution.Medium;
        QualitySettings.shadowDistance=q==0?0:q==1?80:110;
        QualitySettings.shadowCascades=q==2?4:2;
        QualitySettings.pixelLightCount=q==0?0:q==1?1:3;
        QualitySettings.lodBias=q==0?.45f:q==1?.8f:1.5f;
        QualitySettings.globalTextureMipmapLimit=q==0?2:q==1?1:0;
        QualitySettings.realtimeReflectionProbes=false;
        QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;Texture.SetGlobalAnisotropicFilteringLimits(q==0?2:8,q==2?16:8);
        foreach(var cam in Object.FindObjectsByType<Camera>())
        {
            cam.depthTextureMode=DepthTextureMode.None;cam.allowHDR=q>0;cam.allowMSAA=q>0;
            if(cam.CompareTag("MainCamera"))cam.farClipPlane=PresentationSettings.DrawDistance;
        }
        MobileVisualRuntime.ApplyQuality();
    }
}
