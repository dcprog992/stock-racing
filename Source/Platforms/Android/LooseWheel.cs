using UnityEngine;

// A convex tyre shares one beveled contact shape across the whole field.
// The original pivot's local X is the axle, including on the left side.
public static class LooseWheel
{
    static Mesh tread;
    static PhysicsMaterial rubber;
    public static Collider Create(Transform wheel,float radius,float mass)
    {
        if(!tread)tread=BuildTread();
        if(!rubber)rubber=new PhysicsMaterial("Loose tyre"){
            staticFriction=.83f,dynamicFriction=.64f,bounciness=.16f,
            frictionCombine=PhysicsMaterialCombine.Maximum,bounceCombine=PhysicsMaterialCombine.Maximum
        };
        var shape=new GameObject("Tread").transform;
        shape.SetParent(wheel,false);
        var scale=wheel.lossyScale;
        shape.localScale=new Vector3(radius/Mathf.Max(.001f,Mathf.Abs(scale.x)),
            radius/Mathf.Max(.001f,Mathf.Abs(scale.y)),radius/Mathf.Max(.001f,Mathf.Abs(scale.z)));
        var rigid=wheel.gameObject.AddComponent<Rigidbody>();
        rigid.mass=Mathf.Max(1f,mass);
        var contact=shape.gameObject.AddComponent<MeshCollider>();
        contact.convex=true;
        contact.sharedMesh=tread;
        contact.sharedMaterial=rubber;
        contact.contactOffset=.006f;
        rigid.maxDepenetrationVelocity=2;
        rigid.maxAngularVelocity=310f;
        rigid.angularDamping=.28f;
        rigid.linearDamping=.065f;
        rigid.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        rigid.interpolation=RigidbodyInterpolation.Interpolate;
        // The rim and rubber concentrate more mass near the circumference than a solid disc.
        rigid.inertiaTensorRotation=Quaternion.identity;
        rigid.inertiaTensor=new Vector3(.69f,.40f,.40f)*(rigid.mass*radius*radius);
        return contact;
    }
    static Mesh BuildTread()
    {
        const int steps=20;
        var rings=new Vector2[]{new(-.43f,.86f),new(-.33f,1),new(.33f,1),new(.43f,.86f)};
        var vertices=new Vector3[steps*rings.Length];
        var faces=new int[6*((rings.Length-1)*steps+steps-2)];
        int n=0;
        void Tri(int i,int j,int k){faces[n++]=i;faces[n++]=j;faces[n++]=k;}
        for(int i=0;i<steps;i++)
        {
            float a=2*Mathf.PI*i/steps;
            int j=(i+1)%steps;
            for(int r=0;r<rings.Length;r++)
            {
                int p=r*steps+i,q=r*steps+j;
                vertices[p]=new Vector3(rings[r].x,rings[r].y*Mathf.Sin(a),rings[r].y*Mathf.Cos(a));
                if(r==0)continue;
                Tri(p-steps,p,q);Tri(p-steps,q,q-steps);
            }
            if(i==0 || i==steps-1)continue;
            int end=(rings.Length-1)*steps;
            Tri(0,i,j);Tri(end,end+j,end+i);
        }
        var result=new Mesh{name="Loose wheel collision",vertices=vertices,triangles=faces};
        result.RecalculateBounds();
        return result;
    }
}
