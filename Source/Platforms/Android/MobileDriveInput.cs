using UnityEngine;

public static class MobileDriveInput
{
    public static bool Left, Right, Handbrake, Clutch;
    public static float Throttle { get; private set; }
    public static float BrakePressure { get; private set; }
    // Binary input remains available to keyboard and launch checks.
    public static bool Gas
    {
        get => Throttle > 0;
        set => Throttle = value ? 1 : 0;
    }
    public static bool Brake
    {
        get => BrakePressure > 0;
        set => BrakePressure = value ? 1 : 0;
    }
    public static void SetThrottle(float value) => Throttle = Mathf.Clamp01(value);
    public static void SetBrake(float value) => BrakePressure = Mathf.Clamp01(value);
    private static bool up,down;
    public static float WheelAxis;
    public static float Steering => DrivingSettings.Mode==2 ? TiltSteering.Axis : DrivingSettings.TouchWheel ? Mathf.Clamp(WheelAxis,-1f,1f) : (Right ? 1f : 0f)-(Left ? 1f : 0f);
    public static void ShiftUp()=>up=true;
    public static void ShiftDown()=>down=true;
    public static bool ConsumeUp(){bool value=up;up=false;return value;}
    public static bool ConsumeDown(){bool value=down;down=false;return value;}
    public static void Reset(){Left=Right=Gas=Brake=Handbrake=Clutch=up=down=false;WheelAxis=0;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Initialize()=>Reset();
}
