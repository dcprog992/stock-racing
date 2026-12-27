using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class PresentationRuntime:MonoBehaviour
{
    static PresentationRuntime instance;
    readonly Dictionary<ParticleSystemRenderer,bool> hidden=new();
    ParticleSystemRenderer[] particles=System.Array.Empty<ParticleSystemRenderer>();float scan;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot(){if(instance)return;var root=new GameObject("Presentation settings");DontDestroyOnLoad(root);instance=root.AddComponent<PresentationRuntime>();}
    void LateUpdate()
    {
        if(Time.unscaledTime>=scan)
        {
            scan=Time.unscaledTime+.25f;particles=FindObjectsByType<ParticleSystemRenderer>();
            foreach(var camera in FindObjectsByType<Camera>())
            {
                bool race=camera.GetComponent<CameraFollow>();
                var showroom=camera.GetComponentInParent<MenuShowroom>();
                // Menu camera belongs to a separately positioned stage, not the GameMenu object.
                bool menu=camera.name=="Menu camera";
                if(race)camera.farClipPlane=PresentationSettings.DrawDistance;
                if((race || menu) && !camera.GetComponent<ScaledSceneView>())camera.gameObject.AddComponent<ScaledSceneView>();
            }
        }
        if(!PresentationSettings.Particles)
        {
            foreach(var renderer in particles)if(renderer){if(!hidden.ContainsKey(renderer))hidden.Add(renderer,renderer.enabled);renderer.enabled=false;}
        }
        else if(hidden.Count>0){foreach(var pair in hidden)if(pair.Key)pair.Key.enabled=pair.Value;hidden.Clear();}
    }
    void OnApplicationPause(bool paused){if(paused)PlayerPrefs.Save();}
    void OnApplicationFocus(bool focused){if(focused)GameGraphics.ApplyFrameLimit();}
    void OnApplicationQuit()=>PlayerPrefs.Save();
    void OnDestroy(){if(instance==this)instance=null;}
}

// Built-in GLES3 has no reliable hardware dynamic resolution. Scale the 3D target instead;
// overlay canvases (HUD, touch controls and settings) remain at the full display resolution.
[RequireComponent(typeof(Camera))]
public sealed class ScaledSceneView:MonoBehaviour
{
    Camera view;RenderTexture target,previous;GameObject canvasRoot;RawImage image;int width,height,aa;float requestedScale=1,scaleChangedAt;
    public Vector2Int TargetSize=>target?new Vector2Int(target.width,target.height):new Vector2Int(Screen.width,Screen.height);
    void Awake(){view=GetComponent<Camera>();previous=view.targetTexture;}
    void LateUpdate()
    {
        if(!view)return;
        if(!view.enabled || PresentationSettings.RenderScale>.995f || previous){Release();return;}
        if(Mathf.Abs(requestedScale-PresentationSettings.RenderScale)>.001f){requestedScale=PresentationSettings.RenderScale;scaleChangedAt=Time.unscaledTime;}
        if(target && Time.unscaledTime-scaleChangedAt<.15f)return;
        int w=Mathf.Max(16,Mathf.RoundToInt(Screen.width*PresentationSettings.RenderScale/2)*2),h=Mathf.Max(16,Mathf.RoundToInt(Screen.height*PresentationSettings.RenderScale/2)*2);
        int samples=Mathf.Max(1,QualitySettings.antiAliasing);
        var format=view.allowHDR && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)?RenderTextureFormat.ARGBHalf:RenderTextureFormat.ARGB32;
        if(!target || w!=width || h!=height || aa!=samples || target.format!=format)
        {
            Release();width=w;height=h;aa=samples;
            target=new RenderTexture(w,h,24,format){name="Scaled scene",antiAliasing=samples};target.Create();view.targetTexture=target;
            canvasRoot=new GameObject("Scaled 3D presentation",typeof(RectTransform),typeof(Canvas));var canvas=canvasRoot.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=-100;
            var r=new GameObject("Scene image",typeof(RectTransform),typeof(RawImage)).GetComponent<RectTransform>();r.SetParent(canvasRoot.transform,false);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            image=r.GetComponent<RawImage>();image.texture=target;image.raycastTarget=false;
        }
    }
    void Release(){if(view && view.targetTexture==target)view.targetTexture=previous;if(canvasRoot)Destroy(canvasRoot);canvasRoot=null;image=null;if(target){target.Release();Destroy(target);}target=null;}
    void OnDisable()=>Release();
    void OnDestroy()=>Release();
}
