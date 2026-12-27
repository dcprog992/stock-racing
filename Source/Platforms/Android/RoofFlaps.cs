using UnityEngine;

// A single draw for both flaps, only instantiated on the first reverse slide.
public sealed class RoofFlaps : MonoBehaviour
{
    Mesh mesh;
    Material finish;
    float angle;
    public static RoofFlaps Fit(CarController car)
    {
        var rig=car.GetComponentInChildren<SR01Rig>();
        var model=rig?rig.transform:car.GetComponent<PrioraCluster>()?.Visual;
        if(!model)return null;
        string n=model.name;
        float y=!rig?1.574f:n.StartsWith("K02")?1.344f:n.StartsWith("R03")?1.370f:n.StartsWith("S04")?1.309f:1.354f;
        var go=new GameObject("Roof flaps"){layer=model.gameObject.layer};
        var t=go.transform;
        t.SetParent(model,false);
        t.localPosition=rig?new Vector3(0,y,-.33f):new Vector3(.309f,y*1.89f-.48f,-.33f*1.89f-.185f);
        t.localScale=Vector3.one*(rig?1:1.89f);
        var flaps=go.AddComponent<RoofFlaps>();
        flaps.Build();
        return flaps;
    }
    void Build()
    {
        var p=new Vector3[24];var tint=new Color32[24];var uv=new Vector2[24];
        var indices=new int[2*2*4*6]; // two flaps, two spans, four quads per span
        int k=0;
        for(int side=0;side<2;side++){
            float s=side==0?-1:1;
            for(int j=0;j<3;j++){
                float z=j==0?0:j==1?-.224f:-.243f;
                int start=side*12+j*4;
                for(int i=0;i<4;i++){
                    int a=start+i;
                    bool outer=i==1 || i==2;
                    float x=outer?.366f+.065f*z:.058f-.055f*z;
                    p[a]=new Vector3(x*s,(outer?-.009f:0)+(i<2?.005f:-.005f),z);
                    tint[a]=j==2?new Color32(246,164,34,0):new Color32(49,54,62,0);
                    uv[a]=new Vector2(.66f,.42f);
                    if(j==2)continue;
                    int b=start+(i+1)%4;
                    indices[k++]=a;indices[k++]=b;indices[k++]=a+4;
                    indices[k++]=b;indices[k++]=b+4;indices[k++]=a+4;
                }
            }
        }
        mesh=new Mesh{name="Hinged roof flaps",vertices=p,triangles=indices,colors32=tint,uv=uv};
        mesh.RecalculateNormals();
        gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        finish=new Material(Resources.Load<Shader>("Rims/Alloy"));
        gameObject.AddComponent<MeshRenderer>().sharedMaterial=finish;
    }
    public void Deploy(bool open,float dt)
    {
        if(!open && angle==0)return;
        angle=Mathf.MoveTowards(angle,open?68:0,(open?560:215)*dt);
        gameObject.SetActive(angle>0);
        transform.localRotation=Quaternion.Euler(angle,0,0);
    }
    void OnDestroy()
    {
        if(mesh)Destroy(mesh);
        if(finish)Destroy(finish);
    }
}
