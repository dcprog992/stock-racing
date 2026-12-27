using UnityEngine;
[DefaultExecutionOrder(-300)]
public sealed class TiltSteering:MonoBehaviour
{
    public static float Axis {get;private set;}
    float neutral,filtered;bool calibrated;ScreenOrientation orientation;
    public static float Normalize(float value,float deadzone,float full,float sensitivity)
    {float magnitude=Mathf.Max(0,Mathf.Abs(value)-deadzone)/Mathf.Max(.01f,full-deadzone);return Mathf.Clamp(Mathf.Sign(value)*magnitude*sensitivity,-1,1);}
    public void Recenter(){calibrated=false;filtered=0;Axis=0;}
    void Update()
    {
        if(DrivingSettings.Mode!=2 || Time.timeScale==0 || !Application.isFocused){Axis=0;calibrated=false;return;}
        if(orientation!=Screen.orientation){orientation=Screen.orientation;Recenter();}
        // Unity acceleration follows screen coordinates in landscape; neutral is captured on activation.
        float sample=Input.acceleration.x;
        if(!calibrated){neutral=sample;calibrated=true;}
        float value=Normalize(sample-neutral,PresentationSettings.TiltDeadzone,FeatureConfig.Shared.fullTilt,PlayerPrefs.GetFloat("StockRacing.TiltSensitivity",1));
        filtered=Mathf.Lerp(filtered,value,1-Mathf.Exp(-Time.unscaledDeltaTime/FeatureConfig.Shared.tiltFilter));Axis=filtered;
    }
    void OnApplicationPause(bool paused){if(paused)Recenter();}
    void OnDisable(){Axis=0;calibrated=false;}
}
