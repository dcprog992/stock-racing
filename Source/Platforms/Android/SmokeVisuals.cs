using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class SmokeVisuals
{
    static Material smoke,sparks;
    static readonly List<ParticleSystemVertexStream> Streams=new(){ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV};
    public static Material Material(bool detailed){if(!smoke)smoke=Resources.Load<Material>("Visuals/SoftSmoke");return smoke;}
    public static Material SparkMaterial {get{if(!sparks)sparks=Resources.Load<Material>("Visuals/SoftSparks");return sparks;}}
    public static void Bind(ParticleSystem particles,bool spark=false)
    {
        var renderer=particles.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=spark?SparkMaterial:Material(false);
        renderer.SetActiveVertexStreams(Streams);renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        var color=particles.colorOverLifetime;color.enabled=true;var fade=new Gradient();
        fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,spark?.06f:.12f),new GradientAlphaKey(.65f,.55f),new GradientAlphaKey(0,1)});color.color=fade;
    }
    public static void Configure(ParticleSystem particles,bool engine)
    {
        int q=GameGraphics.Level;var main=particles.main;main.maxParticles=engine?(q==0?48:q==1?80:110):(q==0?64:q==1?100:140);
        main.startLifetime=q==0?new ParticleSystem.MinMaxCurve(.6f,1):new ParticleSystem.MinMaxCurve(.65f,1.45f);
        main.startSize=new ParticleSystem.MinMaxCurve(.38f,.73f);main.startRotation=new ParticleSystem.MinMaxCurve(0,Mathf.PI*2);
        main.startColor=engine?new Color(.26f,.27f,.29f,.39f):new Color(.80f,.83f,.85f,.37f);
        var noise=particles.noise;noise.enabled=false;var rotation=particles.rotationOverLifetime;rotation.enabled=true;rotation.z=new ParticleSystem.MinMaxCurve(-.06f,.06f);
        Bind(particles);
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sortMode = ParticleSystemSortMode.Distance;
        renderer.maxParticleSize = engine ? .16f : .12f;
    }
}
