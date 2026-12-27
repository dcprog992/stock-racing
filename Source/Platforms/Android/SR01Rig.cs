using System.Collections.Generic;
using UnityEngine;

// The visual pivots are in the same metre-scale local coordinates as the race car.
// Run after CarController has applied the suspension pose to the four wheel roots.
[DefaultExecutionOrder(80)]
public sealed class SR01Rig : MonoBehaviour
{
    public const string PlayerPath = "VORLAN_SR01_v03/SR01";
    public const string RivalPath = "VORLAN_SR01_v03/SR01_Rival";
    public const string PaintName = "SR01_MainPaint";
    public const string KesslerPath = "KESSLER_K02_v01/K02";
    public const string KesslerRival = KesslerPath + "_Rival";
    public const string KesslerPaint = "K02_MainPaint";
    public const string RivantPath = "RIVANT_R03_v05/R03";
    public const string RivantRival = RivantPath + "_Rival";
    public const string RivantPaint = "R03_MainPaint";
    public const string SenraPath = "SENRA_S04_v02/S04";
    public const string SenraRival = SenraPath + "_Rival";
    public const string SenraPaint = "S04_MainPaint";
    public static bool IsStockPaint(string material) =>
        material == PaintName || material == KesslerPaint || material == RivantPaint || material == SenraPaint;
    public static string RivalResource(int id) => id switch
    {
        DriverGarage.Rivant => RivantRival,
        DriverGarage.Senra => SenraRival,
        DriverGarage.Kessler => KesslerRival,
        _ => RivalPath
    };
    static readonly string[] Axles = { "FL", "FR", "RL", "RR" };

    CarController driver;
    LODGroup levels;
    Transform[] calipers;
    bool cockpit;
    public Transform Body { get; private set; }
    public Vector3 CockpitAnchor => transform.Find("CameraAnchors/CockpitAnchor").localPosition;
    public Vector3 HoodAnchor => transform.Find("CameraAnchors/HoodAnchor").localPosition;
    public Vector3 MirrorAnchor => transform.Find("CameraAnchors/MirrorCameraAnchor").localPosition;

    public static void FitPlayer(CarController car, GameObject prefab)
    {
        if (!prefab)
        {
            Debug.LogError("Missing Resources/" + MenuShowroom.ModelPaths[DriverGarage.Selected], car);
            return;
        }

        var original = car.GetComponentsInChildren<MeshRenderer>(true);
        var originalSteering = car.GetComponentsInChildren<SteeringWheelVisual>(true);
        var visual = Instantiate(prefab, car.transform, false);
        var rig = visual.AddComponent<SR01Rig>();
        rig.Body = visual.transform.Find("Body");
        rig.levels = visual.GetComponent<LODGroup>();
        rig.driver = car;
        rig.calipers = new Transform[4];
        for (int i = 0; i < Axles.Length; ++i)
        {
            car.wheelMeshes[i] = visual.transform.Find("Wheels/Wheel_" + Axles[i]);
            rig.calipers[i] = visual.transform.Find("Brakes/Caliper_" + Axles[i]);
        }
        foreach (var renderer in original) renderer.enabled = false;
        foreach (var wheel in originalSteering) wheel.enabled = false;
        var steering = visual.transform.Find("Interior/SteeringWheel").gameObject.AddComponent<SteeringWheelVisual>();
        steering.car = car;
    }

    public void AddRivalWheels(List<Transform> wheels)
    {
        Body = transform.Find("Body");
        // SpeedwayOpponent expects the rear axle first, then the front axle.
        foreach (int i in new[] { 2, 3, 0, 1 }) wheels.Add(transform.Find("Wheels/Wheel_" + Axles[i]));
        enabled = false; // Rival prefab has no caliper meshes or cockpit instruments.
    }

    public Transform CreateDetachedWheel(Transform pivot, int index)
    {
        var debris = new GameObject(pivot.name + " debris").transform;
        debris.SetPositionAndRotation(pivot.position, pivot.rotation);
        // Keep the mid-detail wheel for the player, or the nearest available rival wheel.
        string level = driver ? "_L1" : "_L2";
        Transform wheel = pivot.Find("Wheel_" + Axles[index] + level);
        Instantiate(wheel, debris, false);
        pivot.gameObject.SetActive(false);
        if (driver) calipers[index].gameObject.SetActive(false);
        return debris;
    }

    public void SetCockpit(bool active)
    {
        if (active == cockpit) return;
        cockpit = active;
        levels.ForceLOD(active ? 0 : -1);
    }

    public Vector3 ScreenCenter
    {
        get
        {
            var surface = transform.Find("Interior/DashboardScreen/DashboardScreen_L0").GetComponent<MeshFilter>();
            var centre = surface.transform.TransformPoint(surface.sharedMesh.bounds.center);
            return transform.InverseTransformPoint(centre) + .003f * Vector3.back;
        }
    }

    public Vector3[] MirrorCorners()
    {
        // FBX import may reorder vertices. Sort in cockpit coordinates for mirrored UVs.
        var plane = transform.Find("Interior/RearViewMirror/RearViewMirror_L0").GetComponent<MeshFilter>();
        var vertices = plane.sharedMesh.vertices;
        var centre = plane.sharedMesh.bounds.center;
        var corners = new Vector3[4];
        foreach (var vertex in vertices)
        {
            int corner = (vertex.x > centre.x ? 1 : 0) + (vertex.y < centre.y ? 2 : 0);
            corners[corner] = transform.InverseTransformPoint(plane.transform.TransformPoint(vertex)) + .002f * Vector3.back;
        }
        return corners;
    }

    void LateUpdate()
    {
        for (int i = 0; i < calipers.Length; ++i)
        {
            Transform wheel = driver.wheelMeshes[i];
            if (!wheel) continue;
            var caliper = calipers[i];
            if (!caliper.gameObject.activeSelf) caliper.gameObject.SetActive(true);
            WheelCollider hub = driver.wheelColliders[i];
            caliper.SetPositionAndRotation(wheel.position, hub.transform.rotation * Quaternion.AngleAxis(hub.steerAngle, Vector3.up));
        }
    }
}
