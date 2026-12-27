using UnityEngine;

// Distances measured in plan from the stripe. Positive lateral offsets face the outside wall.
public static class RivetOval
{
    public const float Length = 804f, Radius = 68f, HalfWidth = 9f;
    public const float Straight = Length * .5f - Mathf.PI * Radius;
    public const int Segments = 536;

    public static Vector3 Point(float distance, float offset = 0)
    {
        float s = Mathf.Repeat(distance + Straight * .5f, Length);
        float sign = s < Length * .5f ? 1f : -1f;
        s %= Length * .5f;
        float angle = Mathf.Max(0, s - Straight) / Radius;
        float x = Mathf.Min(s, Straight) - Straight * .5f + (Radius + offset) * Mathf.Sin(angle);
        float z = -(Radius + offset) * Mathf.Cos(angle);
        float inside = s < Straight ? -Mathf.Min(s, Straight - s) : Mathf.Min(s - Straight, Length * .5f - s);
        float bank = Mathf.SmoothStep(2, 12, (inside + 25f) / 57f);
        return new Vector3(x * sign, (offset + HalfWidth) * Mathf.Tan(bank * Mathf.Deg2Rad), z * sign);
    }

    public static Vector3 Forward(float distance) =>
        Vector3.ProjectOnPlane(Point(distance + .5f) - Point(distance - .5f), Vector3.up).normalized;

    // Sample every 2 m, as required by the traffic controller's longitudinal gap calculation.
    public static Vector3[] Lane(float offset)
    {
        var path = new Vector3[(int)Length / 2];
        for (int i = 0; i < path.Length; i++) path[i] = Point(2 * i, offset);
        return path;
    }

    public static float[] SpeedPlan(float offset, bool hardcore = false)
    {
        var plan = new float[(int)Length / 2];
        float turnSquared = (Radius + offset) * 12.35f;
        for (int i = 0; i < plan.Length; i++)
        {
            float x = Mathf.Repeat(2 * i + Straight * .5f, Length * .5f);
            float brakingRoom = Mathf.Max(0, Straight - x - 18f);
            // Rivet is banked. Carry speed into the turn without changing the launch target.
            float normal = turnSquared + 2f * 4.7f * brakingRoom;
            float blend = hardcore ? Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(74f,0f,brakingRoom)) : 0f;
            plan[i] = Mathf.Sqrt(normal + blend * (Radius + offset) * 2.85f);
        }
        return plan;
    }
}
