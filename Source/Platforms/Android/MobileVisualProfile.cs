using UnityEngine;
[CreateAssetMenu(menuName="Stock Racing/Mobile Visual Profile")]
public sealed class MobileVisualProfile:ScriptableObject
{
    [Header("Global post-processing volume — Built-in")]
    [Range(.5f,1.5f)] public float exposure=1.03f;
    [Range(.9f,1.15f)] public float contrast=1.035f;
    [Range(.9f,1.15f)] public float saturation=1.045f;
    [Range(1.11f,3)] public float bloomThreshold=1.2f;
    [Range(0,.3f)] public float bloomMedium=.075f,bloomUltra=.11f;
    [Range(.5f,2)] public float bloomRadius=1.25f;
    [Header("Body finish — original colors and textures are preserved")]
    [Range(.2f,.4f)] public float metallic=.3f;
    [Range(.75f,.85f)] public float smoothness=.8f;
    public string[] bodyMaterials=System.Array.Empty<string>();
    [Header("Baked sky / track reflections")]
    public Cubemap trackReflection,menuReflection;
    [Range(0,1.5f)] public float reflectionIntensity=.85f;
    static MobileVisualProfile shared;
    public static MobileVisualProfile Shared {get{if(!shared)shared=Resources.Load<MobileVisualProfile>("Visuals/MobileVisualProfile");return shared;}}
}
