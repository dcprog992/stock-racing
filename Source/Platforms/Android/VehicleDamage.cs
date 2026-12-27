using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-20)]
public sealed class VehicleDamage : MonoBehaviour
{
    public enum Zone { Front, Rear, Left, Right }
    [SerializeField] NascarDamageConfig config;
    [SerializeField, Range(0,1)] float front, rear, left, right;
    [SerializeField] float temperature = 90f;
    float engineWear, nextImpact, nextScrape;
    readonly float[] wheelWear = new float[4];
    internal float WheelWear(int index) => wheelWear[index];
    internal float MotorWear => engineWear;
    internal float GearboxWear { get; private set; }

    internal void LoadCondition(GarageRepairs state)
    {
        EnsureComponents();
        engineWear=state[GarageRepairs.Part.Engine];
        GearboxWear=state[GarageRepairs.Part.Gearbox];
        front=state[GarageRepairs.Part.Nose];
        rear=state[GarageRepairs.Part.Tail];
        left=state[GarageRepairs.Part.Left];
        right=state[GarageRepairs.Part.Right];
        for(int i=0;i<4;i++)wheelWear[i]=state[(GarageRepairs.Part)((int)GarageRepairs.Part.FrontLeft+i)];
        LoadPanels(state.Missing);
    }

    // The training car shows the saved shell without inheriting wear or an aero penalty.
    CrashPanels.Part cosmeticOnly;
    internal void LoadPanels(CrashPanels.Part missing,bool training=false)
    {
        if(missing==CrashPanels.Part.None)return;
        EnsureComponents();
        // CarController can add the finish component after the race has started.
        // Fit the chosen bumper and spoiler before removing any missing geometry.
        var finish=GetComponent<VehicleSurfaceFinish>();
        if(!finish)finish=gameObject.AddComponent<VehicleSurfaceFinish>();
        finish.FitOnce();
        cosmeticOnly=training?missing:CrashPanels.Part.None;
        panels??=new CrashPanels(body,false);
        panels.LoadMissing(missing);
    }
    CarController car;
    Rigidbody body;
    ParticleSystem smoke, sparks, embers;
    int sparkBurst;
    int quality = -1;
    static NascarDamageConfig defaults;
    readonly Dictionary<MeshFilter, Mesh> meshes = new();
    readonly Dictionary<MeshFilter, Mesh> originals = new();
    readonly List<Mesh> owned = new();
    public NascarDamageConfig Settings
    {
        get
        {
            if(config)return config;
            if(!defaults)defaults=Resources.Load<NascarDamageConfig>("NascarDamageConfig");
            if(!defaults){defaults=ScriptableObject.CreateInstance<NascarDamageConfig>();defaults.hideFlags=HideFlags.HideAndDontSave;}
            return defaults;
        }
    }
    public float Front => front;
    public float Rear => rear;
    public float Left => left;
    public float Right => right;
    public float EngineTemperature => temperature;
    public float EngineHealth => 1f-Mathf.Clamp01(engineWear);
    public float Severity => Mathf.Clamp01(Mathf.Max(Mathf.Max(front,rear),Mathf.Max(left,right))*.6f+(front+rear+left+right)*.1f);
    public int DeformedMeshCount => meshes.Count;
    public float HeatSeverity => Mathf.InverseLerp(Settings.warningTemperature,Settings.criticalTemperature,temperature);
    public float TorqueFactor => (Burning?.22f:1f)*Mathf.Lerp(Settings.minimumEngineTorque,1f,EngineHealth)*Mathf.Lerp(1f,Settings.hotTorqueMultiplier,HeatSeverity)*(1-.18f*GearboxWear);
    public float RpmMultiplier => Mathf.Lerp(1f,Settings.hotRpmMultiplier,HeatSeverity);
    public float TopSpeedMultiplier => 1f-front*Settings.topSpeedLoss;
    public float DragMultiplier => 1f+front*Settings.frontDragIncrease+rear*Settings.rearDragIncrease;
    public float DownforceMultiplier => ((DetachedParts&~cosmeticOnly&CrashPanels.Part.Wing)!=0?.78f:1f)*(1f-(front*.75f+rear*.25f)*Settings.downforceLoss);
    public float DraftMultiplier => 1f-front*Settings.draftLoss;
    public float SteeringPull => (right-left)*Settings.steeringPullDegrees;
    public event Action<Zone,float> DamageChanged;
    public event Action<Vector3,Vector3,float> Scraped;
    public event Action<float> Repaired;
    void Awake(){EnsureComponents();temperature=Settings.normalTemperature;}
    void EnsureComponents(){if(!car)car=GetComponent<CarController>();if(!body)body=GetComponent<Rigidbody>();}
    public float GripMultiplier(int wheelIndex)
    {
        float side=wheelIndex%2==0?left:right;
        return Mathf.Clamp(1f-side*Settings.sideGripLoss-.36f*wheelWear[wheelIndex],.2f,1f);
    }
    public Zone ClassifyZone(Vector3 worldPoint, Vector3 worldNormal)
    {
        Vector3 n=transform.InverseTransformDirection(worldNormal);
        // Surface normal avoids misclassifying the front corners of a long car as frontal hits.
        Vector3 p=transform.InverseTransformPoint(worldPoint);
        if(Mathf.Abs(n.x)>Mathf.Abs(n.z)*1.1f)return p.x<0?Zone.Left:Zone.Right;
        return p.z>=0?Zone.Front:Zone.Rear;
    }
    public void ApplyImpact(Zone zone,float impulsePerMass,float normalSpeed)
    {
        var s=Settings;
        if(normalSpeed<s.minimumImpactSpeed || impulsePerMass<s.minimumImpulsePerMass)return;
        float amount=Mathf.Clamp01((impulsePerMass-s.minimumImpulsePerMass)/Mathf.Max(.1f,s.fullDamageImpulsePerMass-s.minimumImpulsePerMass));
        AddDamage(zone,amount);
    }
    void AddDamage(Zone zone,float amount)
    {
        switch(zone)
        {
            case Zone.Front:
                engineWear=Mathf.Clamp01(engineWear+amount*Settings.frontEngineHealthLoss);
                front=Mathf.Clamp01(front+amount);break;
            case Zone.Rear:rear=Mathf.Clamp01(rear+amount);break;
            case Zone.Left:left=Mathf.Clamp01(left+amount);break;
            case Zone.Right:right=Mathf.Clamp01(right+amount);break;
        }
        if(amount>.04f)
            GearboxWear=Mathf.Clamp01(GearboxWear+(amount-.04f)*(zone==Zone.Rear?.43f:zone==Zone.Front?.28f:.11f));
        DamageChanged?.Invoke(zone,amount);
    }
    public void Impact(Collision collision)
    {
        EnsureComponents();
        if(PackRaceContact.IsControlledBump(car,collision))return;
        if(car && car.PackEffects && car.PackEffects.IsWallRub(collision))return;
        if(!body || !car || Time.fixedTime<nextImpact || collision.contactCount==0)return;
        float strongest=0;ContactPoint hit=default;int eligible=0;
        for(int i=0;i<collision.contactCount;i++)
        {
            var c=collision.GetContact(i);
            if(Mathf.Abs(Vector3.Dot(c.normal,transform.up))>.7f)continue;
            eligible++;
            float speed=Mathf.Abs(Vector3.Dot(collision.relativeVelocity,c.normal));
            if(speed>strongest){strongest=speed;hit=c;}
        }
        if(eligible==0 || strongest<Settings.minimumImpactSpeed)return;
        float impulse=collision.impulse.magnitude/Mathf.Max(1f,body.mass);
        if(impulse<Settings.minimumImpulsePerMass)return;
        nextImpact=Time.fixedTime+Settings.impactCooldown;
        // Split the solver's total impulse across eligible contact zones, rather than charging it per contact.
        for(int i=0;i<collision.contactCount;i++)
        {
            var c=collision.GetContact(i);
            if(Mathf.Abs(Vector3.Dot(c.normal,transform.up))>.7f)continue;
            float amount=Mathf.Clamp01((impulse-Settings.minimumImpulsePerMass)/Mathf.Max(.1f,Settings.fullDamageImpulsePerMass-Settings.minimumImpulsePerMass))/eligible;
            AddDamage(ClassifyZone(c.point,c.normal),amount);
        }
        Deform(hit.point,hit.normal,Mathf.Clamp(strongest*Settings.deformationDepthPerSpeed,.02f,.42f));
        if(strongest>7f && impulse>4)
        {
            int index=car.ClosestImpactWheel(hit.point);
            if(index>=0)wheelWear[index]=Mathf.Min(.95f,wheelWear[index]+Mathf.Min(impulse,strongest)*.019f);
        }
        if(strongest>20f)car.BreakImpactWheel(hit.point,hit.normal,strongest);
        Crash(ClassifyZone(hit.point,hit.normal),hit.point,hit.normal,strongest,impulse);
    }
    void OnCollisionStay(Collision collision)
    {
        EnsureComponents();
        bool vehicle=collision.collider.GetComponentInParent<CarController>();
        if(!body || Time.fixedTime<nextScrape
            || body.linearVelocity.magnitude<Settings.scrapeMinimumSpeed)return;
        for(int i=0;i<collision.contactCount;i++)
        {
            var hit=collision.GetContact(i);
            var zone=ClassifyZone(hit.point,hit.normal);
            bool slidingRoof=transform.up.y<.3f && hit.normal.y>.6f;
            if(!slidingRoof && ((zone!=Zone.Left && zone!=Zone.Right) || Mathf.Abs(Vector3.Dot(hit.normal,transform.up))>.5f))continue;
            if(slidingRoof)
            {
                var tangent=Vector3.ProjectOnPlane(body.linearVelocity,hit.normal);
                body.AddForce(-tangent.normalized*Mathf.Min(tangent.magnitude,Settings.scrapeInterval*6f),ForceMode.VelocityChange);
            }
            nextScrape=Time.fixedTime+Settings.scrapeInterval;
            if(!vehicle && !slidingRoof)AddDamage(zone,Settings.scrapeWearPerSecond*Settings.scrapeInterval);
            Scraped?.Invoke(hit.point,hit.normal,body.linearVelocity.magnitude);
            EmitSparks(hit.point,hit.normal);
            break;
        }
    }
    void FixedUpdate()
    {
        EnsureComponents();
        if(car && body)UpdateFire(Time.fixedDeltaTime);
        if(car && body)StepThermal(Time.fixedDeltaTime,car.GetThrottle(),body.linearVelocity.magnitude);
    }
    public void StepThermal(float dt,float throttle,float speed)
    {
        if(dt<=0)return;
        var s=Settings;
        float radiator=Mathf.InverseLerp(.3f,1f,front);
        float heat=radiator*s.radiatorHeatPerSecond*(.15f+.85f*Mathf.Clamp01(throttle));
        float cooling=s.coolingPerSecond*(.4f+Mathf.Clamp01(speed/60f))*(1f-.8f*radiator);
        float above=Mathf.Max(0,temperature-s.normalTemperature);
        temperature=Mathf.Clamp(temperature+(heat-cooling*Mathf.Clamp01(above/8f))*dt,s.normalTemperature,s.criticalTemperature+15f);
        engineWear=Mathf.Clamp01(engineWear+HeatSeverity*s.hotEngineWearPerSecond*dt);
    }
    public void Repair(float fraction,bool repairVisuals=true)
    {
        EnsureComponents();fraction=Mathf.Clamp01(fraction);
        if(fraction<=0)return;
        front*=1-fraction;rear*=1-fraction;left*=1-fraction;right*=1-fraction;engineWear*=1-fraction;
        GearboxWear*=1-fraction;
        for(int i=0;i<4;i++)wheelWear[i]*=1-fraction;
        temperature=Mathf.Lerp(temperature,Settings.normalTemperature,fraction);
        if(repairVisuals)
        {
            foreach(var item in meshes)
            {
                if(!item.Key || !originals.TryGetValue(item.Key,out var original) || !original)continue;
                var v=item.Value.vertices;var rest=original.vertices;
                for(int i=0;i<v.Length;i++)v[i]=Vector3.Lerp(v[i],rest[i],fraction);
                item.Value.vertices=v;item.Value.RecalculateBounds();item.Value.RecalculateNormals();
            }
        }
        if(fraction>=.999f)
        {
            if(car)car.RestoreDetachedWheels();
            panels?.Restore();
            cosmeticOnly=CrashPanels.Part.None;
            fireTime=0;ignited=false;
            if(flame)flame.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            if(smoke)smoke.Clear();
        }
        Repaired?.Invoke(fraction);
    }
    void Deform(Vector3 point,Vector3 normal,float depth)
    {
        int budget=Settings.deformationVertexBudget;
        var rig=car.GetComponentInChildren<SR01Rig>();
        foreach(var filter in GetComponentsInChildren<MeshFilter>())
        {
            if(rig && !filter.transform.IsChildOf(rig.Body))continue;
            if(panels!=null && panels.IsCut(filter))continue;
            var source=filter.sharedMesh;if(!source || !source.isReadable || source.vertexCount>budget)continue;
            bool wheel=false;foreach(var mesh in car.wheelMeshes)if(mesh && filter.transform.IsChildOf(mesh)){wheel=true;break;}if(wheel)continue;
            var renderer=filter.GetComponent<Renderer>();if(!renderer || renderer.bounds.SqrDistance(point)>1.6f)continue;
            string name=filter.name.ToLowerInvariant();if(name.Contains("glass") || name.Contains("steer") || name.Contains("wheel"))continue;
            if(!meshes.TryGetValue(filter,out var meshCopy)){originals[filter]=source;meshCopy=Instantiate(source);meshCopy.MarkDynamic();filter.sharedMesh=meshCopy;meshes[filter]=meshCopy;owned.Add(meshCopy);}
            budget-=source.vertexCount;var vertices=meshCopy.vertices;
            for(int i=0;i<vertices.Length;i++)
            {
                Vector3 world=filter.transform.TransformPoint(vertices[i]);float weight=Mathf.Clamp01(1-Vector3.Distance(world,point)/1.25f);
                if(weight>0)vertices[i]=filter.transform.InverseTransformPoint(world+normal*(depth*weight*weight));
            }
            meshCopy.vertices=vertices;meshCopy.RecalculateBounds();meshCopy.RecalculateNormals();
        }
    }
    CrashPanels panels;
    public CrashPanels.Part DetachedParts=>panels?.Missing??CrashPanels.Part.None;
    public bool Burning=>fireTime>0;
    float fireTime;
    bool ignited;
    ParticleSystem flame;

    void Crash(Zone zone,Vector3 point,Vector3 normal,float speed,float impulse)
    {
        EmitSparks(point,normal,Mathf.Clamp01(speed/32f));
        if(speed<10 || impulse<4)return;
        panels??=new CrashPanels(body,car.IsExternallyDriven);
        panels.Hit(zone,point,normal,speed,impulse);
        if(zone==Zone.Front && speed>=30 && impulse>=15 && front>=.58f)Ignite();
    }
    void Ignite()
    {
        if(ignited)return;
        ignited=true;
        fireTime=9f;
        temperature=Mathf.Max(temperature,Settings.criticalTemperature);
        if(!flame)
        {
            var go=new GameObject("Engine bay fire");
            go.transform.SetParent(transform,false);
            go.transform.localPosition=new Vector3(0,.71f,1.53f);
            flame=go.AddComponent<ParticleSystem>();
            flame.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=flame.main;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=GameGraphics.Level==0?44:90;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.19f,.44f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.4f,1.8f);
            main.gravityModifier=-.66f;
            main.startSize=new ParticleSystem.MinMaxCurve(.25f,.53f);
            main.startRotation=new ParticleSystem.MinMaxCurve(0,6.28f);
            var shape=flame.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.29f;
            SmokeVisuals.Bind(flame,true);
            var palette=new Gradient();
            palette.SetKeys(new[]{new GradientColorKey(new Color(1,.95f,.48f),0),
                new GradientColorKey(new Color(1,.31f,.018f),.41f),
                new GradientColorKey(new Color(.82f,.047f,.004f),.82f)},
                new[]{new GradientAlphaKey(.85f,0),new GradientAlphaKey(1,.26f),new GradientAlphaKey(0,1)});
            var color=flame.colorOverLifetime;color.color=palette;
            var size=flame.sizeOverLifetime;size.enabled=true;
            size.size=new ParticleSystem.MinMaxCurve(1f,AnimationCurve.EaseInOut(0,1.12f,1,.04f));
        }
        flame.Play();
    }
    void UpdateFire(float dt)
    {
        if(!ignited && front>.75f && temperature>=Settings.criticalTemperature && EngineHealth<.28f)Ignite();
        if(!Burning)return;
        fireTime=Mathf.Max(0,fireTime-dt);
        engineWear=Mathf.Min(1,engineWear+.026f*dt);
        if(!Burning){flame.Stop();return;}
        var emission=flame.emission;
        emission.rateOverTime=(GameGraphics.Level==0?85:180)*Mathf.Clamp01(fireTime*.5f);
        flame.transform.rotation=Quaternion.identity;
    }

    ParticleSystem SparkLayer(bool streak)
    {
        var go = new GameObject(streak ? "Hot fragments" : "Spark glow");
        go.transform.SetParent(transform,false);
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.maxParticles = streak ? 140 : 56;
        main.gravityModifier = streak ? 1.65f : 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var shape = particles.shape;
        shape.enabled = false;
        var emission = particles.emission;
        emission.enabled = false;
        SmokeVisuals.Bind(particles,true);
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        if (streak)
        {
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = .026f;
            renderer.lengthScale = 1.6f;
        }
        var fade = new Gradient();
        fade.SetKeys(new[] {
            new GradientColorKey(Color.white,0),
            new GradientColorKey(new Color(1,.75f,.36f),.36f),
            new GradientColorKey(new Color(1,.25f,.035f),1)
        }, new[]{new GradientAlphaKey(1,0), new GradientAlphaKey(.9f,.42f), new GradientAlphaKey(0,1)});
        var colors = particles.colorOverLifetime;
        colors.color = fade;
        return particles;
    }

    void EmitSparks(Vector3 point, Vector3 normal, float burst=0)
    {
        if (!PresentationSettings.Particles) return;
        if (!sparks) sparks = SparkLayer(true);
        if (!embers) embers = SparkLayer(false);
        var tangent = Vector3.ProjectOnPlane(body.linearVelocity, normal);
        float speed = Mathf.Clamp01(tangent.magnitude / 68f);
        Vector3 back = tangent.sqrMagnitude > .01f ? -tangent.normalized : -transform.forward;
        Vector3 fan = Vector3.Cross(normal,back).normalized;
        var randomState = UnityEngine.Random.state;
        UnityEngine.Random.InitState(unchecked(++sparkBurst * 73856093 ^ point.GetHashCode()));
        int count = Mathf.RoundToInt((GameGraphics.Level == 0 ? 8 : 18) * (1 + 1.9f*burst + .42f*speed));
        for (int i=0; i<count; i++)
        {
            float heat = UnityEngine.Random.value;
            Vector3 direction = normal * UnityEngine.Random.Range(.12f,1f)
                + back * UnityEngine.Random.Range(-.45f,1.8f+speed)
                + fan * UnityEngine.Random.Range(-1.25f,1.25f)
                + Vector3.up * UnityEngine.Random.Range(.1f,1.1f);
            var spark = new ParticleSystem.EmitParams {
                position = point + normal*.07f + UnityEngine.Random.insideUnitSphere*.045f,
                velocity = direction.normalized * (4 + 8*heat + 10*burst + 6*speed),
                startSize = Mathf.Lerp(.026f,.069f,heat),
                startLifetime = UnityEngine.Random.Range(.12f,.4f) + burst*.12f,
                startColor = Color.Lerp(new Color(1,.5f,.14f),new Color(1,1,.85f),heat)
            };
            sparks.Emit(spark,1);
            if (i%3 != 0) continue;
            spark.startLifetime *= .68f;
            spark.startSize *= 3.2f;
            spark.startColor = new Color(1,.53f,.12f,.65f);
            embers.Emit(spark,1);
        }
        var flash = new ParticleSystem.EmitParams {
            position = point + normal*.12f, velocity = normal, startLifetime = .085f,
            startSize = .43f + .7f*burst, startColor = new Color(1,.77f,.35f,.86f)
        };
        embers.Emit(flash,1);
        UnityEngine.Random.state = randomState;
    }
    void Update()
    {
        float intensity=Mathf.Max(Mathf.InverseLerp(Settings.smokeHealthThreshold,0,EngineHealth),HeatSeverity*.6f);
        if(intensity<=0){if(smoke){var off=smoke.emission;off.rateOverTime=0;}return;}
        if(!smoke)
        {
            var go=new GameObject("Damaged engine smoke");go.transform.SetParent(transform,false);go.transform.localPosition=new Vector3(0,.85f,1.35f);
            smoke=go.AddComponent<ParticleSystem>();smoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=smoke.main;main.simulationSpace=ParticleSystemSimulationSpace.World;main.startSpeed=new ParticleSystem.MinMaxCurve(.6f,1.6f);main.gravityModifier=-.06f;
            var shape=smoke.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.25f;
            var size=smoke.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(4,AnimationCurve.EaseInOut(0,.2f,1,1));
            var color=smoke.colorOverLifetime;color.enabled=true;var fade=new Gradient();fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(0,1)});color.color=fade;smoke.Play();
        }
        if(quality!=GameGraphics.Level){quality=GameGraphics.Level;SmokeVisuals.Configure(smoke,true);}
        var emission=smoke.emission;emission.rateOverTime=Mathf.Lerp(8,65,intensity)*(GameGraphics.Level==0?.5f:GameGraphics.Level==1?.75f:1);
    }
    void OnDestroy(){panels?.Restore();foreach(var mesh in owned)if(mesh)Destroy(mesh);}
}
