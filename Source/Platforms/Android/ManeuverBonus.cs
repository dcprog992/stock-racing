using System;
using UnityEngine;

// One instance per race. Points are provisional until SpeedwayRace settles the result.
internal sealed class ManeuverBonus
{
    internal enum Kind { Draft, Bump, NearMiss, Slingshot }
    const int LapLimit = 8, RaceLimit = 40;
    int currentLap, lapPoints, counted;
    internal int Total { get; private set; }

    internal int TryAward(Kind kind, int completedLaps)
    {
        if (completedLaps < currentLap || completedLaps >= GameFlow.MaxLaps || Total >= RaceLimit)
            return 0;
        if (completedLaps > currentLap)
        {
            currentLap = completedLaps;
            lapPoints = counted = 0;
        }
        int flag = 1 << (int)kind;
        if ((counted & flag) != 0) return 0;
        counted |= flag;
        int value = kind is Kind.Bump or Kind.NearMiss ? 3 : 2;
        int points = Math.Min(value, Math.Min(LapLimit - lapPoints, RaceLimit - Total));
        lapPoints += points;
        Total += points;
        return points;
    }

    internal int Gross(bool dnf) => dnf ? (Total + 2) / 5 : Total;

    CarAerodynamics leader;
    float draftSeconds;
    bool draftCredited;

    internal bool HeldDraft(CarAerodynamics aero, float dt)
    {
        var target = aero && aero.EffectiveDraft > .3f ? aero.Leader : null;
        if (!target || target != leader)
        {
            leader = target;
            draftSeconds = 0;
            draftCredited = false;
        }
        // Crossing the finish line does not start a second slipstream.
        if (!target || draftCredited) return false;
        draftSeconds += dt;
        if (draftSeconds < 1.5f) return false;
        draftCredited = true;
        return true;
    }

    enum Phase { Waiting, Ahead, Alongside }
    struct Pass
    {
        public CarController Rival;
        public Phase Phase;
    }
    readonly Pass[] passes = new Pass[GameFlow.MaxRivals];
    int count;

    internal void RegisterRivals(CarController[] cars)
    {
        foreach (var other in cars)
            if (other.IsExternallyDriven && count < passes.Length)
                passes[count++].Rival = other;
    }

    internal bool CleanPass(CarController player)
    {
        var config = FeatureConfig.Shared;
        bool eligible = player.GetSpeedKmh() > config.nearMissSpeed &&
            (!player.PackEffects || Time.fixedTime - player.PackEffects.LastVehicleContact > .3f);
        bool passed = false;
        for (int i = 0; i < count; ++i)
        {
            ref Pass pass = ref passes[i];
            var rival = pass.Rival;
            if (!eligible || !rival || !rival.isActiveAndEnabled || rival.DetachedWheelCount > 0 ||
                Vector3.Dot(player.transform.forward, rival.transform.forward) < .92f)
            {
                pass.Phase = Phase.Waiting;
                continue;
            }
            Vector3 local = player.transform.InverseTransformPoint(rival.transform.position);
            if (Mathf.Abs(local.y) > 1.6f || Mathf.Abs(local.x) > 6f || local.z < -10f)
                pass.Phase = Phase.Waiting;
            else if (local.z > 3f) pass.Phase = Phase.Ahead;
            else if (pass.Phase == Phase.Ahead && local.z <= 0)
            {
                float clearance = Mathf.Abs(local.x);
                pass.Phase = local.z > -4f && clearance > 1.9f && clearance < config.nearMissLateral
                    ? Phase.Alongside : Phase.Waiting;
            }
            else if (pass.Phase == Phase.Alongside && local.z < -5f)
            {
                // Require the rear to clear the rival without side contact.
                pass.Phase = Phase.Waiting;
                passed = true;
            }
        }
        return passed;
    }
}
