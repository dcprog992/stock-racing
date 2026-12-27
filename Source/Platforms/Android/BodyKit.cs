using UnityEngine;
using System.Collections.Generic;

// Keep the original pairs of bits for flares, front bumper and cabin. Spoilers have their own key.
public readonly struct KitSelection
{
    const int ActiveMask=3|(3<<2)|(3<<10);
    readonly int bits;
    KitSelection(int packed)=>bits=packed&ActiveMask;
    static string Key(int id)=>"StockRacing.BodyKit."+id;
    public bool Empty=>bits==0;
    public int this[int part] => (bits>>((part-1)*2))&3;
    public KitSelection With(int part,int choice)
    {
        int shift=(part-1)*2;
        return new KitSelection((bits&~(3<<shift))|(choice<<shift));
    }
    public static KitSelection Read(int id)
    {
        var result=new KitSelection(PlayerPrefs.GetInt(Key(id),0));
        for(int p=1;p<=6;p++)if(result[p]>2)result=result.With(p,0);
        return result;
    }
    public void Store(int id)
    {
        if(Empty)PlayerPrefs.DeleteKey(Key(id));
        else PlayerPrefs.SetInt(Key(id),bits);
    }
}

public sealed class BodyKit:MonoBehaviour
{
    static readonly int[] parts={1,2,6};
    Material finish;
    Mesh[] merged;
    readonly MeshFilter[] slots=new MeshFilter[7];
    public KitSelection Selection {get;private set;}

    static Mesh Part(int id,int part,int choice,int lod)=>Resources.Load<Mesh>($"BodyKits/K{id}_{part}_{choice}_{lod}");
    MeshFilter NewPart(string label,Transform parent)
    {
        var go=new GameObject(label){layer=parent.gameObject.layer};
        go.transform.SetParent(parent,false);
        var filter=go.AddComponent<MeshFilter>();
        go.AddComponent<MeshRenderer>().sharedMaterial=finish;
        return filter;
    }
    static BodyKit Create(GameObject root,bool studio)
    {
        var kit=root.AddComponent<BodyKit>();
        kit.finish=new Material(Resources.Load<Shader>("Rims/Alloy")){name="Body kit finish"};
        kit.finish.SetFloat("_Studio",studio?1:0);
        return kit;
    }
    public static void Preview(GameObject root,int id,KitSelection selection,Color32 paint)
    {
        if(!root.TryGetComponent<BodyKit>(out var kit))
        {
            if(selection.Empty)return;
            kit=Create(root,true);
        }
        kit.finish.SetColor("_RimColor",paint);
        foreach(int p in parts)
        {
            if(kit.Selection[p]==selection[p])continue;
            var filter=kit.slots[p];
            if(selection[p]==0){filter.gameObject.SetActive(false);continue;}
            if(!filter)filter=kit.slots[p]=kit.NewPart("Kit part "+p,root.transform);
            filter.sharedMesh=Part(id,p,selection[p],0);
            filter.gameObject.SetActive(true);
        }
        kit.Selection=selection;
    }

    // The top ring is the fixed point of the original mesh. Its model-space
    // coordinates differ on the fifth body, which uses a different scale.
    void FitCharm(Transform mount,int id,int choice)
    {
        var mesh=Part(id,6,choice,0);
        if(!mesh)return;
        var swivel=new GameObject("Mirror suspension"){layer=mount.gameObject.layer};
        var pivot=swivel.transform;
        pivot.SetParent(mount,false);
        Vector3 anchor=id==4 ? new Vector3(.309f,2.15655f,.23458f):new Vector3(-.085f,1.132f,.184f);
        pivot.localPosition=anchor;
        var filter=NewPart("Cabin charm",pivot);
        filter.sharedMesh=mesh;
        filter.transform.localPosition=-anchor;
        var detail=swivel.AddComponent<LODGroup>();
        detail.SetLODs(new[]{new LOD(.017f,new Renderer[]{filter.GetComponent<MeshRenderer>()})});
        detail.RecalculateBounds();
        var body=mount.GetComponentInParent<Rigidbody>();
        if(body)swivel.AddComponent<MirrorPendulum>().Attach(body,choice==1);
    }

    // Only the rigid exterior parts share a draw in a race.
    public static void Fit(GameObject root,int id,KitSelection selection,Color32 paint)
    {
        if(!root || selection.Empty || root.TryGetComponent<BodyKit>(out _))return;
        var kit=Create(root,false);
        kit.Selection=selection;
        kit.finish.SetColor("_RimColor",paint);
        var mount=new GameObject("Body kits"){layer=root.layer};
        mount.transform.SetParent(root.transform,false);
        if(selection[6]!=0)kit.FitCharm(root.transform,id,selection[6]);
        if(selection[1]==0 && selection[2]==0)return;
        var levels=new List<LOD>(2);
        kit.merged=new Mesh[2];
        for(int lod=0;lod<2;lod++)
        {
            var pieces=new List<CombineInstance>(parts.Length);
            foreach(int p in parts)
            {
                if(p==6 || selection[p]==0)continue;
                pieces.Add(new CombineInstance{mesh=Part(id,p,selection[p],lod)});
            }
            if(pieces.Count==0)continue;
            var filter=kit.NewPart("Body kit L"+lod,mount.transform);
            if(pieces.Count==1)filter.sharedMesh=pieces[0].mesh;
            else
            {
                var combined=new Mesh{name="Fitted kit L"+lod};
                combined.CombineMeshes(pieces.ToArray(),true,false);
                combined.RecalculateBounds();
                kit.merged[lod]=combined;
                filter.sharedMesh=combined;
            }
            float threshold=lod==0 ? .26f : .035f;
            levels.Add(new LOD(threshold,new Renderer[]{filter.GetComponent<MeshRenderer>()}));
        }
        var group=mount.AddComponent<LODGroup>();
        group.SetLODs(levels.ToArray());
        group.RecalculateBounds();
    }
    void OnDestroy()
    {
        void Release(Object item){if(item){if(Application.isPlaying)Destroy(item);else DestroyImmediate(item);}}
        if(merged!=null)foreach(var mesh in merged)Release(mesh);
        Release(finish);
    }
}
