using UnityEngine;
using UnityEngine.Rendering;
public sealed class PersistentSkidmarks:MonoBehaviour
{
    static PersistentSkidmarks store;Mesh mesh;Material material;Vector3[] vertices;Color[] colors;float[] times;int[] triangles;int slot;bool dirty;float fadeTick;
    public static void Add(Vector3 from,Vector3 to,Vector3 normal,float opacity)
    {
        if(!store){var go=new GameObject("Persistent skidmarks",typeof(MeshFilter),typeof(MeshRenderer));store=go.AddComponent<PersistentSkidmarks>();store.Initialize();}
        var s=store;int v=s.slot*4;Vector3 side=Vector3.Cross(normal,(to-from).normalized)*PackRacingConfig.Shared.skidWidth*.5f;
        from+=normal*.025f;to+=normal*.025f;s.vertices[v]=from-side;s.vertices[v+1]=from+side;s.vertices[v+2]=to+side;s.vertices[v+3]=to-side;
        s.times[s.slot]=Time.time;for(int i=0;i<4;i++)s.colors[v+i]=new Color(.035f,.035f,.035f,Mathf.Clamp01(opacity)*.6f);
        s.slot=(s.slot+1)%s.times.Length;s.dirty=true;
    }
    void Initialize()
    {
        int count=PackRacingConfig.Shared.skidSegments;vertices=new Vector3[count*4];colors=new Color[count*4];times=new float[count];triangles=new int[count*6];
        for(int i=0;i<count;i++){int v=i*4,t=i*6;triangles[t]=v;triangles[t+1]=v+2;triangles[t+2]=v+1;triangles[t+3]=v;triangles[t+4]=v+3;triangles[t+5]=v+2;}
        mesh=new Mesh{name="Pooled tyre marks"};mesh.MarkDynamic();mesh.vertices=vertices;mesh.colors=colors;mesh.triangles=triangles;GetComponent<MeshFilter>().sharedMesh=mesh;
        material=new Material(SmokeVisuals.Material(false));material.mainTexture=Texture2D.whiteTexture;var renderer=GetComponent<MeshRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
    void LateUpdate()
    {
        if(Time.time>=fadeTick){fadeTick=Time.time+.2f;for(int i=0;i<times.Length;i++){float fade=Mathf.Clamp01((Time.time-times[i])/PackRacingConfig.Shared.skidLifetime);if(fade>.8f){for(int j=0;j<4;j++)colors[i*4+j].a=Mathf.Min(colors[i*4+j].a,(1-fade)*3);dirty=true;}}}
        if(!dirty)return;mesh.vertices=vertices;mesh.colors=colors;mesh.RecalculateBounds();dirty=false;
    }
    void OnDestroy(){if(store==this)store=null;if(mesh)Destroy(mesh);if(material)Destroy(material);}
}
public sealed class TyreMarkEmitter:MonoBehaviour
{
    CarController car;Vector3[] last=new Vector3[4];bool[] connected=new bool[4];
    void Awake(){car=GetComponent<CarController>();}
    void FixedUpdate()
    {
        for(int i=0;i<4;i++)
        {
            var wheel=car.wheelColliders[i];
            if(!wheel || !wheel.enabled || !wheel.GetGroundHit(out var hit) || car.GetSpeedKmh()<12){connected[i]=false;continue;}
            float slip=Mathf.Max(Mathf.Abs(hit.sidewaysSlip),Mathf.Abs(hit.forwardSlip));
            bool marking=slip>.22f || (car.GetBrakePressure()>.5f && slip>.08f) || (i>=2 && car.IsHandbrakeActive());
            if(!marking){connected[i]=false;continue;}
            if(connected[i]){float distance=Vector3.Distance(last[i],hit.point);if(distance<.3f)continue;if(distance<6)PersistentSkidmarks.Add(last[i],hit.point,hit.normal,Mathf.Clamp01(slip+car.GetBrakePressure()*.3f));}
            last[i]=hit.point;connected[i]=true;
        }
    }
}
