using System;
using UnityEngine;

// All cars, including opponents built at runtime, receive this through CarController.
[DefaultExecutionOrder(-30)]
[RequireComponent(typeof(CarController), typeof(Rigidbody))]
public sealed class CarAerodynamics : MonoBehaviour
{
    [SerializeField] NascarPhysicsConfig config;
    readonly Collider[] candidates = new Collider[64];
    readonly RaycastHit[] blockers = new RaycastHit[16];
    CarController car;
    Rigidbody body;
    float nextBump;
    static NascarPhysicsConfig defaults;
    public float DraftEfficiency { get; private set; }
    public CarAerodynamics Leader { get; private set; }
    public float EffectiveDraft => DraftEfficiency * (car && car.Damage ? car.Damage.DraftMultiplier : 1f);
    // The bisector approximates the tangent halfway along a curved slipstream.
    // Measuring against the leader's heading alone treats normal cornering as a lane change.
    internal static Vector3 WakeRight(Transform follower,Transform leader) =>
        Vector3.Cross((follower.up+leader.up).normalized,(follower.forward+leader.forward).normalized).normalized;
    public float DragMultiplier => 1f - Settings.dragReduction * EffectiveDraft;
    public float SpeedMultiplier => (1f + Mathf.Clamp(Settings.maximumSpeedGain, 0, .15f) * EffectiveDraft) * (car && car.PackEffects ? car.PackEffects.SpeedMultiplier : 1f);
    public NascarPhysicsConfig Settings => config ? config : DefaultSettings;
    public event Action<float> DraftChanged;
    public event Action<float> BumpDrafted;
    // Visual consumers can use DraftChanged for wind streak emission, with no physics coupling.
    static NascarPhysicsConfig DefaultSettings
    {
        get
        {
            if (!defaults) defaults = Resources.Load<NascarPhysicsConfig>("NascarPhysicsConfig");
            if (!defaults) { defaults = ScriptableObject.CreateInstance<NascarPhysicsConfig>(); defaults.hideFlags = HideFlags.HideAndDontSave; }
            return defaults;
        }
    }
    void Awake() { car = GetComponent<CarController>(); body = GetComponent<Rigidbody>(); }
    void OnDisable() { Leader = null; DraftEfficiency = 0; DraftChanged?.Invoke(0); }
    bool Grounded()
    {
        int count = 0;
        foreach (var wheel in car.wheelColliders) if (wheel && wheel.isGrounded) count++;
        return count >= 2;
    }
    void FixedUpdate()
    {
        var s = Settings;
        float speed = Vector3.Dot(body.linearVelocity, transform.forward);
        var arcade=ArcadeConfig.Shared;
        // The physical wake remains available to a skilled unassisted driver.
        // Only the assisted line gets a bend correction and a wider catch-up zone.
        bool assist=!car.IsExternallyDriven && ArcadeHandling.WakeAssist;
        float catchup=assist?Mathf.Clamp01(car.CatchupDraft):0f;
        float lengthScale=1f+arcade.catchupDraftLength*catchup;
        float width=s.halfWidth*(1f+arcade.catchupDraftWidth*catchup);
        float target = 0;
        Leader = null;
        if (speed >= s.minimumSpeed && Grounded())
        {
            float length = Mathf.Clamp(speed * s.wakeSeconds*lengthScale, s.minimumLength*lengthScale, s.maximumLength*lengthScale);
            int count = Physics.OverlapBoxNonAlloc(body.worldCenterOfMass + transform.forward * length * .5f,
                new Vector3(width, s.halfHeight, length * .5f), candidates,
                transform.rotation, s.vehicleLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var rigid = candidates[i].attachedRigidbody;
                if (!rigid || rigid == body || !rigid.TryGetComponent<CarAerodynamics>(out var lead) || !lead.isActiveAndEnabled) continue;
                Vector3 delta = rigid.worldCenterOfMass - body.worldCenterOfMass;
                float distance = Vector3.Dot(delta, transform.forward);
                float wake = Mathf.Clamp(Vector3.Dot(rigid.linearVelocity, lead.transform.forward) * s.wakeSeconds*lengthScale, s.minimumLength*lengthScale, s.maximumLength*lengthScale);
                if (distance < 2f || distance > wake || Vector3.Dot(rigid.linearVelocity, lead.transform.forward) < s.minimumSpeed) continue;
                if (Vector3.Dot(transform.forward, lead.transform.forward) < Mathf.Cos((s.alignmentDegrees+arcade.catchupDraftAngle*catchup) * Mathf.Deg2Rad)) continue;
                var right=assist ? WakeRight(transform,lead.transform) : lead.transform.right;
                float lateral = Mathf.Abs(Vector3.Dot(delta,right));
                if (lateral >= width || Mathf.Abs(Vector3.Dot(delta, lead.transform.up)) > s.halfHeight) continue;
                // A barrier between cars must not create a slipstream through the wall.
                int hits = Physics.RaycastNonAlloc(body.worldCenterOfMass, delta.normalized, blockers, delta.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool blocked = hits == blockers.Length;
                for (int h = 0; h < hits; h++) if (blockers[h].rigidbody != body && blockers[h].rigidbody != rigid) blocked = true;
                if (blocked) continue;
                float strength = (1f - .65f * Mathf.InverseLerp(4f, wake, distance)) * (1f - lateral / width);
                if (strength > target) { target = strength; Leader = lead; }
            }
        }
        DraftEfficiency = Mathf.MoveTowards(DraftEfficiency, target, Time.fixedDeltaTime / Mathf.Max(.01f, s.smoothingSeconds));
        DraftChanged?.Invoke(DraftEfficiency);
        if (Leader && car.GetThrottle() > .05f && car.GetBrakePressure() < .01f && !car.IsHandbrakeActive()
            && speed * 3.6f < car.TopSpeedKmh * car.RacePaceMultiplier * (car.Damage ? car.Damage.TopSpeedMultiplier : 1f) * SpeedMultiplier)
            body.AddForce(transform.forward * ((car.IsExternallyDriven || assist ? s.acceleration : 0f) * EffectiveDraft * car.GetThrottle()), ForceMode.Acceleration);
    }
    public void NotifyBump(float gain)=>BumpDrafted?.Invoke(gain);
}
