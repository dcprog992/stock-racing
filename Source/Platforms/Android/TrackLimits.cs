using UnityEngine;

// The two tracks have different infields. Rivet is an exact stadium. VELA's
// collision mesh includes the grass, so use the outer boundary from the minimap.
internal sealed class TrackLimits
{
    const int Samples=512;
    static Vector2[] vela;
    readonly bool rivet;
    float outsideTime, insideTime;
    internal bool InvalidRecord {get; private set;}
    internal bool OffTrack {get; private set;}
    internal bool Warning {get; private set;}
    internal TrackLimits(string circuit)
    {
        rivet=circuit==GameFlow.RivetScene;
        if(!rivet && circuit==GameFlow.VelaScene && vela==null)
            vela=BuildBoundary(Resources.Load<MinimapTrackData>("MinimapTrack"));
    }

    static Vector2[] BuildBoundary(MinimapTrackData road)
    {
        if(!road || road.borderEdges.Length==0)return null;
        var edge=new Vector2[Samples];
        for(int i=0;i<Samples;i++)
        {
            float a=i*2*Mathf.PI/Samples;
            var ray=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            var normal=new Vector2(-ray.y,ray.x);
            float furthest=0;
            for(int j=0;j+1<road.borderEdges.Length;j+=2)
            {
                var p=road.vertices[road.borderEdges[j]];
                var q=road.vertices[road.borderEdges[j+1]];
                float u=Vector2.Dot(p,normal),v=Vector2.Dot(q,normal);
                if((u>0)==(v>0))continue;
                furthest=Mathf.Max(furthest,Vector2.Dot(p+(q-p)*(u/(u-v)),ray));
            }
            edge[i]=ray*furthest;
        }
        return edge;
    }

    internal float Depth(Vector3 p)
    {
        if(rivet)
        {
            float dx=Mathf.Max(0,Mathf.Abs(p.x)-RivetOval.Straight*.5f);
            return RivetOval.Radius-RivetOval.HalfWidth-Mathf.Sqrt(dx*dx+p.z*p.z);
        }
        if(vela==null)return 0;
        var point=new Vector2(p.x,p.z);
        int i=Mathf.FloorToInt(Mathf.Atan2(p.z,p.x)*(Samples/(2*Mathf.PI)))+Samples;
        float nearest=float.MaxValue;
        // The legal strip is about 24–27 m wide. Allow extra room at the apron.
        for(int n=i-4;n<=i+4;n++)
        {
            var a=vela[n%Samples];
            var d=vela[(n+1)%Samples]-a;
            var rel=point-a;
            float t=Mathf.Clamp01(Vector2.Dot(d,rel)/Mathf.Max(.001f,d.sqrMagnitude));
            nearest=Mathf.Min(nearest,(rel-d*t).sqrMagnitude);
        }
        return Mathf.Sqrt(nearest)-29f;
    }

    internal void Step(CarController car,Rigidbody body,float dt)
    {
        float depth=Depth(body.position);
        int contacts=0;
        if(depth>.1f)
            foreach(var wheel in car.wheelColliders)
                if(wheel && wheel.enabled && wheel.isGrounded)contacts++;
        OffTrack=contacts>=2;
        if(!OffTrack)
        {
            insideTime+=dt;
            if(insideTime>.14f){outsideTime=0;Warning=false;}
            car.InfieldGrip=1;
            return;
        }
        insideTime=0;
        outsideTime+=dt;
        float weight=Mathf.InverseLerp(.08f,.36f,outsideTime)*Mathf.Lerp(.6f,1,Mathf.InverseLerp(.1f,2,depth));
        car.InfieldGrip=1-.32f*weight;
        var velocity=body.linearVelocity;
        velocity.y=0;
        float speed=velocity.magnitude;
        // Leave steering, vertical velocity and the ability to drive back onto the track intact.
        if(speed>10f)
        {
            float drag=Mathf.Min((speed-10f)/dt,Mathf.Lerp(7f,23f,Mathf.InverseLerp(10,32,speed)));
            body.AddForce(-velocity.normalized*(weight*drag),ForceMode.Acceleration);
        }
        if(outsideTime>.32f && speed>10f)Warning=InvalidRecord=true;
    }
}
