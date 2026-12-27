using UnityEngine;

// The showroom forces L0. Only the player's race model needs the distant meshes.
public sealed class SpoilerSet : MonoBehaviour
{
    static string Key(int id)=>"StockRacing.Spoiler."+id;
    public static int Read(int id)
    {
        int n=PlayerPrefs.GetInt(Key(id),0);
        return n is >=1 and <=4?n:0;
    }
    public static void Store(int id,int design)
    {
        if(design==0)PlayerPrefs.DeleteKey(Key(id));
        else PlayerPrefs.SetInt(Key(id),design);
    }
    public static Color32 Tint(int id,DriverGarage.Finish finish,CarStickers stickers)=>
        stickers!=null && stickers.livery?RaceLivery.Primary[id]:finish.Paint;

    Material material,originalMaterial;
    Mesh originalMesh;
    MeshFilter high;
    MeshFilter middle;
    Mesh stockMiddle;
    Material stockMiddleMaterial;
    public int Design { get; private set; }

    static Mesh Wing(int id,int design,int level)=>Resources.Load<Mesh>($"Spoilers/W{id}_{design}_{level}");
    static MeshFilter Add(Transform parent,string name)
    {
        var o=new GameObject(name){layer=parent.gameObject.layer};
        o.transform.SetParent(parent,false);
        o.AddComponent<MeshRenderer>();
        return o.AddComponent<MeshFilter>();
    }
    static MeshFilter Find(GameObject root,string key)
    {
        foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
            if(f.name==key)return f;
        return null;
    }
    MeshRenderer Apply(MeshFilter part,Mesh mesh)
    {
        part.sharedMesh=mesh;
        var renderer=part.GetComponent<MeshRenderer>();
        renderer.sharedMaterial=material;
        return renderer;
    }
    bool Prepare(int id,bool studio)
    {
        if(id==DriverGarage.Priora)
        {
            var trunk=Find(gameObject,"priora_trunk");
            if(!trunk)return false;
            high=Add(trunk.transform,"Aero_L0");
        }
        else
        {
            high=Find(gameObject,"Spoiler_L0");
            if(!high)return false;
            originalMesh=high.sharedMesh;
            originalMaterial=high.GetComponent<MeshRenderer>().sharedMaterial;
            middle=Find(gameObject,"Spoiler_L1");
            stockMiddle=middle.sharedMesh;
            stockMiddleMaterial=middle.GetComponent<MeshRenderer>().sharedMaterial;
        }
        // Vertex colours encode metal, trim and paint masks in a single draw.
        material=new Material(Resources.Load<Shader>("Rims/Alloy")){name="Spoiler finish"};
        material.SetFloat("_Studio",studio?1:0);
        return true;
    }
    public static void Preview(GameObject root,int id,int design,Color32 paint)
    {
        if(!root.TryGetComponent<SpoilerSet>(out var set))
        {
            if(design==0)return;
            set=root.AddComponent<SpoilerSet>();
            if(!set.Prepare(id,true)){Debug.LogError("Missing spoiler mount "+id);return;}
        }
        if(!set.high)return;
        set.material.SetColor("_RimColor",paint);
        if(design==set.Design)return;
        set.Design=design;
        if(id==DriverGarage.Priora)set.high.gameObject.SetActive(design!=0);
        if(design!=0)
        {
            set.Apply(set.high,Wing(id,design,0));
            if(set.middle)set.Apply(set.middle,Wing(id,design,1));
        }
        else if(set.originalMesh)
        {
            set.high.sharedMesh=set.originalMesh;
            set.high.GetComponent<MeshRenderer>().sharedMaterial=set.originalMaterial;
            set.middle.sharedMesh=set.stockMiddle;
            set.middle.GetComponent<MeshRenderer>().sharedMaterial=set.stockMiddleMaterial;
        }
    }

    public static void FitPlayer(GameObject root,int id,Color32 paint)
    {
        int design=Read(id);
        if(design==0 || root.GetComponent<SpoilerSet>())return;
        var set=root.AddComponent<SpoilerSet>();
        if(!set.Prepare(id,false)){Debug.LogError("Missing race spoiler mount "+id);return;}
        set.Design=design;
        set.material.SetColor("_RimColor",paint);
        var parent=set.high.transform.parent;
        var high=set.Apply(set.high,Wing(id,design,0));
        if(id==DriverGarage.Priora)
        {
            var holder=new GameObject("Trunk spoiler"){layer=parent.gameObject.layer};
            holder.transform.SetParent(parent,false);
            set.high.transform.SetParent(holder.transform,false);
            var mid=set.Apply(Add(holder.transform,"Aero_L1"),Wing(id,design,1));
            var far=set.Apply(Add(holder.transform,"Aero_L2"),Wing(id,design,2));
            var group=holder.AddComponent<LODGroup>();
            group.SetLODs(new[]{new LOD(.31f,new Renderer[]{high}),new LOD(.11f,new Renderer[]{mid}),new LOD(.001f,new Renderer[]{far})});
            group.RecalculateBounds();
            return;
        }
        var rig=set.high.GetComponentInParent<LODGroup>();
        var levels=rig.GetLODs();
        set.Apply(set.middle,Wing(id,design,1));
        var distant=set.Apply(Add(parent,"Aero_L2"),Wing(id,design,2));
        for(int i=2;i<levels.Length;i++)
        {
            // At distance the original blade was baked into Trim. Preserve all other triangles.
            Find(rig.gameObject,"Trim_L"+i).sharedMesh=Resources.Load<Mesh>($"Spoilers/Trim{id}_{i}");
            var renderers=levels[i].renderers;
            System.Array.Resize(ref renderers,renderers.Length+1);
            renderers[renderers.Length-1]=distant;
            levels[i].renderers=renderers;
        }
        rig.SetLODs(levels);
    }
    void OnDestroy()
    {
        if(material){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}
    }
}
