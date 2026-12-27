using UnityEngine;
public sealed class CollisionHaptics:MonoBehaviour
{
    float next;CarController car;
    void Awake(){car=GetComponent<CarController>();}
    void OnCollisionEnter(Collision hit){Pulse(hit.impulse.magnitude/Mathf.Max(1,GetComponent<Rigidbody>().mass));}
    void OnCollisionStay(Collision hit)
    {
        if(hit.contactCount>0 && Mathf.Abs(Vector3.Dot(hit.GetContact(0).normal,transform.right))>.65f && car.GetSpeedKmh()>30)Pulse(.6f);
    }
    void Pulse(float strength)
    {
        if(!car || car.IsExternallyDriven || PlayerPrefs.GetInt("StockRacing.Haptics",1)==0 || Time.unscaledTime<next || strength<.3f)return;
        next=Time.unscaledTime+FeatureConfig.Shared.hapticCooldown;
        #if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer");using var activity=unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var vibrator=activity.Call<AndroidJavaObject>("getSystemService","vibrator");if(vibrator==null || !vibrator.Call<bool>("hasVibrator"))return;
            int ms=Mathf.RoundToInt(Mathf.Lerp(FeatureConfig.Shared.hapticMinimumMs,FeatureConfig.Shared.hapticMaximumMs,Mathf.Clamp01(strength/12)));
            using var version=new AndroidJavaClass("android.os.Build$VERSION");
            if(version.GetStatic<int>("SDK_INT")>=26){using var effects=new AndroidJavaClass("android.os.VibrationEffect");using var effect=effects.CallStatic<AndroidJavaObject>("createOneShot",(long)ms,60);vibrator.Call("vibrate",effect);}
            else vibrator.Call("vibrate",(long)ms);
        }
        catch(AndroidJavaException){/* Devices without vibrator service remain playable. */}
        #endif
    }
}
