using System.Collections.Generic;
using UnityEngine;

// The close car has separate panels, but its distant LODs and the AI
// share merged shells. Cut the same region out of every level, emit it once.
public sealed class CrashPanels
{
    [System.Flags]
    public enum Part
    {
        None=0, Nose=1, Tail=2, Hood=4, Wing=8, LeftArch=16, RightArch=32,
        LeftSill=64, RightSill=128, Windshield=256, BackGlass=512, LeftGlass=1024, RightGlass=2048,
        Glass=Windshield|BackGlass|LeftGlass|RightGlass
    }
    readonly Dictionary<MeshFilter,Mesh> original=new();
    readonly Dictionary<MeshFilter,Mesh> cut=new();
    readonly List<PanelFlight> flying=new();
    readonly Rigidbody body;
    readonly Transform root;
    readonly bool rival;
    GameObject bay;
    public Part Missing { get; private set; }

    // Showroom uses the same cut regions without creating rigidbodies or flying debris.
    internal CrashPanels(Transform preview)
    {
        root=preview;
    }

    public CrashPanels(Rigidbody body,bool rival)
    {
        this.body=body;
        root=body.transform;
        this.rival=rival;
    }

    public void Hit(VehicleDamage.Zone zone,Vector3 position,Vector3 normal,float speed,float impulse)
    {
        var p=root.InverseTransformPoint(position);
        bool left=p.x<0;
        var arch=left?Part.LeftArch:Part.RightArch;
        // A glancing brush has little normal velocity even at racing speed.
        float severity=Mathf.Min(speed,impulse*2.35f);
        Part remove=Part.None;
        if(severity<10)return;
        switch(zone)
        {
            case VehicleDamage.Zone.Front:
                remove=Part.Nose;
                if(severity>=19)remove|=Part.Hood;
                if(severity>=25)remove|=Part.Windshield;
                if(severity>=17 && Mathf.Abs(p.x)>.58f)remove|=arch;
                break;
            case VehicleDamage.Zone.Rear:
                remove=Part.Tail;
                if(severity>=15 || p.y>.95f)remove|=Part.Wing;
                if(severity>=23)remove|=Part.BackGlass;
                break;
            default:
                if(Mathf.Abs(p.z)>.78f || severity>=20)remove|=arch;
                if(Mathf.Abs(p.z)<1.07f || severity>=20)remove|=left?Part.LeftSill:Part.RightSill;
                if(severity>=16)remove|=left?Part.LeftGlass:Part.RightGlass;
                if(p.z>1.65f)remove|=Part.Nose;
                if(p.z< -1.65f)remove|=Part.Tail;
                if(p.z< -1.6f && severity>=18)remove|=Part.Wing;
                break;
        }
        Shed(remove,normal,severity);
    }

    static Part Whole(string name)
    {
        if(name.StartsWith("FrontBumper_L") || name=="priora_bumper_F" || name=="Kit part 2")return Part.Nose;
        if(name.StartsWith("RearBumper_L") || name=="priora_bumper_R")return Part.Tail;
        if(name.StartsWith("Spoiler_L") || name.StartsWith("Aero_L"))return Part.Wing;
        if(name.StartsWith("Hood_L") || name=="priora_hood")return Part.Hood;
        if(name=="priora_fender_L")return Part.LeftArch;
        if(name=="priora_fender_R")return Part.RightArch;
        if(name=="priora_windshield")return Part.Windshield;
        if(name=="priora_backlight")return Part.BackGlass;
        if(name.StartsWith("priora_doorglass_") || name.StartsWith("priora_sideglass_"))
            return name.EndsWith("L")?Part.LeftGlass:Part.RightGlass;
        return Part.None;
    }
    enum Shell { Paint,Trim,Glass,Kit,Priora }
    static Part Region(Shell type,bool merged,Vector3 p)
    {
        float x=Mathf.Abs(p.x);
        if(type==Shell.Glass)
        {
            if(p.z>.38f)return Part.Windshield;
            if(p.z< -1)return Part.BackGlass;
            return p.x<0?Part.LeftGlass:Part.RightGlass;
        }
        if(type==Shell.Kit && p.z>1.91f)return Part.Nose;
        if(type==Shell.Trim && merged && p.z< -1.96f && p.y>.87f)return Part.Wing;
        if(type==Shell.Trim || type==Shell.Paint && merged)
        {
            if(p.z>1.94f && p.y<.81f && (x>.74f || p.y<.63f))return Part.Nose;
            if(p.z< -1.91f && p.y<.86f)return Part.Tail;
            if(p.z>1.07f && p.y>.59f && p.y<.97f && x<.74f)return Part.Hood;
        }
        if(type==Shell.Kit && x<.68f)return Part.None; // Mirror accessories.
        if(x>.70f && Mathf.Abs(p.z)<1.02f && p.y<.325f)return p.x<0?Part.LeftSill:Part.RightSill;
        if(x>.74f && Mathf.Abs(p.z)>.92f && Mathf.Abs(p.z)<1.96f && p.y<.85f)
            return p.x<0?Part.LeftArch:Part.RightArch;
        return Part.None;
    }
    internal void LoadMissing(Part requested)
    {
        Shed(requested,Vector3.zero,0,false);
        Missing |= requested;
    }

    void Shed(Part requested,Vector3 normal,float severity,bool debris=true)
    {
        requested&=~Missing;
        if(requested==0)return;
        var fragments=new Dictionary<int,PanelFlight>();
        foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh=f.sharedMesh;
            if(!mesh || !mesh.isReadable)continue;
            string name=f.name;
            bool far=name.EndsWith("_L2") || name.EndsWith("_L3");
            bool emit=debris && (name.StartsWith("priora_") || name.EndsWith("_L0") ||
                      name=="Body kit L0" || rival && name.EndsWith("_L2"));
            Part fixedPart=Whole(name);
            Shell shell=Shell.Paint;
            if(fixedPart!=0)
            {
                if((requested&fixedPart)==0)continue;
            }
            else if(name.StartsWith("WindowsGlass_L"))shell=Shell.Glass;
            else if(name.StartsWith("Trim_L"))shell=Shell.Trim;
            else if(name.StartsWith("Body kit L") || name=="Kit part 1")shell=Shell.Kit;
            else if(name=="priora_body")shell=Shell.Priora;
            else if(!name.StartsWith("MainPaint_L"))continue;
            if(shell==Shell.Glass && (requested&Part.Glass)==0)continue;
            if(fixedPart==0 && shell!=Shell.Glass && (requested&~Part.Glass)==0)continue;

            var renderer=f.GetComponent<MeshRenderer>();
            if(!renderer || !renderer.enabled)continue;
            // Dedicated panels come off intact. Keep the mesh and its UVs without
            // duplicating the full buffers on each level of detail.
            if(fixedPart!=0 && (fixedPart&Part.Glass)==0)
            {
                if(emit)Fragment(fragments,(int)fixedPart)?.Attach(f,renderer,mesh);
                Missing|=fixedPart;
                original[f]=mesh;
                f.sharedMesh=null;
                continue;
            }
            var toCar=root.worldToLocalMatrix*f.transform.localToWorldMatrix;
            var v=mesh.vertices;
            int subCount=mesh.subMeshCount;
            var retained=new List<int>[subCount];
            var separated=new Dictionary<int,List<int>[]>();
            bool changed=false;
            for(int sub=0;sub<subCount;sub++)
            {
                var indices=mesh.GetTriangles(sub);
                var keep=retained[sub]=new List<int>(indices.Length);
                for(int k=0;k<indices.Length;k+=3)
                {
                    int a=indices[k],b=indices[k+1],c=indices[k+2];
                    var p=toCar.MultiplyPoint3x4((v[a]+v[b]+v[c])/3f);
                    Part part=fixedPart!=0?fixedPart:Region(shell,far,p);
                    List<int> dest=keep;
                    if((part&requested)!=0)
                    {
                        changed=true;
                        Missing|=part;
                        if(!emit)continue;
                        int key=(int)part;
                        if((part&Part.Glass)!=0)
                        {
                            float side=part==Part.LeftGlass || part==Part.RightGlass?p.z:p.x;
                            key|=(side<-.26f?1:side>.26f?2:3)<<12;
                        }
                        if(!separated.TryGetValue(key,out var groups))separated[key]=groups=new List<int>[subCount];
                        dest=groups[sub]??=new List<int>();
                    }
                    dest.Add(a);dest.Add(b);dest.Add(c);
                }
            }
            if(!changed)continue;
            foreach(var pair in separated)
            {
                Fragment(fragments,pair.Key)?.Add(f,renderer,pair.Value,v);
            }
            if(!cut.TryGetValue(f,out var remaining))
            {
                original[f]=mesh;
                cut[f]=remaining=Object.Instantiate(mesh);
                f.sharedMesh=remaining;
            }
            for(int i=0;i<subCount;i++)remaining.SetTriangles(retained[i],i,false);
        }
        foreach(var piece in fragments.Values)piece.Launch(body,normal,severity);
        if(!bay && (Missing&(Part.Nose|Part.Hood))!=0)bay=ExposedEngine.Fit(root,!body && root.Find("Body"));
    }

    PanelFlight Fragment(Dictionary<int,PanelFlight> fragments,int key)
    {
        if(fragments.TryGetValue(key,out var existing))return existing;
        if(PanelFlight.Active>=(GameGraphics.Level==0?14:32))return null;
        bool glass=((Part)key&Part.Glass)!=0;
        var piece=new GameObject(glass?"Broken glass":"Loose "+(Part)key).AddComponent<PanelFlight>();
        piece.Glass=glass;
        fragments.Add(key,piece);
        flying.Add(piece);
        return piece;
    }
    public bool IsCut(MeshFilter filter)=>original.ContainsKey(filter);
    public void Restore()
    {
        foreach(var pair in original)if(pair.Key)pair.Key.sharedMesh=pair.Value;
        foreach(var mesh in cut.Values)if(mesh)Object.Destroy(mesh);
        foreach(var flight in flying)if(flight)Object.Destroy(flight.gameObject);
        if(bay)Object.Destroy(bay);
        original.Clear();cut.Clear();flying.Clear();Missing=0;
    }
}
