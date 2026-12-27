using UnityEngine;

[CreateAssetMenu(menuName="Stock Racing/Arcade Config")]
public sealed class ArcadeConfig : ScriptableObject
{
    static ArcadeConfig shared;
    public static ArcadeConfig Shared
    {
        get { if(!shared)shared=Resources.Load<ArcadeConfig>("ArcadeConfig");if(!shared){shared=CreateInstance<ArcadeConfig>();shared.hideFlags=HideFlags.HideAndDontSave;}return shared; }
    }
    [Header("Player steering — speed in km/h")]
    public AnimationCurve steeringBySpeed=new(new Keyframe(0,1),new Keyframe(100,.65f),new Keyframe(250,.35f),new Keyframe(320,.28f));
    [Range(1,3)] public float inputExponent=1.35f;
    [Min(.1f)] public float steeringRise=3.8f;
    [Min(.1f)] public float steeringRelease=6f;
    [Min(1)] public float cornerAcceleration=22f;
    [Tooltip("Front tyre slip angle available at racing speed, in degrees.")]
    [Range(0,6)] public float tyreSlipAllowance = 3.2f;
    public float PlayerAngleLimit(float metresPerSecond, float wheelbase)
    {
        float speed = Mathf.Abs(metresPerSecond);
        float geometricAngle = Mathf.Atan2(cornerAcceleration * wheelbase, speed * speed) * Mathf.Rad2Deg;
        // WheelColliders need a slip angle to develop lateral force at speed.
        return geometricAngle + tyreSlipAllowance * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6, 25, speed));
    }
    [Range(1,1.8f)] public float rearGrip=1.2f;
    [Range(0,1)] public float damagePullScale=.04f;
    [Range(0,1)] public float damageGripScale=.4f;
    [Header("Grounded stability (disabled with handbrake)")]
    [Min(0)] public float yawDamping=7f;
    [Min(0)] public float lateralDamping=3f;
    [Min(0)] public float maximumSideAcceleration=9f;
    [Min(0)] public float maximumYawAcceleration=4f;
    [Range(0,.5f)] public float counterSteer=.15f;
    [Header("Rubberband — distances along track, metres")]
    [Min(25)] public float playerBehindStart=50f;
    [Min(60)] public float playerBehindFull=150f;
    [Min(30)] public float aiBehindStart=65f;
    [Min(60)] public float aiBehindFull=160f;
    [Min(10)] public float battleDistance=23f;
    [Min(.2f)] public float paceBlendSeconds=3f;
    // x=Easy, y=Medium, z=Hard, w=Hardcore.
    public Vector4 aiSlowdown=new(.12f,.10f,.07f,.05f);
    public Vector4 aiCatchup=new(.05f,.06f,.07f,.08f);
    [Range(0,.7f)] public float catchupDraftLength=.35f;
    [Range(0,.7f)] public float catchupDraftWidth=.4f;
    [Range(0,15)] public float catchupDraftAngle=7f;
    [Header("Soft side contact; strong crashes remain physical")]
    [Min(0)] public float softClosingSpeed=3f;
    [Range(0,.4f)] public float sideImpulseRelief=.2f;
    [Range(0,.5f)] public float maximumReliefVelocity=.2f;
    [Min(.1f)] public float sideContactYawLimit=.45f;
    [Min(.1f)] public float maxDepenetrationSpeed=3f;
    public float Slowdown(RaceDifficulty.Level level)=>Mathf.Clamp(aiSlowdown[(int)level],0,.12f);
    public float Catchup(RaceDifficulty.Level level)=>Mathf.Clamp(aiCatchup[(int)level],0,.08f);
    public float CatchupStrength(float gap)=>Mathf.InverseLerp(playerBehindStart,Mathf.Max(playerBehindStart+1,playerBehindFull),gap);
    public float ChaserStrength(float gap,bool engaged)=>engaged?Mathf.SmoothStep(0,1,Mathf.InverseLerp(battleDistance,Mathf.Max(battleDistance+1,aiBehindFull),gap)):0;
}


