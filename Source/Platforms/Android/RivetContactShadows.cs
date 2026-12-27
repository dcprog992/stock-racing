using UnityEngine;
using System.Collections;

// One small mesh for the entire grid, even on mobile with real-time shadows off.
[RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
public sealed class RivetContactShadows : MonoBehaviour
{
    Mesh mesh;
    CarController[] cars;
    Vector3[] positions;
    Vector2[] uv;
    IEnumerator Start()
    {
        yield return null; // SpeedwayRace creates its opponents in Start.
        cars = FindObjectsByType<CarController>();
        positions = new Vector3[cars.Length*4];
        uv = new Vector2[positions.Length];
        int[] triangles = new int[cars.Length*6];
        for (int i=0; i<cars.Length; i++)
        {
            int v=i*4, t=i*6;
            uv[v] = new Vector2(-1,-1); uv[v+1] = new Vector2(1,-1);
            uv[v+2] = new Vector2(-1,1); uv[v+3] = new Vector2(1,1);
            triangles[t]=v; triangles[t+1]=v+2; triangles[t+2]=v+1;
            triangles[t+3]=v+1; triangles[t+4]=v+2; triangles[t+5]=v+3;
        }
        mesh=new Mesh{name="Rivet car shadows"};
        mesh.MarkDynamic();
        mesh.vertices=positions;
        mesh.uv=uv;
        mesh.triangles=triangles;
        mesh.bounds=new Bounds(Vector3.zero,new Vector3(360,14,170));
        GetComponent<MeshFilter>().sharedMesh=mesh;
    }

    // Same crossfall and transitions as the road. No physics queries or extra lights.
    static float Height(Vector3 p)
    {
        float dx=Mathf.Abs(p.x)-RivetOval.Straight*.5f, z=Mathf.Abs(p.z);
        float radius=dx>0?Mathf.Sqrt(dx*dx+z*z):z;
        float offset=radius-RivetOval.Radius;
        if(offset<=-9f)return 0;
        float inside=dx<=0?dx:Mathf.Atan2(dx,z)*RivetOval.Radius;
        float bank=Mathf.SmoothStep(2,12,(inside+25)/57);
        return (offset+9)*Mathf.Tan(bank*Mathf.Deg2Rad);
    }

    void LateUpdate()
    {
        if(!mesh)return;
        for(int i=0; i<cars.Length;i++)
        {
            var car=cars[i];
            if(!car || !car.gameObject.activeInHierarchy)
            {
                System.Array.Clear(positions,i*4,4);
                continue;
            }
            var p=car.transform.position;
            Vector3 forward=Vector3.ProjectOnPlane(car.transform.forward,Vector3.up).normalized;
            Vector3 right=Vector3.Cross(Vector3.up,forward);
            float contact=1-Mathf.SmoothStep(0,1,(p.y-Height(p)-.38f)/1.45f);
            for(int j=i*4;j<i*4+4;j++)
            {
                Vector3 v=p+(forward*(uv[j].y*3.13f)+right*(uv[j].x*1.53f))*contact;
                v.y=Height(v)+.065f;
                positions[j]=v;
            }
        }
        mesh.SetVertices(positions,0,positions.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
    }

    void OnDestroy(){if(mesh)Destroy(mesh);}
}
