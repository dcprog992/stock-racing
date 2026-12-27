using System.Collections.Generic;
using UnityEngine;

// Lightweight ballistic debris. Sweeps against static scenery only, so a
// loose panel can't snag a wheel collider or launch another car.
public sealed class PanelFlight : MonoBehaviour
{
    static readonly RaycastHit[] hits=new RaycastHit[16];
    public static int Active {get;private set;}
    public bool Glass;
    readonly List<Mesh> owned=new();
    Vector3 velocity,spin;
    Bounds extent;
    int bounces;

    void Awake()=>Active++;
    public void Add(MeshFilter source,MeshRenderer renderer,List<int>[] groups,Vector3[] vertices)
    {
        var copy=Instantiate(source.sharedMesh);
        owned.Add(copy);
        var bounds=new Bounds();
        bool first=true;
        for(int i=0;i<groups.Length;i++)
        {
            if(groups[i]==null){copy.SetTriangles(System.Array.Empty<int>(),i,false);continue;}
            copy.SetTriangles(groups[i],i,false);
            foreach(int index in groups[i])
            {
                if(first){bounds=new Bounds(vertices[index],Vector3.zero);first=false;}
                else bounds.Encapsulate(vertices[index]);
            }
        }
        copy.bounds=bounds;
        Attach(source,renderer,copy);
    }
    public void Attach(MeshFilter source,MeshRenderer renderer,Mesh copy)
    {
        var t=source.transform;
        var piece=new GameObject(source.name);
        piece.transform.SetParent(transform,false);
        piece.transform.SetPositionAndRotation(t.position,t.rotation);
        piece.transform.localScale=t.lossyScale;
        piece.AddComponent<MeshFilter>().sharedMesh=copy;
        var r=piece.AddComponent<MeshRenderer>();
        r.sharedMaterials=renderer.sharedMaterials;
        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        if(transform.childCount==1)extent=r.bounds;else extent.Encapsulate(r.bounds);
    }
    public void Launch(Rigidbody body,Vector3 normal,float speed)
    {
        // Put the pivot at the detached fragment, not the car's origin.
        Vector3 center=extent.center;
        foreach(Transform child in transform)child.position-=center;
        transform.position=center;
        velocity=body.GetPointVelocity(center)*.78f+normal*1.6f+Random.insideUnitSphere*(Glass?4:1.55f);
        velocity.y=Mathf.Clamp(velocity.y+speed*.16f,1.8f,9f);
        spin=Random.onUnitSphere*(Glass?950:Random.Range(225,510));
        Destroy(gameObject,Glass?1.65f:5.5f);
    }
    void FixedUpdate()
    {
        float dt=Time.fixedDeltaTime;
        velocity+=Physics.gravity*dt;
        velocity*=1f/(1f+dt*(Glass?.64f:.19f));
        Vector3 from=transform.position,delta=velocity*dt;
        float range=delta.magnitude+.043f;
        int n=Physics.RaycastNonAlloc(from,delta,hits,range,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        int nearest=-1;
        for(int i=0;i<n;i++)if(!hits[i].rigidbody && hits[i].distance<range)
        {nearest=i;range=hits[i].distance;}
        if(nearest>=0)
        {
            var hit=hits[nearest];
            transform.position=hit.point+hit.normal*.047f;
            velocity=Vector3.Reflect(velocity,hit.normal)*.51f;
            spin*=.57f;
            if(++bounces>=3){Destroy(gameObject);return;}
        }
        else transform.position=from+delta;
        transform.Rotate(spin*dt,Space.World);
    }
    void OnDestroy()
    {
        Active--;
        foreach(var mesh in owned)if(mesh)Destroy(mesh);
    }
}
