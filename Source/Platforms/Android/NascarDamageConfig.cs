using UnityEngine;

[CreateAssetMenu(menuName="Stock Racing/NASCAR Damage Config")]
public sealed class NascarDamageConfig : ScriptableObject
{
    [Header("Collision impulse / car mass (m/s)")]
    [Min(0)] public float minimumImpactSpeed = 3.5f;
    [Min(0)] public float minimumImpulsePerMass = 1.5f;
    [Min(.1f)] public float fullDamageImpulsePerMass = 24f;
    [Min(.02f)] public float impactCooldown = .18f;
    [Range(0, .5f)] public float topSpeedLoss = .12f;
    [Range(0, 1)] public float frontDragIncrease = .45f;
    [Range(0, 1)] public float rearDragIncrease = .12f;
    [Range(0, 1)] public float frontEngineHealthLoss = .8f;
    [Range(0, 1)] public float minimumEngineTorque = .35f;
    [Range(0, 1)] public float hotTorqueMultiplier = .65f;
    [Range(0, 1)] public float draftLoss = .65f;
    [Range(0, 1)] public float downforceLoss = .3f;
    [Range(0, .75f)] public float sideGripLoss = .28f;
    [Range(0, 3)] public float steeringPullDegrees = 1.1f;
    [Header("Thermal model (gameplay, Celsius)")]
    public float normalTemperature = 90f;
    public float warningTemperature = 112f;
    public float criticalTemperature = 140f;
    [Min(0)] public float radiatorHeatPerSecond = 1.4f;
    [Min(0)] public float coolingPerSecond = .25f;
    [Range(.2f, 1)] public float hotRpmMultiplier = .68f;
    [Min(0)] public float hotEngineWearPerSecond = .002f;
    [Range(0, 1)] public float smokeHealthThreshold = .4f;
    [Header("Scrapes")]
    [Min(0)] public float scrapeMinimumSpeed = 8f;
    [Min(.02f)] public float scrapeInterval = .12f;
    [Range(0, .02f)] public float scrapeWearPerSecond = .002f;
    [Header("Visual budget")]
    [Min(1000)] public int deformationVertexBudget = 100000;
    [Min(0)] public float deformationDepthPerSpeed = .009f;
}
