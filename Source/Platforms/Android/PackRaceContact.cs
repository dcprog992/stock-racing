using System;
using UnityEngine;

[DefaultExecutionOrder(20)]
[RequireComponent(typeof(CarController),typeof(Rigidbody))]
public sealed class PackRaceContact:MonoBehaviour
{
    
    CarController car;Rigidbody body;Mesh hull;float stableUntil,bumpUntil,slingUntil,nextBump,nextSling,charge,lastDraft,steering,shakeUntil;
    CarAerodynamics lastLeader;Vector3 previousVelocity,wallNormal;float wallUntil;Vector3 pendingRelief;bool wallPending;static readonly RaycastHit[] wallHits=new RaycastHit[16];float scrapeLevel;AudioSource sound,scrape;AudioClip thump,scrapeClip;
    float guardUntil=-1f, entryRise;
    public event Action<string> Feedback;
    internal event Action<ManeuverBonus.Kind> Initiated;
    internal float LastVehicleContact { get; private set; } = float.NegativeInfinity;
    public bool SlingReady => lastLeader && charge >= PackRacingConfig.Shared.chargeSeconds && Time.time > nextSling;
    public bool CanBump => Time.time >= nextBump;
    public float Burst=>Mathf.Max(Mathf.Clamp01((bumpUntil-Time.time)/PackRacingConfig.Shared.bumpDuration),Mathf.Clamp01((slingUntil-Time.time)/PackRacingConfig.Shared.slingDuration));
    public float PowerMultiplier=>1f+Mathf.Max(Time.time<bumpUntil?PackRacingConfig.Shared.bumpPower:0,Time.time<slingUntil?PackRacingConfig.Shared.slingPower:0);
    public float SpeedMultiplier=>Time.time<slingUntil?1f+PackRacingConfig.Shared.slingPower:1f;
    public float CameraShake=>Time.time<shakeUntil?PackRacingConfig.Shared.shake:0;
    public void FlybyShake(){shakeUntil=Time.time+.2f;}
    void Awake()
    {
        car=GetComponent<CarController>();body=GetComponent<Rigidbody>();previousVelocity=body.linearVelocity;
        foreach(var box in GetComponents<BoxCollider>())if(box.enabled && !box.isTrigger)
        {
            hull=BuildHull(box.center,box.size,PackRacingConfig.Shared.noseBevel);var shape=gameObject.AddComponent<MeshCollider>();shape.sharedMesh=hull;shape.convex=true;shape.sharedMaterial=PackTrackSurface.Sliding;shape.contactOffset=.02f;box.enabled=false;break;
        }
        foreach(var collider in GetComponents<Collider>())if(collider is not WheelCollider)collider.sharedMaterial=PackTrackSurface.Sliding;
    }
    public static Mesh BuildHull(Vector3 center,Vector3 size,float fraction)
    {
        float x=size.x*.5f,z=size.z*.5f,y=size.y*.5f,b=Mathf.Min(x,z)*Mathf.Clamp(fraction,.01f,.25f);
        Vector2[] ring={new(-x+b,-z),new(x-b,-z),new(x,-z+b),new(x,z-b),new(x-b,z),new(-x+b,z),new(-x,z-b),new(-x,-z+b)};
        var vertices=new Vector3[16];for(int i=0;i<8;i++){vertices[i]=center+new Vector3(ring[i].x,-y,ring[i].y);vertices[i+8]=center+new Vector3(ring[i].x,y,ring[i].y);}
        var tris=new int[84];int n=0;
        for(int i=1;i<7;i++){tris[n++]=0;tris[n++]=i;tris[n++]=i+1;tris[n++]=8;tris[n++]=i+9;tris[n++]=i+8;}
        for(int i=0;i<8;i++){int j=(i+1)%8;tris[n++]=i;tris[n++]=j+8;tris[n++]=j;tris[n++]=i;tris[n++]=i+8;tris[n++]=j+8;}
        var mesh=new Mesh{name="Beveled racing chassis"};mesh.vertices=vertices;mesh.triangles=tris;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    bool StabilizeBump => car.IsExternallyDriven || (car.EspAvailable && ArcadeHandling.WakeAssist);
    public float AlignSteering(float desired)
    {
        steering=StabilizeBump && Time.time<stableUntil?Mathf.MoveTowards(steering,desired,PackRacingConfig.Shared.alignmentRate*Time.fixedDeltaTime):desired;return steering;
    }
    void FixedUpdate()
    {
        var s=PackRacingConfig.Shared;
        if(pendingRelief.sqrMagnitude>0){if(StabilizeBump)body.linearVelocity+=pendingRelief;pendingRelief=Vector3.zero;}
        if(Time.fixedTime<=guardUntil && !body.isKinematic && car.LiftAcceleration<9.81f)
        {
            // Do not turn a barrier seam or compressed suspension into a second launch.
            // Keep the rise the car already had on approach, including a change of grade.
            Vector3 velocity=body.linearVelocity;
            if(velocity.y>entryRise)
            {
                velocity.y=entryRise;
                body.linearVelocity=velocity;
            }
        }
        if(wallPending)
        {
            wallPending=false;
            // Only project in the track plane. Restoring the 3D tangent used to pump
            // vertical speed into the car at successive contacts on an angled wall.
            Vector3 sideNormal=Vector3.ProjectOnPlane(wallNormal,Vector3.up).normalized;
            Vector3 along=Vector3.Cross(sideNormal,Vector3.up);
            if(Vector3.Dot(previousVelocity,along)<0)along=-along;
            float prior=Vector3.Dot(previousVelocity,along);
            Vector3 v=body.linearVelocity;
            float speed=Vector3.Dot(v,along);
            if(prior>s.minimumWallSpeed && speed>prior*.55f && transform.up.y>.55f)
            {
                float outward=Vector3.Dot(v,sideNormal);
                float wanted=prior*Mathf.Exp(-s.wallBleed*Time.fixedDeltaTime);
                // Keep a small exit velocity. Never restart a car that has come to a stop.
                float exit=Mathf.Clamp(outward,.35f,s.wallOutwardSpeed);
                float recovered=Mathf.Clamp(wanted-speed,0,1.5f);
                v+=sideNormal*(exit-outward)+along*recovered;
                body.linearVelocity=v;
                float angle=Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.forward,Vector3.up),along,Vector3.up)*Mathf.Deg2Rad;
                float yaw=body.angularVelocity.y;
                float targetYaw=Mathf.Clamp(angle*s.wallAlign,-1,1);
                float settled=Mathf.Lerp(yaw,targetYaw,1f-Mathf.Exp(-s.wallYawDamping*Time.fixedDeltaTime));
                if(car.EspAvailable)body.angularVelocity+=Vector3.up*(Mathf.Clamp(settled,-s.wallYawLimit,s.wallYawLimit)-yaw);
            }
        }
        int grounded=0;Vector3 normal=Vector3.zero;foreach(var wheel in car.wheelColliders)if(wheel && wheel.GetGroundHit(out var hit)){grounded++;normal+=hit.normal;}
        if(grounded>=2 && Time.time<stableUntil && StabilizeBump)
        {
            normal.Normalize();float speed=Vector3.Dot(body.linearVelocity,transform.forward);
            float wheelbase=Mathf.Abs(car.wheelColliders[0].transform.localPosition.z-car.wheelColliders[2].transform.localPosition.z);
            float target=speed*Mathf.Tan(car.wheelColliders[0].steerAngle*Mathf.Deg2Rad)/Mathf.Max(1,wheelbase);
            float yaw=Vector3.Dot(body.angularVelocity,normal);body.AddTorque(normal*Mathf.Clamp((target-yaw)*s.yawStrength,-6,6),ForceMode.Acceleration);
            float side=Vector3.Dot(body.linearVelocity,transform.right);body.AddForce(-transform.right*Mathf.Clamp(side*4,-8,8),ForceMode.Acceleration);
        }
        {
            var aero=car.Aerodynamics;float draft=aero?aero.EffectiveDraft:0;
            if(aero && aero.Leader && draft>.75f){charge+=Time.fixedDeltaTime;lastLeader=aero.Leader;}
            else if(SlingReady && (!aero || !aero.Leader) && car.DetachedWheelCount==0 && grounded>=2 && car.GetThrottle()>.5f && car.GetBrakePressure()<.01f && !car.IsHandbrakeActive())
            {
                Vector3 local=lastLeader.transform.InverseTransformPoint(transform.position);
                if(local.z<-2 && local.z>-55 && Mathf.Abs(local.x)>lastLeader.Settings.halfWidth*.8f && Vector3.Dot(transform.forward,lastLeader.transform.forward)>.94f)
                {
                    slingUntil = Time.time + s.slingDuration;
                    nextSling = Time.time + s.slingCooldown;
                    charge = 0;
                    Initiated?.Invoke(ManeuverBonus.Kind.Slingshot);
                    Feedback?.Invoke("СЛИНГШОТ!");
                }
            }
            if(draft<.05f && lastDraft<.05f)charge=0;lastDraft=draft;
        }
        previousVelocity=body.linearVelocity;
    }
    public static bool ValidBump(Vector3 followerForward,Vector3 leaderForward,Vector3 delta,float speed,float closing,float relativeSpeed,bool braking)
    {return !braking && speed>18 && closing>=-.2f && closing<=PackRacingConfig.Shared.bumpClosingSpeed && relativeSpeed<=7.5f && Vector3.Dot(followerForward,leaderForward)>.97f && Vector3.Dot(delta,leaderForward)>2 && Mathf.Abs(Vector3.Dot(delta,Vector3.Cross(Vector3.up,leaderForward)))<.7f;}
    public static bool IsControlledBump(CarController own,Collision hit)
    {
        if(!own || !hit.rigidbody)return false;var other=hit.rigidbody.GetComponent<CarController>();if(!other)return false;
        bool behind = Vector3.Dot(other.transform.position - own.transform.position, own.transform.forward) > 0;
        var follower = behind ? own : other;
        var leader = behind ? other : own;
        int ga=0,gb=0;foreach(var wheel in follower.wheelColliders)if(wheel && wheel.isGrounded)ga++;foreach(var wheel in leader.wheelColliders)if(wheel && wheel.isGrounded)gb++;if(ga<2 || gb<2)return false;
        var a=follower.GetComponent<Rigidbody>();var b=leader.GetComponent<Rigidbody>();
        bool braking=follower.DetachedWheelCount>0 || leader.DetachedWheelCount>0 || follower.GetThrottle()<.5f || follower.GetBrakePressure()>.01f || leader.GetBrakePressure()>.01f || follower.IsHandbrakeActive() || leader.IsHandbrakeActive();
        if(!ValidBump(follower.transform.forward,leader.transform.forward,b.worldCenterOfMass-a.worldCenterOfMass,Vector3.Dot(a.linearVelocity,leader.transform.forward),Vector3.Dot(a.linearVelocity-b.linearVelocity,leader.transform.forward),hit.relativeVelocity.magnitude,braking))return false;
        // CCD contact points may belong to an earlier substep at 300+ km/h; use pair geometry plus the contact normal, not current COM-to-point distances.
        for(int i=0;i<hit.contactCount;i++){var contact=hit.GetContact(i);if(Mathf.Abs(Vector3.Dot(contact.normal,leader.transform.forward))>.9f)return true;}
        return false;
    }
    void OnCollisionEnter(Collision hit)
    {
        if (hit.rigidbody && hit.relativeVelocity.magnitude > PackRacingConfig.Shared.bumpClosingSpeed)
            nextBump = Time.time + PackRacingConfig.Shared.bumpCooldown;
        Contact(hit, true);
    }
    void OnCollisionStay(Collision hit) => Contact(hit, false);
    void Contact(Collision hit, bool entering)
    {
        var s=PackRacingConfig.Shared;
        if(hit.rigidbody)
        {
            if (!car.IsExternallyDriven && hit.rigidbody.GetComponent<CarController>())
                LastVehicleContact = Time.fixedTime;
            // Only the trailing car resolves the pair, whichever driver controls it.
            if (!CanBump || Vector3.Dot(hit.rigidbody.position-body.position,transform.forward)<=0 || !IsControlledBump(car,hit)) return;
            var lead=hit.rigidbody.GetComponent<PackRaceContact>();if(!lead || Time.time<lead.nextBump)return;
            int grounded=0;foreach(var wheel in car.wheelColliders)if(wheel && wheel.isGrounded)grounded++;if(grounded<2)return;
            Vector3 side=Vector3.Cross(Vector3.up,lead.transform.forward).normalized;
            pendingRelief=Vector3.ClampMagnitude(-side*Vector3.Dot(body.linearVelocity-previousVelocity,side)*s.lateralImpulseRelief,2);
            lead.pendingRelief=Vector3.ClampMagnitude(-side*Vector3.Dot(lead.body.linearVelocity-lead.previousVelocity,side)*s.lateralImpulseRelief,2);
            stableUntil=lead.stableUntil=bumpUntil=lead.bumpUntil=Time.time+s.bumpDuration;nextBump=lead.nextBump=Time.time+s.bumpCooldown;
            shakeUntil=Time.time+.22f;car.Aerodynamics?.NotifyBump(s.bumpPower);lead.car.Aerodynamics?.NotifyBump(s.bumpPower);
            // Sustained contact may refresh the physical benefit, but earns no additional points.
            if (entering) Initiated?.Invoke(ManeuverBonus.Kind.Bump);
            Feedback?.Invoke("ТОЛЧОК В БАМПЕР!");
            if (!lead.car.IsExternallyDriven)
            {
                lead.shakeUntil = shakeUntil;
                lead.Feedback?.Invoke("ТОЛЧОК В БАМПЕР!");
            }
            if (!car.IsExternallyDriven || !lead.car.IsExternallyDriven) Thump();
            return;
        }
        bool barrier=PackTrackSurface.IsBarrier(hit.collider);
        for(int i=0;!barrier && i<hit.contactCount;i++)
            barrier=Mathf.Abs(hit.GetContact(i).normal.y)<.35f;
        if(barrier && (Time.fixedTime<=guardUntil || transform.up.y>.5f))
        {
            if(Time.fixedTime>guardUntil) entryRise=Mathf.Max(1.65f,previousVelocity.y+.25f);
            guardUntil=Time.fixedTime+.22f;
        }
        if(!TryWallNormal(hit,out var normal))return;
        wallNormal=normal;wallUntil=Time.time+.12f;wallPending=true;scrapeLevel=Mathf.Clamp01(previousVelocity.magnitude/80f);
    }
    public bool IsWallRub(Collision hit)=>!hit.rigidbody && TryWallNormal(hit,out _);
    bool TryWallNormal(Collision hit,out Vector3 normal)
    {
        var s=PackRacingConfig.Shared;normal=Vector3.zero;
        if(transform.up.y<.55f || car.DetachedWheelCount>0 || previousVelocity.magnitude<s.minimumWallSpeed || hit.collider.isTrigger)return false;
        normal=Vector3.zero;bool horizontal=false;
        for(int i=0;i<hit.contactCount;i++){var n=hit.GetContact(i).normal;if(Mathf.Abs(n.y)<.35f)horizontal=true;if(Mathf.Abs(Vector3.Dot(n,Vector3.up))<.35f && Mathf.Abs(Vector3.Dot(n,transform.right))>.5f){normal=n;break;}}
        if(!horizontal)return false;
        if(normal!=Vector3.zero && !IsGrazing(previousVelocity,normal))normal=Vector3.zero;
        if(normal==Vector3.zero && Time.time<wallUntil)normal=wallNormal;
        Vector3 sampledNormal=Vector3.zero;
        {
            // End-cap seams need a lateral wall sample; a centre-lane head-on ray below still vetoes real obstacles.
            for(int side=-1;side<=1;side+=2)
            {
                int count=Physics.RaycastNonAlloc(body.worldCenterOfMass+Vector3.up*.25f,transform.right*side,wallHits,1.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++)if(!wallHits[i].rigidbody && Mathf.Abs(wallHits[i].normal.y)<.35f && IsGrazing(previousVelocity,wallHits[i].normal)){sampledNormal=wallHits[i].normal;break;}
                if(sampledNormal!=Vector3.zero)break;
            }
        }
            if(sampledNormal!=Vector3.zero)normal=sampledNormal;
        if(normal==Vector3.zero || !IsGrazing(previousVelocity,normal))return false;
        // A genuine obstacle across the lane must still produce a crash, rather than a speed restoration.
        if(Physics.Raycast(body.worldCenterOfMass,previousVelocity.normalized,out var front,2.4f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) && !front.rigidbody && !IsGrazing(previousVelocity,front.normal))return false;
        return true;
    }
    public static bool IsGrazing(Vector3 velocity,Vector3 normal)=>Mathf.Abs(Vector3.Dot(velocity.normalized,normal.normalized))<Mathf.Sin(PackRacingConfig.Shared.grazingAngle*Mathf.Deg2Rad);
    void Thump()
    {
        if(!sound){var cue=new GameObject("Bump thump");cue.transform.SetParent(transform,false);sound=cue.AddComponent<AudioSource>();sound.playOnAwake=false;sound.volume=PackRacingConfig.Shared.thumpVolume;sound.priority=75;cue.AddComponent<AudioLowPassFilter>().cutoffFrequency=1700;
            const int rate=24000;var data=new float[3600];for(int i=0;i<data.Length;i++){float t=i/(float)rate;data[i]=(Mathf.Sin(t*144*Mathf.PI*2)+Mathf.Sin(t*237*Mathf.PI*2)*.35f)*Mathf.Exp(-t*45)*.5f;}thump=AudioClip.Create("Muffled bump draft",data.Length,1,rate,false);thump.SetData(data,0);}
        sound.PlayOneShot(thump);
    }
    void Update()
    {
        if(scrapeLevel>0 && !scrape)
        {
            var go=new GameObject("Wall scrape sound");go.transform.SetParent(transform,false);scrape=go.AddComponent<AudioSource>();scrape.playOnAwake=false;scrape.loop=true;scrape.priority=190;
            var data=new float[12000];uint seed=12345;for(int i=0;i<data.Length;i++){seed=seed*1664525+1013904223;data[i]=((seed&65535)/32768f-1)*.15f;}
            scrapeClip=AudioClip.Create("Guardrail scrape",data.Length,1,24000,false);scrapeClip.SetData(data,0);scrape.clip=scrapeClip;go.AddComponent<AudioLowPassFilter>().cutoffFrequency=2400;
        }
        if(scrape){scrape.volume=Mathf.MoveTowards(scrape.volume,scrapeLevel*.22f,Time.deltaTime);if(scrape.volume>.002f && !scrape.isPlaying)scrape.Play();if(scrape.volume<=.002f && scrape.isPlaying)scrape.Stop();}scrapeLevel=0;
    }
    void OnDestroy(){if(hull)Destroy(hull);if(thump)Destroy(thump);if(scrapeClip)Destroy(scrapeClip);}
}




