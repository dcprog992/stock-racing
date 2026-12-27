using UnityEngine;

// Preferences only. Runtime adapters live in PresentationRuntime and the corresponding systems.
public static class PresentationSettings
{
    const string Prefix="StockRacing.Presentation.";
    public static bool Minimap=>PlayerPrefs.GetInt(Prefix+"Minimap",1)!=0;
    public static bool RoundMap=>PlayerPrefs.GetInt(Prefix+"RoundMap",1)!=0;
    public static int MapZoom=>Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"MapZoom",1),0,2);
    public static float MapRange=>MapZoom==0?52:MapZoom==2?240:90;
    public static float RenderScale=>Mathf.Clamp(PlayerPrefs.GetFloat(Prefix+"RenderScale",1),.5f,1);
    public static float DrawDistance=>Mathf.Clamp(PlayerPrefs.GetFloat(Prefix+"DrawDistance",1400),600,2400);
    public static bool Particles=>PlayerPrefs.GetInt(Prefix+"Particles",1)!=0;
    public static CameraFollow.View DefaultCamera=>(CameraFollow.View)Mathf.Clamp(PlayerPrefs.GetInt(Prefix+"Camera",1),0,3);
    public static float CameraMotion=>Mathf.Clamp(PlayerPrefs.GetFloat(Prefix+"CameraMotion",1),0,1.5f);
    public static float TiltDeadzone=>Mathf.Clamp(PlayerPrefs.GetFloat(Prefix+"TiltDeadzone",FeatureConfig.Shared.tiltDeadzone),0,.15f);
    public static float EngineVolume=>Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"EngineVolume",1));
    public static float GearboxVolume=>Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"GearboxVolume",1));
    public static float TireVolume=>Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"TireVolume",1));
    public static float AmbienceVolume=>Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix+"AmbienceVolume",1));
    public static void Set(string key,bool value)=>PlayerPrefs.SetInt(Prefix+key,value?1:0);
    public static void Set(string key,int value)=>PlayerPrefs.SetInt(Prefix+key,value);
    public static void Set(string key,float value)=>PlayerPrefs.SetFloat(Prefix+key,value);
    public static void SetCamera(int value){Set("Camera",Mathf.Clamp(value,0,3));foreach(var camera in Object.FindObjectsByType<CameraFollow>())camera.SetView(DefaultCamera);}
}
