using UnityEngine;

// Global volume adapter for the project's Built-in renderer. One full-resolution color pass;
// bloom uses two small quarter-resolution targets. Overlay HUD and touch UI are not graded.
[RequireComponent(typeof(Camera))]
public sealed class MobileVisualVolume:MonoBehaviour
{
    [SerializeField] MobileVisualProfile profile;
    Material processing;Camera view;
    public bool Active=>GameGraphics.Level>0 && profile && processing && processing.shader.isSupported;
    public void Initialize(MobileVisualProfile settings){profile=settings;}
    void Awake(){view=GetComponent<Camera>();profile=MobileVisualProfile.Shared;var shader=Shader.Find("Hidden/StockRacing/Mobile Color Bloom");if(shader && shader.isSupported)processing=new Material(shader){hideFlags=HideFlags.HideAndDontSave};}
    void OnRenderImage(RenderTexture source,RenderTexture destination)
    {
        if(!Active){Graphics.Blit(source,destination);return;}
        processing.SetVector("_Grade",new Vector4(profile.exposure,profile.contrast,profile.saturation,0));
        float amount=GameGraphics.Level==2?profile.bloomUltra:profile.bloomMedium;
        processing.SetVector("_Bloom",new Vector4(profile.bloomThreshold,amount,profile.bloomRadius,0));
        RenderTexture bright=null,blur=null;
        try
        {
            var format=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)?RenderTextureFormat.ARGBHalf:RenderTextureFormat.Default;
            bright=RenderTexture.GetTemporary(Mathf.Max(8,source.width/4),Mathf.Max(8,source.height/4),0,format,RenderTextureReadWrite.Linear);bright.filterMode=FilterMode.Bilinear;
            blur=RenderTexture.GetTemporary(bright.width,bright.height,0,format,RenderTextureReadWrite.Linear);blur.filterMode=FilterMode.Bilinear;
            Graphics.Blit(source,bright,processing,0);Graphics.Blit(bright,blur,processing,1);processing.SetTexture("_BloomTex",blur);Graphics.Blit(source,destination,processing,2);
        }
        finally{processing.SetTexture("_BloomTex",null);if(bright)RenderTexture.ReleaseTemporary(bright);if(blur)RenderTexture.ReleaseTemporary(blur);}
    }
    void OnDestroy(){if(processing)Destroy(processing);}
}
