using UnityEngine;

// A mass at the end of a short cord. Directions and tangential velocity
// are in world space, so rotating the body does not rotate gravity.
[DefaultExecutionOrder(40)]
public sealed class MirrorPendulum : MonoBehaviour
{
    Rigidbody car;
    Transform frame;
    Vector3 direction, tangent, previousVelocity, socket;
    float length,damping,cone;
    bool sampled;

    public void Attach(Rigidbody owner,bool dice)
    {
        frame=transform.parent;
        car=owner;
        socket=car.transform.InverseTransformPoint(transform.position);
        length=dice?.118f:.127f;
        damping=dice?2.45f:3.85f;
        cone=(dice?40f:47f)*Mathf.Deg2Rad;
        direction=-frame.up;
        sampled=false;
    }

    void OnDisable(){sampled=false;}

    void FixedUpdate()
    {
        if(!car || !frame)return;
        float dt=Time.fixedDeltaTime;
        var pivot=car.position+car.rotation*Vector3.Scale(socket,car.transform.lossyScale);
        Vector3 velocity=car.GetPointVelocity(pivot);
        if(!sampled)
        {
            direction=-frame.up;
            tangent=Vector3.zero;
            previousVelocity=velocity;
            sampled=true;
        }
        Vector3 acceleration=Vector3.ClampMagnitude((velocity-previousVelocity)/dt,48f);
        previousVelocity=velocity;
        Vector3 load=Physics.gravity-acceleration;
        // Project both the load and velocity onto the tangent plane. Two
        // small steps keep the short pendulum stable under abrupt impacts.
        float h=dt*.5f;
        Vector3 rest=-frame.up;
        for(int i=0;i<2;i++)
        {
            tangent+=Vector3.ProjectOnPlane(load,direction)*(h/length);
            tangent*=Mathf.Exp(-damping*h);
            direction=(direction+tangent*h).normalized;
            if(Vector3.Dot(rest,direction)<Mathf.Cos(cone))
            {
                direction=Vector3.RotateTowards(rest,direction,cone,0);
                Vector3 edge=-Vector3.ProjectOnPlane(rest,direction).normalized;
                tangent-=edge*(1.12f*Mathf.Max(0,Vector3.Dot(tangent,edge)));
            }
            tangent=Vector3.ProjectOnPlane(tangent,direction);
        }
    }

    void LateUpdate()
    {
        if(!sampled || !frame)return;
        transform.localRotation=Quaternion.FromToRotation(Vector3.down,frame.InverseTransformDirection(direction));
    }
}
