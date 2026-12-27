using UnityEngine;
using System.Collections.Generic;

public static class PackTrackSurface
{
    static PhysicsMaterial sliding,road;
    static readonly HashSet<Collider> barriers=new();
    public static bool IsBarrier(Collider collider)=>barriers.Contains(collider);
    // Keep side contact slippery between cars and along the barrier.
    public static PhysicsMaterial Sliding
    {
        get
        {
            if(!sliding)sliding=new PhysicsMaterial("Seamless racing contact"){
                dynamicFriction=0,staticFriction=0,bounciness=0,
                frictionCombine=PhysicsMaterialCombine.Minimum,bounceCombine=PhysicsMaterialCombine.Minimum};
            return sliding;
        }
    }
    static PhysicsMaterial Road
    {
        get
        {
            // Maximum wins over the chassis' Minimum. WheelCollider has separate tyre curves.
            if(!road)road=new PhysicsMaterial("Chassis on asphalt"){
                dynamicFriction=.58f,staticFriction=.82f,bounciness=0,
                frictionCombine=PhysicsMaterialCombine.Maximum,bounceCombine=PhysicsMaterialCombine.Minimum};
            return road;
        }
    }
    public static void Setup()
    {
        barriers.Clear();
        foreach(var collider in Object.FindObjectsByType<Collider>())
        {
            if(collider.attachedRigidbody || collider.isTrigger)continue;
            string name=collider.name;
            bool wall=name.Contains("barrier",System.StringComparison.OrdinalIgnoreCase)
                || name.Contains("wall",System.StringComparison.OrdinalIgnoreCase)
                || name.Contains("guardrail",System.StringComparison.OrdinalIgnoreCase);
            if(wall)barriers.Add(collider);
            collider.sharedMaterial=wall?Sliding:Road;
        }
    }
}

