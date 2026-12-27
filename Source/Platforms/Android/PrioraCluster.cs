using UnityEngine;

public sealed class PrioraCluster : MonoBehaviour
{
    public Transform Visual {get; private set;}
    CarController driver;
    Transform speed, rpm;

    public void Bind(CarController car, Transform model)
    {
        Visual=model;
        driver=car;
        var wheel = Pivot(model,"priora_steer");
        if (wheel)
        {
            var steering=wheel.gameObject.AddComponent<SteeringWheelVisual>();
            steering.car=car;
            steering.rotationAxis=new Vector3(0,-.31f,.95f);
        }
        rpm=Pivot(model,"priora_needle_tacho");
        speed=Pivot(model,"priora_needle_speedo");
    }

    Transform Pivot(Transform model,string name)
    {
        var part=System.Array.Find(model.GetComponentsInChildren<Transform>(), t=>t.name==name);
        if (!part) return null;
        var pivot=new GameObject(name+" axis").transform;
        pivot.SetParent(transform,false);
        pivot.position=part.position;
        part.SetParent(pivot,true);
        return pivot;
    }

    void LateUpdate()
    {
        var axis=new Vector3(0,-.22f,1).normalized;
        if (speed) speed.localRotation=Quaternion.AngleAxis(-245*Mathf.Clamp01(driver.GetSpeedKmh()/220f),axis);
        if (rpm) rpm.localRotation=Quaternion.AngleAxis(-245*Mathf.Clamp01(driver.GetRPM()/8000f),axis);
    }
}
