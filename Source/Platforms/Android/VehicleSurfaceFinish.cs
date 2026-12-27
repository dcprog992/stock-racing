using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class VehicleSurfaceFinish:MonoBehaviour
{
    readonly Dictionary<Material,Material> copies=new();
    readonly Dictionary<Material,Material> matte = new();
    public static bool IsWheel(Transform part)
    {
        for (;part;part=part.parent)
        {
            string name=part.name;
            if (name.StartsWith("3DWheel") || name.StartsWith("Wheel pivot") ||
                name.StartsWith("Wheel_",System.StringComparison.OrdinalIgnoreCase) ||
                name.Contains("TYRE",System.StringComparison.OrdinalIgnoreCase) ||
                name.Contains("ROTOR",System.StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    Material Matte(Material source)
    {
        if (matte.TryGetValue(source,out var result)) return result;
        result=new Material(source){name=source.name+" (matte wheel)"};
        foreach (string key in new[]{"_Metallic","metallicFactor","_Glossiness","_GlossMapScale","_Smoothness","_GlossyReflections","_SpecularHighlights"})
            if(result.HasProperty(key)) result.SetFloat(key,0);
        if(result.HasProperty("roughnessFactor")) result.SetFloat("roughnessFactor",.95f);
        if(result.HasProperty("_GlossyReflections")) result.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
        if(result.HasProperty("_SpecularHighlights")) result.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        matte.Add(source,result);
        return result;
    }

    bool fitted;
    void Start()=>FitOnce();
    internal void FitOnce()
    {
        if(fitted)return;
        fitted=true;
        Apply();
        var car=GetComponent<CarController>();
        if (car && !car.IsExternallyDriven)
        {
            RefreshPaint();
            int id=DriverGarage.Selected;
            var rims=RimChoice.Read(id);
            int tire=WheelSet.ReadTire(id);
            if(rims.Design!=0 || rims.Painted || rims.Spacer!=0 || tire!=0)WheelSet.Bind(gameObject,id).Show(rims,tire);
            var design=CarStickers.Read(id);
            SetStickers(id,design);
            var paint=SpoilerSet.Tint(id,currentFinish,design);
            SpoilerSet.FitPlayer(gameObject,id,paint);
            var parts=KitSelection.Read(id);
            if(!parts.Empty)
            {
                var rig=GetComponentInChildren<SR01Rig>();
                var visual=rig?rig.transform:GetComponent<PrioraCluster>()?.Visual;
                if(visual)BodyKit.Fit(visual.gameObject,id,parts,paint);
                else Debug.LogError("Missing player vehicle for body kit "+id);
            }
        }
    }
    bool prepared;
    public void Apply()
    {
        if (prepared) return;
        prepared=true;
        var profile=MobileVisualProfile.Shared;if(!profile)return;
        var known=new HashSet<string>(profile.bodyMaterials);
        known.Add(SR01Rig.PaintName);
        known.Add(SR01Rig.KesslerPaint);
        known.Add(SR01Rig.RivantPaint);
        known.Add(SR01Rig.SenraPaint);
        foreach(var renderer in GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!renderer.enabled) continue;
            bool wheel=IsWheel(renderer.transform);
            if(wheel) renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            var materials=renderer.sharedMaterials;bool changed=false;
            for(int i=0;i<materials.Length;i++)
            {
                var original=materials[i];if(!original)continue;
                // The stock car uses a shared atlas including its own matte rubber.
                if (original.name=="SR01_Trim" || original.name=="K02_Trim" || original.name=="R03_Trim" || original.name=="S04_Trim") continue;
                // The Mustang FBX also exports tyre and rim pieces as loose polySurface meshes.
                if(wheel || original.name.Contains("_3DWheel",System.StringComparison.OrdinalIgnoreCase))
                {
                    if(materials.Length==1) renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                    if(!matte.ContainsValue(original)) { materials[i]=Matte(original); changed=true; }
                    continue;
                }
                if(!known.Contains(original.name) && original.name!="priora_skin")continue;
                if(!copies.TryGetValue(original,out var finish))
                {
                    finish=new Material(original){name=original.name+" (mobile finish)"};
                    foreach(string property in new[]{"_Metallic","metallicFactor"})if(finish.HasProperty(property))finish.SetFloat(property,profile.metallic);
                    foreach(string property in new[]{"_Glossiness","_GlossMapScale","_Smoothness"})if(finish.HasProperty(property))finish.SetFloat(property,profile.smoothness);
                    if(finish.HasProperty("roughnessFactor"))finish.SetFloat("roughnessFactor",1-profile.smoothness);
                    copies.Add(original,finish);
                }
                materials[i]=finish;changed=true;
            }
            if(changed){renderer.sharedMaterials=materials;if(!wheel) renderer.reflectionProbeUsage=ReflectionProbeUsage.Simple;}
        }
    }
    RenderTexture painted;
    Material tint;
    public void RefreshPaint()=>SetFinish(DriverGarage.ReadFinish(DriverGarage.Selected));

    StickerAtlas atlas;
    CarStickers stickers;
    Texture2D teamTexture;
    int teamModel=-1;
    DriverGarage.Finish currentFinish;
    public bool AcceptsSticker(Material material)
    {
        foreach(var pair in copies)
            if(pair.Value==material)return SR01Rig.IsStockPaint(pair.Key.name) || pair.Key.name=="priora_skin";
        return false;
    }
    public void SetStickers(int id,CarStickers design)
    {
        bool printed=design!=null && design.layers.Count>0;
        bool wrapped=design!=null && design.livery;
        if(!wrapped){teamTexture=null;teamModel=-1;}
        else if(teamModel!=id || !teamTexture)
        {
            teamTexture=Resources.Load<Texture2D>("Liveries/Wrap"+id);
            teamModel=id;
        }
        bool active=printed || teamTexture;
        if(!active && stickers==null)return;
        stickers=active?design:null;
        if(printed)
        {
            atlas??=new StickerAtlas();
            atlas.Print(design);
        }
        else {atlas?.Dispose();atlas=null;}
        foreach(var pair in copies)
        {
            if(!SR01Rig.IsStockPaint(pair.Key.name) && pair.Key.name!="priora_skin")continue;
            var material=pair.Value;
            if(active)
            {
                if(!material.HasProperty("_Stickers"))
                    material.shader=Resources.Load<Shader>("Stickers/Body");
                material.SetFloat("_Model",id);
                material.SetFloat("_Wrapped",teamTexture?1:0);
                material.SetFloat("_Layers",printed?1:0);
                material.SetTexture("_Wrap",teamTexture);
                material.SetTexture("_Stickers",atlas?.Texture);
            }
            else
            {
                material.SetTexture("_Stickers",null);
                material.SetTexture("_Wrap",null);
                material.shader=pair.Key.shader;
            }
        }
        SetFinish(currentFinish);
    }

    void OnApplicationFocus(bool focused)
    {
        if(focused && atlas!=null && !atlas.Texture.IsCreated())atlas.Print(stickers);
    }

    public void SetFinish(DriverGarage.Finish choice)
    {
        currentFinish=choice;
        Color paint=choice.Paint;
        float gloss=choice.Coat==2 ? .27f : choice.Coat==1 ? .75f : .87f;
        float metallic=choice.Coat==1 ? .68f : choice.Coat==2 ? .035f : .14f;
        foreach (var pair in copies)
        {
            Material source=pair.Key, dest=pair.Value;
            if (SR01Rig.IsStockPaint(source.name) || dest.HasProperty("_Stickers"))
            {
                dest.SetColor("_Color",paint);
                dest.SetFloat("_Metallic",metallic);
                dest.SetFloat("_Smoothness",gloss);
                continue;
            }
            if (source.name=="priora_skin")
            {
                const string key="baseColorFactor";
                if (dest.HasProperty(key)) dest.SetColor(key,paint.linear);
                if (dest.HasProperty("metallicFactor")) dest.SetFloat("metallicFactor",metallic);
                if (dest.HasProperty("roughnessFactor")) dest.SetFloat("roughnessFactor",1-gloss);
                continue;
            }
            string prop=source.HasProperty("_MainTex") ? "_MainTex" : "baseColorTexture";
            if (!source.HasProperty(prop)) continue;
            Texture original=source.GetTexture(prop);
            if (!original) continue;
            if (!tint) tint=new Material(Resources.Load<Shader>("StudioPaint"));
            if (!painted)
            {
                int size=Mathf.Min(1024,original.width);
                painted=new RenderTexture(size,size,0){useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear};
            }
            tint.SetColor("_Paint",paint);
            tint.SetFloat("_Orange",source.name.StartsWith("car body") ? 1 : 0);
            Graphics.Blit(original,painted,tint);
            dest.SetTexture(prop,painted);
        }
    }

    void OnDestroy(){
        atlas?.Dispose();
        if(painted){painted.Release();if(Application.isPlaying)Destroy(painted);else DestroyImmediate(painted);}
        if(tint){if(Application.isPlaying)Destroy(tint);else DestroyImmediate(tint);}
foreach(var material in matte.Values)if(material){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}foreach(var material in copies.Values)if(material){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}}
}
