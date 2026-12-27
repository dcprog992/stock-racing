using UnityEngine;
[CreateAssetMenu(menuName="Stock Racing/Mobile Features")]
public sealed class FeatureConfig:ScriptableObject
{
    static FeatureConfig shared;
    public static FeatureConfig Shared {get{if(!shared)shared=Resources.Load<FeatureConfig>("FeatureConfig");if(!shared){shared=CreateInstance<FeatureConfig>();shared.hideFlags=HideFlags.HideAndDontSave;}return shared;}}
    [Header("Braking")]
    [Min(1)] public float brakeMultiplier=2.2f;
    [Range(.2f,1)] public float rearBrakeBias=.7f;
    [Range(.1f,1)] public float absMinimumPressure=.18f;
    [Range(0,1)] public float longitudinalGripBoost=.18f;
    [Header("Tilt")]
    [Range(0,.3f)] public float tiltDeadzone=.045f;
    [Range(.1f,1)] public float fullTilt=.45f;
    [Min(.01f)] public float tiltFilter=.14f;
    [Header("Camera")]
    public Rect orbitZone=new Rect(.30f,.27f,.40f,.48f);
    [Range(30,360)] public float touchYaw=180;
    [Range(5,90)] public float touchPitch=45;
    [Min(.02f)] public float cameraSpring=.28f;
    [Range(0,1)] public float accelerationDistance=.35f;
    [Range(0,1)] public float brakingDistance=.30f;
    [Range(0,4)] public float accelerationFov=1.5f;
    [Range(0,5)] public float brakingPitch=2f;
    [Header("Haptics")]
    [Range(5,60)] public int hapticMinimumMs=8;
    [Range(10,100)] public int hapticMaximumMs=35;
    [Min(.05f)] public float hapticCooldown=.25f;
    [Header("Radar and rewards")]
    [Min(5)] public float radarRange=20f;
    [Min(20)] public float nearMissSpeed=100f;
    [Range(1,5)] public float nearMissLateral=3.1f;
    [Min(.5f)] public float popupCooldown=5f;
}

