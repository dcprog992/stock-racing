using System.Collections.Generic;
using UnityEngine;

// A single mesh for the engine and crash structure behind the stock-car nose.
// Spawned only after a panel comes off. Priora has its own engine geometry.
public static class ExposedEngine
{
    static readonly Color32 frame=new(66,70,76,0),steel=new(165,168,173,0),
        dark=new(30,34,41,0),red=new(186,47,37,0),aluminium=new(119,127,132,0);
    static Mesh engine;
    static Material finish;

    public static GameObject Fit(Transform root,bool stockPreview=false)
    {
        var rig=root.GetComponentInChildren<SR01Rig>();
        if(!rig && !stockPreview)return null;
        if(!engine)engine=Build();
        if(!finish)finish=new Material(Resources.Load<Shader>("Rims/Alloy"));
        var go=new GameObject("Exposed engine"){layer=root.gameObject.layer};
        go.transform.SetParent(stockPreview?root:rig.transform,false);
        go.AddComponent<MeshFilter>().sharedMesh=engine;
        go.AddComponent<MeshRenderer>().sharedMaterial=finish;
        return go;
    }
    static Mesh Build()
    {
        var v=new List<Vector3>();var c=new List<Color32>();var uv=new List<Vector2>();var ix=new List<int>();
        void Face(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Color32 paint)
        {
            int k=v.Count;
            v.Add(a);v.Add(b);v.Add(d);v.Add(e);
            for(int i=0;i<4;i++){c.Add(paint);uv.Add(new Vector2(.64f,.41f));}
            ix.Add(k);ix.Add(k+1);ix.Add(k+2);ix.Add(k);ix.Add(k+2);ix.Add(k+3);
        }
        void Box(Vector3 center,Vector3 size,Color32 paint,float tilt=0)
        {
            var r=Quaternion.AngleAxis(tilt,Vector3.forward);
            var x=r*Vector3.right*(.5f*size.x);var y=r*Vector3.up*(.5f*size.y);var z=Vector3.forward*(.5f*size.z);
            void Cap(Vector3 u,Vector3 w,Vector3 n)
            {
                var p=center+n;
                Face(p-u-w,p+u-w,p+u+w,p-u+w,paint);
                p=center-n;
                Face(p-u-w,p-u+w,p+u+w,p+u-w,paint);
            }
            Cap(x,y,z);Cap(y,z,x);Cap(z,x,y);
        }
        void Tube(Vector3 a,Vector3 b,float radius,Color32 paint)
        {
            var d=(b-a).normalized;
            var u=Vector3.Cross(d,Mathf.Abs(d.y)>.9f?Vector3.right:Vector3.up).normalized*radius;
            var w=Vector3.Cross(d,u);
            Vector3 Ring(int k)=>u*Mathf.Cos(k*Mathf.PI/4)+w*Mathf.Sin(k*Mathf.PI/4);
            for(int i=0;i<8;i++){
                var h=Ring(i);var j=Ring(i+1);
                Face(a+h,a+j,b+j,b+h,paint);
            }
        }
        Box(new Vector3(0,.35f,1.42f),new Vector3(.65f,.43f,.83f),frame);
        Box(new Vector3(0,.58f,1.42f),new Vector3(.29f,.22f,.6f),aluminium);
        Box(new Vector3(0,.693f,1.39f),new Vector3(.34f,.09f,.48f),dark);
        Box(new Vector3(0,.56f,1.78f),new Vector3(.24f,.18f,.33f),dark);
        Box(new Vector3(0,.4f,1.96f),new Vector3(1.11f,.48f,.135f),frame);
        Box(new Vector3(0,.4f,2.035f),new Vector3(.99f,.4f,.02f),dark);
        for(int i=0;i<16;i++)
            Box(new Vector3(0,.218f+.024f*i,2.049f),new Vector3(.98f,.007f,.012f),aluminium);
        Box(new Vector3(0,.63f,1.96f),new Vector3(1.19f,.047f,.158f),aluminium);
        Box(new Vector3(0,.36f,2.135f),new Vector3(1.43f,.118f,.1f),frame);
        Tube(new Vector3(-.72f,.205f,2.098f),new Vector3(.72f,.205f,2.098f),.036f,aluminium);
        for(int i=0;i<5;i++)
            Box(new Vector3(0,.742f,1.24f+i*.074f),new Vector3(.278f,.014f,.019f),aluminium);
        foreach(int s in new[]{-1,1}){
            Box(new Vector3(.265f*s,.548f,1.42f),new Vector3(.225f,.2f,.665f),steel,-s*28);
            Box(new Vector3(.298f*s,.626f,1.42f),new Vector3(.192f,.091f,.624f),red,-s*28);
            Box(new Vector3(.31f*s,.67f,1.42f),new Vector3(.047f,.02f,.516f),aluminium,-s*28);
            Box(new Vector3(.54f*s,.399f,1.975f),new Vector3(.08f,.475f,.14f),steel);
            Tube(new Vector3(.63f*s,.72f,1.09f),new Vector3(.536f*s,.585f,1.94f),.031f,frame);
            Tube(new Vector3(.6f*s,.25f,1.78f),new Vector3(.64f*s,.37f,2.14f),.06f,frame);
            Tube(new Vector3(.4f*s,.37f,2.13f),new Vector3(.16f*s,.622f,2.022f),.021f,steel);
            for(int i=0;i<4;i++){
                float z=1.19f+.144f*i;
                Tube(new Vector3(.35f*s,.54f,z),new Vector3(.47f*s,.416f,z),.034f,aluminium);
                Tube(new Vector3(.47f*s,.416f,z),new Vector3(.43f*s,.22f,1.12f),.034f,aluminium);
            }
        }
        var result=new Mesh{name="Stock crash structure"};
        result.SetVertices(v);result.SetColors(c);result.SetUVs(0,uv);result.SetTriangles(ix,0);result.RecalculateNormals();
        return result;
    }
}
