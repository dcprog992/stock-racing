using UnityEngine;

public static class DrivingSettings
{
    public enum Aid { ABS, TCS, ESP }
    public static bool Enabled(Aid aid)
    {
        // Old saves had a single setting for ABS and stability. TCS was always on.
        int fallback=aid==Aid.TCS ? 1 : PlayerPrefs.GetInt("Speedway.ForgiveMistakes",1);
        return PlayerPrefs.GetInt("StockRacing.Assist."+aid,fallback)!=0;
    }
    public static void SetAid(Aid aid,bool enable)
    {
        PlayerPrefs.SetInt("StockRacing.Assist."+aid,enable?1:0);
        PlayerPrefs.Save();
        foreach(var car in Object.FindObjectsByType<CarController>())
            if(!car.IsExternallyDriven)car.LoadDrivingAids();
    }
    const string GasKey = "StockRacing.AnalogGas";
    const string BrakeKey = "StockRacing.AnalogBrake";
    const string SlideKey = "StockRacing.AnalogWheel";
    const string SlideSensitivityKey = "StockRacing.AnalogWheelSensitivity";

    public static bool AnalogGas => PlayerPrefs.GetInt(GasKey, 0) != 0;
    public static bool AnalogBrake => PlayerPrefs.GetInt(BrakeKey, 0) != 0;
    public static bool AnalogWheel => TouchWheel && PlayerPrefs.GetInt(SlideKey, 0) != 0;
    public static float SlideSensitivity => Mathf.Clamp01(PlayerPrefs.GetFloat(SlideSensitivityKey, .5f));

    public static void SetAnalogGas(bool value) => SaveMode(GasKey, value);
    public static void SetAnalogBrake(bool value) => SaveMode(BrakeKey, value);
    public static void SetAnalogWheel(bool value) => SaveMode(SlideKey, value);
    public static void SetSlideSensitivity(float value) =>
        PlayerPrefs.SetFloat(SlideSensitivityKey, Mathf.Clamp01(value));

    static void SaveMode(string key, bool value)
    {
        PlayerPrefs.SetInt(key, value ? 1 : 0);
        PlayerPrefs.Save();
        MobileDriveInput.Reset();
    }

    public const string SensitivityKey="StockRacing.SteeringSensitivity";
    public const string SteeringTypeKey="StockRacing.TouchSteering";
    public static float Sensitivity=>Mathf.Clamp(PlayerPrefs.GetFloat(SensitivityKey,1f),.5f,2f);
    const string TurnRateKey = "StockRacing.SteeringRate";
    public static float TurnRate => Mathf.Clamp(PlayerPrefs.GetFloat(TurnRateKey, 1f), .65f, 1.5f);
    public static void SetTurnRate(float value) => PlayerPrefs.SetFloat(TurnRateKey, Mathf.Clamp(value, .65f, 1.5f));
    public static int Mode=>Mathf.Clamp(PlayerPrefs.GetInt(SteeringTypeKey,0),0,2);
    public static bool TouchWheel=>Mode==1;
    public static void SetMode(int mode){PlayerPrefs.SetInt(SteeringTypeKey,Mathf.Clamp(mode,0,2));PlayerPrefs.Save();MobileDriveInput.Reset();foreach(var tilt in Object.FindObjectsByType<TiltSteering>())tilt.Recenter();}
    public static void SetSensitivity(float value){PlayerPrefs.SetFloat(SensitivityKey,Mathf.Clamp(value,.5f,2f));}
    public static void SetTouchWheel(bool wheel){PlayerPrefs.SetInt(SteeringTypeKey,wheel?1:0);PlayerPrefs.Save();}
    // AI uses its original calibration. Only the local driver's steering gain changes.
    public static float SteeringAngle(float input,float maxAngle,float speedLimit,bool external)
    {return Mathf.Clamp(input*Mathf.Min(maxAngle,speedLimit)*(external || !TouchWheel || AnalogWheel ? 1 : Sensitivity),-maxAngle,maxAngle);}
}
