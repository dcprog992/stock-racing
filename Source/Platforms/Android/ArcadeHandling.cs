using UnityEngine;

[DefaultExecutionOrder(10)]
[RequireComponent(typeof(CarController),typeof(Rigidbody))]
public sealed class ArcadeHandling : MonoBehaviour
{
    [SerializeField] ArcadeConfig config;
    CarController car;Rigidbody body;float axis,contactUntil;Vector3 pendingRelief;
    public ArcadeConfig Settings=>config?config:ArcadeConfig.Shared;
    public float SmoothedInput=>axis;
    const string WakeAssistKey="StockRacing.WakeAssist";
    public static bool WakeAssist
    {
        get=>PlayerPrefs.GetInt(WakeAssistKey,1)!=0;
        set=>PlayerPrefs.SetInt(WakeAssistKey,value?1:0);
    }
    CarAerodynamics wakeLeader;
    float correction;
    public float WakeCorrection {get; private set;}

    float Assist(float input,float ceiling)
    {
        var aero=car.Aerodynamics;
        var lead=aero && aero.isActiveAndEnabled ? aero.Leader : null;
        if(!lead || car.IsExternallyDriven || !WakeAssist || Mathf.Abs(input)>=.36f ||
            car.GetBrakePressure()>.08f || car.IsHandbrakeActive() || car.DetachedWheelCount>0)
        {
            correction=0;wakeLeader=null;return 0;
        }
        if(wakeLeader!=lead){correction=0;wakeLeader=lead;}
        var front=lead.GetComponent<Rigidbody>();
        var up=(transform.up+lead.transform.up).normalized;
        var right=CarAerodynamics.WakeRight(transform,lead.transform);
        Vector3 delta=front.worldCenterOfMass-body.worldCenterOfMass;
        float gap=Vector3.Dot(delta,transform.forward);
        float speed=Vector3.Dot(body.linearVelocity,transform.forward);
        float error=Vector3.Dot(delta,right);
        float alignment=Vector3.Dot(transform.forward,lead.transform.forward);
        if(Mathf.Abs(Vector3.Dot(body.linearVelocity,transform.right))>speed*.13f || gap<4.7f || gap>32 || speed<18 || alignment<.985f || Mathf.Abs(error)>1.65f)
        {correction=0;return 0;}

        // Remove apparent lateral motion due to rotation of the reference frame in bends.
        float yaw=Vector3.Dot((body.angularVelocity+front.angularVelocity)*.5f,up);
        float drift=Vector3.Dot(front.linearVelocity-body.linearVelocity,right)-gap*yaw;
        float turn=Mathf.Clamp(error*4.4f+drift*3.8f,-4f,4f);
        // Use the same speed-dependent steering envelope as the driver's input, including tyre slip.
        float target=turn*ceiling/17f;
        float limit=Mathf.Min(.96f,ceiling*.28f);
        float strength=Mathf.InverseLerp(.02f,.25f,aero.EffectiveDraft)*Mathf.InverseLerp(32f,17f,gap);
        strength*=Mathf.InverseLerp(1.65f,1.05f,Mathf.Abs(error))*Mathf.InverseLerp(.985f,.997f,alignment);
        correction=Mathf.Lerp(correction,Mathf.Clamp(target,-limit,limit),1-Mathf.Exp(-11f*Time.fixedDeltaTime));
        return correction*strength*Mathf.InverseLerp(.36f,.04f,Mathf.Abs(input));
    }
    void Awake(){car=GetComponent<CarController>();body=GetComponent<Rigidbody>();}
    public float Steering(float input, float maxAngle, float accelerationLimit,
        bool wheel = true, bool slide = false)
    {
        var s = Settings;
        float target = Mathf.Clamp(input, -1, 1);
        // Horizontal travel sets the axis directly. The speed-dependent limits below still apply.
        if (slide) axis = target;
        else
        {
            bool releasing = Mathf.Abs(target) < Mathf.Abs(axis) || target * axis < 0;
            float rate = releasing ? s.steeringRelease : s.steeringRise;
            if (wheel) rate *= DrivingSettings.TurnRate;
            axis = Mathf.MoveTowards(axis, target, rate * Time.fixedDeltaTime);
        }
        float sensitivity = wheel && !slide ? DrivingSettings.Sensitivity : 1f;
        float exponent = Mathf.Clamp(s.inputExponent / Mathf.Sqrt(sensitivity), .85f, 2.5f);
        float shaped = slide ? axis : Mathf.Sign(axis) * Mathf.Pow(Mathf.Abs(axis), exponent);
        float ceiling=Mathf.Min(maxAngle*Mathf.Clamp(s.steeringBySpeed.Evaluate(car.GetSpeedKmh()),.05f,1f),accelerationLimit);
        // Without stability control the driver can load the front axle past
        // the assisted cornering envelope. Retain the parking angle and input curve.
        if(!car.EspEnabled)
            ceiling=Mathf.Min(maxAngle,ceiling*Mathf.Lerp(1f,1.52f,Mathf.InverseLerp(30,145,car.GetSpeedKmh())));
        float angle=shaped*ceiling;
        if(car.EspAvailable && Mathf.Abs(target)<.02f && !car.IsHandbrakeActive())
        {
            float forward=Vector3.Dot(body.linearVelocity,transform.forward);
            float side=Vector3.Dot(body.linearVelocity,transform.right);
            float slip=Mathf.Atan2(side,Mathf.Max(5,Mathf.Abs(forward)))*Mathf.Rad2Deg;
            angle+=Mathf.Clamp(slip*s.counterSteer,-ceiling*.35f,ceiling*.35f)*Mathf.InverseLerp(8,25,Mathf.Abs(forward));
        }
        WakeCorrection=Assist(target,ceiling);
        return Mathf.Clamp(angle+WakeCorrection,-ceiling,ceiling);
    }
    void FixedUpdate()
    {
        if(!car || !body)return;
        body.maxDepenetrationVelocity=Settings.maxDepenetrationSpeed;
        if(!car.EspAvailable)pendingRelief=Vector3.zero;
        if(pendingRelief.sqrMagnitude>0){body.AddForce(pendingRelief,ForceMode.VelocityChange);pendingRelief=Vector3.zero;}
        if(!car.EspAvailable)return;
        int grounded=0;Vector3 normal=Vector3.zero;
        foreach(var wheel in car.wheelColliders)if(wheel && wheel.GetGroundHit(out var hit)){grounded++;normal+=hit.normal;}
        if(grounded<2 || body.linearVelocity.sqrMagnitude<64)return;
        normal.Normalize();
        Vector3 right=Vector3.ProjectOnPlane(transform.right,normal).normalized;
        float side=Vector3.Dot(body.linearVelocity,right);
        float release=1f-Mathf.SmoothStep(0,1,Mathf.Abs(axis)*3f);
        if(car.IsExternallyDriven)release=.25f;
        var s=Settings;
        body.AddForce(-right*Mathf.Clamp(side*s.lateralDamping*(.3f+.7f*release),-s.maximumSideAcceleration,s.maximumSideAcceleration),ForceMode.Acceleration);
        float forward=Vector3.Dot(body.linearVelocity,transform.forward);
        float wheelbase=Mathf.Abs(car.wheelColliders[0].transform.localPosition.z-car.wheelColliders[2].transform.localPosition.z);
        float desired=forward*Mathf.Tan(car.wheelColliders[0].steerAngle*Mathf.Deg2Rad)/Mathf.Max(1,wheelbase);
        // The extra front tyre angle loads the tyres. It is not a request for extra yaw.
        if (!car.IsExternallyDriven)
        {
            float wheelAngle = car.wheelColliders[0].steerAngle;
            float fullAngle = Mathf.Min(car.maxSteerAngle * s.steeringBySpeed.Evaluate(car.GetSpeedKmh()),
                s.PlayerAngleLimit(forward, wheelbase));
            float fraction = Mathf.Clamp01(Mathf.Abs(wheelAngle) / Mathf.Max(.01f, fullAngle));
            float yawLimit = fraction * s.cornerAcceleration / Mathf.Max(5f, Mathf.Abs(forward));
            desired = Mathf.Clamp(desired, -yawLimit, yawLimit);
        }
        float yaw=Vector3.Dot(body.angularVelocity,normal);
        float damping=Mathf.Clamp((desired-yaw)*s.yawDamping*(.3f+.7f*release),-s.maximumYawAcceleration,s.maximumYawAcceleration);
        body.AddTorque(normal*damping,ForceMode.Acceleration);
        // Distinguish a skid correction from small continuous steering corrections.
        if (!car.IsExternallyDriven && Mathf.Abs(side) > 1.5f && Mathf.Abs(desired - yaw) > .2f && Mathf.Abs(damping) > .65f)
            car.EspActivity.Record();
        if(Time.fixedTime<contactUntil)
        {
            float excess=yaw-Mathf.Clamp(yaw,-s.sideContactYawLimit,s.sideContactYawLimit);
            if (!car.IsExternallyDriven && Mathf.Abs(excess) > .02f) car.EspActivity.Record();
            body.AddTorque(-normal*Mathf.Clamp(excess/Time.fixedDeltaTime,-s.maximumYawAcceleration,s.maximumYawAcceleration),ForceMode.Acceleration);
        }
    }
    void OnCollisionEnter(Collision collision)
    {
        if(!car || !car.EspAvailable || !collision.rigidbody || body.linearVelocity.sqrMagnitude<100)return;
        var other=collision.rigidbody.GetComponent<CarController>();
        if(!other || Vector3.Dot(transform.forward,other.transform.forward)<.9f || collision.relativeVelocity.magnitude>Settings.softClosingSpeed)return;
        for(int i=0;i<collision.contactCount;i++)
        {
            var contact=collision.GetContact(i);
            if(Mathf.Abs(Vector3.Dot(contact.normal,transform.right))<.8f)continue;
            float impulse=collision.impulse.magnitude/Mathf.Max(1,body.mass);
            if(impulse>Settings.softClosingSpeed)return;
            // Return a bounded fraction of the separation impulse, on the next physics step.
            pendingRelief-=contact.normal*Mathf.Min(Settings.maximumReliefVelocity,impulse*Settings.sideImpulseRelief);
            pendingRelief=Vector3.ClampMagnitude(pendingRelief,Settings.maximumReliefVelocity);
            contactUntil=Time.fixedTime+.25f;break;
        }
    }
    void OnDisable(){axis=0;pendingRelief=Vector3.zero;}
}
