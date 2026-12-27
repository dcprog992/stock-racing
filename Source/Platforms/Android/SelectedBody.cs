using System.Collections.Generic;
using UnityEngine;

public sealed class SelectedBody : MonoBehaviour
{
    readonly List<MeshRenderer> cockpit = new();
    MeshRenderer[] exterior;
    CameraFollow view;
    bool inside;

    public void Fit(CarController car)
    {
        var prefab = Resources.Load<GameObject>(MenuShowroom.ModelPaths[DriverGarage.Selected]);
        if (DriverGarage.UsesStockRig(DriverGarage.Selected))
        {
            // The authored rig already matches the collider coordinates. It owns its cockpit.
            SR01Rig.FitPlayer(car, prefab);
            enabled = false;
            return;
        }
        var visual = Instantiate(prefab).transform;
        visual.position = Vector3.zero;
        exterior = visual.GetComponentsInChildren<MeshRenderer>();
        Bounds bounds = exterior[0].bounds;
        foreach (var renderer in exterior) bounds.Encapsulate(renderer.bounds);
        visual.position -= bounds.center;
        var wheels = new List<Transform>();
        SpeedwayOpponent.GroupWheels(visual, wheels);
        if (wheels.Count != 4)
        {
            Debug.LogError("Missing wheels on " + prefab.name);
            Destroy(visual.gameObject);
            enabled = false;
            return;
        }

        // Match axle centres before binding the visual pivots to the existing suspension.
        Vector3 LocalWheel(int i) => transform.InverseTransformPoint(car.wheelMeshes[i].position);
        Vector3 axle = (LocalWheel(0)+LocalWheel(1)+LocalWheel(2)+LocalWheel(3))*.25f;
        float width = Mathf.Abs(LocalWheel(0).x-LocalWheel(1).x);
        float length = Mathf.Abs(LocalWheel(0).z-LocalWheel(2).z);
        float sx = width / Mathf.Abs(wheels[0].position.x-wheels[1].position.x);
        float sz = length / Mathf.Abs(wheels[0].position.z-wheels[2].position.z);
        visual.localScale = Vector3.Scale(visual.localScale,new Vector3(sx, (sx+sz)*.5f, sz));
        Vector3 center = Vector3.zero;
        foreach (var wheel in wheels) center += wheel.position*.25f;
        visual.position += axle-center;
        foreach (var renderer in GetComponentsInChildren<MeshRenderer>())
        {
            if (!renderer.enabled) continue;
            renderer.enabled=false;
            if (!VehicleSurfaceFinish.IsWheel(renderer.transform)) cockpit.Add(renderer);
        }
        visual.SetParent(transform,false);
        if (DriverGarage.Selected == DriverGarage.Priora)
        {
            car.gameObject.AddComponent<PrioraCluster>().Bind(car,visual);
            enabled=false;
        }
        for (int i=0;i<4;i++)
        {
            var wheel=wheels[(i+2)%4];
            wheel.SetParent(transform,true);
            wheel.localPosition=LocalWheel(i);
            car.wheelMeshes[i]=wheel;
        }
    }

    void Start() => view = Camera.main ? Camera.main.GetComponent<CameraFollow>() : null;

    void LateUpdate()
    {
        bool active = view && view.CurrentView==CameraFollow.View.Cockpit;
        if (active==inside) return;
        inside=active;
        foreach (var renderer in cockpit) if (renderer) renderer.enabled=inside;
        foreach (var renderer in exterior) if (renderer) renderer.enabled=!inside;
    }
}
