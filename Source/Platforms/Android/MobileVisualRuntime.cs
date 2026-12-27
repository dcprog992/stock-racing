using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public sealed class MobileVisualRuntime:MonoBehaviour
{
    static MobileVisualRuntime instance;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot(){if(instance)return;var root=new GameObject("Mobile visual systems");DontDestroyOnLoad(root);instance=root.AddComponent<MobileVisualRuntime>();SceneManager.sceneLoaded+=Loaded;}
    static void Loaded(Scene scene,LoadSceneMode mode)
    {
        var race=Object.FindAnyObjectByType<SpeedwayRace>();
        if(!race && scene.name!=GameFlow.MenuScene)return;
        bool rivet=scene.name==GameFlow.RivetScene;
        if(!rivet)ConfigureAmbient();
        if(race)
        {
            if(!rivet)ConfigureTrackLight(); // Rivet has authored evening light.
            var profile=MobileVisualProfile.Shared;if(profile)CreateProbe(race.transform,profile.trackReflection,false);
        }
        ApplyQuality();
    }
    public static void ConfigureTrackLight()
    {
        var sun = RenderSettings.sun;
        if (sun)
        {
            sun.transform.rotation = Quaternion.Euler(32f, 308f, 0);
            sun.color = new Color(1f, .90f, .76f);
            sun.intensity = 1.28f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .80f;
            sun.shadowBias = .035f;
            sun.shadowNormalBias = .25f;
        }
        RenderSettings.fogColor = new Color(.68f, .75f, .82f);
        RenderSettings.fogDensity = .00055f;
    }
    public static void ConfigureAmbient()
    {
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.47f,.56f,.71f);RenderSettings.ambientEquatorColor=new Color(.28f,.30f,.34f);RenderSettings.ambientGroundColor=new Color(.15f,.14f,.12f);RenderSettings.ambientIntensity=1;
    }
    public static void ConfigureShowroom(GameObject stage,Camera view)
    {
        ConfigureAmbient();
        var profile=MobileVisualProfile.Shared;if(profile)CreateProbe(stage.transform,profile.menuReflection,true);AttachVolume(view);
    }
    static void CreateProbe(Transform parent,Cubemap texture,bool menu)
    {
        if(!texture || parent.Find("Baked environment reflection"))return;
        var root=new GameObject("Baked environment reflection");root.transform.SetParent(parent,false);if(menu)root.transform.localPosition=new Vector3(0,1.8f,0);else root.transform.position=new Vector3(0,3,0);
        var probe=root.AddComponent<ReflectionProbe>();probe.mode=ReflectionProbeMode.Custom;probe.customBakedTexture=texture;probe.boxProjection=menu;probe.size=menu?new Vector3(40,12,65):new Vector3(3000,400,3000);probe.intensity=MobileVisualProfile.Shared.reflectionIntensity;probe.importance=2;
    }
    static void AttachVolume(Camera camera)
    {
        if(!camera)return;var volume=camera.GetComponent<MobileVisualVolume>();if(!volume)volume=camera.gameObject.AddComponent<MobileVisualVolume>();volume.Initialize(MobileVisualProfile.Shared);volume.enabled=GameGraphics.Level>0;camera.allowHDR=GameGraphics.Level>0;
    }
    public static void ApplyQuality(){foreach(var camera in Object.FindObjectsByType<Camera>())if(camera.GetComponent<CameraFollow>() || camera.name=="Menu camera")AttachVolume(camera);}
    void OnDestroy(){SceneManager.sceneLoaded-=Loaded;if(instance==this)instance=null;}
}
