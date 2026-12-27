using UnityEngine;
[CreateAssetMenu(menuName="Stock Racing/Pack Racing")]
public sealed class PackRacingConfig:ScriptableObject
{
    static PackRacingConfig shared;
    public static PackRacingConfig Shared {get{if(!shared)shared=Resources.Load<PackRacingConfig>("PackRacingConfig");if(!shared){shared=CreateInstance<PackRacingConfig>();shared.hideFlags=HideFlags.HideAndDontSave;}return shared;}}
    [Header("Radial wind — reference height 900")]
    [Range(8,100)] public int streakCount=44;
    [Range(.05f,.4f)] public float safeRadius=.19f;
    [Range(10,180)] public float streakLength=95;
    [Range(100,1600)] public float streakSpeed=850;
    [Range(.01f,.3f)] public float streakAlpha=.13f;
    [Range(.5f,3)] public float streakWidth=1.2f;
    [Header("Surface indicator")]
    [Range(0,1)] public float indicatorAlpha=.2f;
    [Min(.01f)] public float groundOffset=.035f;
    [Header("Bump draft")]
    [Range(1,6.94f)] public float bumpClosingSpeed=6.9f;
    [Range(.3f,2)] public float bumpDuration=1f;
    [Min(0)] public float yawStrength=12;
    [Min(0)] public float alignmentRate=6;
    [Range(0,1)] public float lateralImpulseRelief=.95f;
    [Range(.03f,.06f)] public float bumpPower=.05f;
    [Min(.5f)] public float bumpCooldown=1.5f;
    [Range(0,.1f)] public float noseBevel=.08f;
    [Header("Wall rubbing")]
    [Range(15,40)] public float grazingAngle=37;
    [Range(.03f,.08f)] public float wallBleed=.05f;
    [Range(0,8)] public float wallAlign=2f;
    [Min(1)] public float minimumWallSpeed=12;
    [Min(1)] public float wallYawDamping=14;
    [Range(.1f,2)] public float wallOutwardSpeed=.7f;
    [Range(.1f,2)] public float wallYawLimit=.65f;
    [Header("Slingshot")]
    [Range(.5f,3)] public float chargeSeconds=1.2f;
    [Range(1.5f,2)] public float slingDuration=1.8f;
    [Range(.03f,.05f)] public float slingPower=.04f;
    [Min(2)] public float slingCooldown=7;
    [Header("Feedback")]
    [Range(0,.04f)] public float shake=.008f;
    [Range(0,3)] public float burstFov=1.2f;
    [Range(0,1)] public float thumpVolume=.24f;
    [Header("Skidmarks")]
    [Range(128,4096)] public int skidSegments=1024;
    [Range(10,120)] public float skidLifetime=45;
    [Range(.08f,.4f)] public float skidWidth=.20f;
}


