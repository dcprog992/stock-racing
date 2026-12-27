using UnityEngine;

// A single short pressure pulse as the floor is exposed. Only horizontal
// airflow counts, so gravity during a fall cannot produce a second takeoff.
public struct Blowover
{
    public const float Threshold=225f/3.6f;
    const float TriggerCosine=.5f; // 60 degrees from the direction of travel.
    const float Burst=.90f;
    // A car can cross the entry speed and yaw through 60 degrees a few
    // physics steps later. Keep the pressure window, never the old velocity.
    const float Window=.48f;
    const float ExitSpeed=188f/3.6f;
    float elapsed,window;
    bool started;
    public bool FlapsOpen { get; private set; }
    public float Lift { get; private set; }
    public void Step(Rigidbody body,float downforce,float dt)
    {
        var t=body.transform;
        var flow=body.linearVelocity;
        flow.y=0;
        float speed2=flow.sqrMagnitude;
        float upright=t.up.y;
        var nose=t.forward;
        nose.y=0;
        float speed=Mathf.Sqrt(speed2);
        float cosine=speed>.1f && nose.sqrMagnitude>.01f ?
            Vector3.Dot(nose.normalized,flow)/speed:1f;
        FlapsOpen=cosine<0 && upright>.25f && speed>ExitSpeed;
        Lift=0;
        window=Mathf.Max(0,window-dt);
        if(upright>.75f && (speed<ExitSpeed || cosine>.82f))
        {
            started=false;
            elapsed=0;
        }
        if(speed<ExitSpeed)window=0;
        if(!started && upright>.66f && speed>Threshold)window=Window;
        if(!started && window>0 && cosine<TriggerCosine && upright>.55f)
        {
            started=true;
            window=0;
        }
        if(started)elapsed=Mathf.Min(Burst,elapsed+dt);
        if(!started || cosine>=TriggerCosine || upright<.15f || speed<=ExitSpeed)
        {
            body.AddForce(Vector3.down*(downforce*speed2*Mathf.Clamp01(upright)));
            return;
        }

        float exposure=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(TriggerCosine,.19f,cosine));
        exposure*=Mathf.InverseLerp(ExitSpeed,Threshold,speed)*Mathf.InverseLerp(.15f,.78f,upright);
        float pulse=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.50f,Burst,elapsed));
        // At reverse flow the deployed roof panels bleed 55% of lift.
        Lift=Mathf.Min(55f,.0076f*speed2)*(FlapsOpen?.45f:1)*exposure*pulse;
        if(Lift<=0)return;
        float lateral=Vector3.Dot(flow,t.right)/speed;
        Vector3 lever=t.right*(lateral*.59f)+nose.normalized*(Mathf.Min(0,cosine)*1.12f);
        body.AddForceAtPosition(Vector3.up*(Lift*body.mass),body.worldCenterOfMass+lever);
    }
}
