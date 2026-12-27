using UnityEngine;

[CreateAssetMenu(menuName = "Stock Racing/NASCAR Physics Config")]
public sealed class NascarPhysicsConfig : ScriptableObject
{
    [Header("Draft zone (metres, seconds, m/s)")]
    [Min(1)] public float minimumSpeed = 18f;
    [Min(1)] public float minimumLength = 8f;
    [Min(1)] public float maximumLength = 42f;
    [Min(0)] public float wakeSeconds = .48f;
    [Min(.1f)] public float halfWidth = 1.8f;
    [Min(.1f)] public float halfHeight = 1.6f;
    [Range(0, 45)] public float alignmentDegrees = 12f;
    public LayerMask vehicleLayers = ~0;
    [Header("Assists (bounded, no boost under braking)")]
    [Range(0, .6f)] public float dragReduction = .28f;
    [Range(0, .15f)] public float maximumSpeedGain = .12f;
    [Min(0)] public float acceleration = .45f;
    [Min(.01f)] public float smoothingSeconds = .4f;
    [Header("Bump draft")]
    [Min(0)] public float maximumClosingSpeed = 3f;
    [Min(0)] public float bumpVelocityGain = .25f;
    [Min(.1f)] public float bumpCooldown = 1.2f;
    [Header("Camera feedback")]
    [Range(0, 5)] public float fovKick = 1.5f;
    [Range(0, .02f)] public float shakeMetres = .002f;
}
