using UnityEngine;

[CreateAssetMenu(menuName="Stock Racing/Ambience Audio")]
public sealed class AmbienceAudioConfig:ScriptableObject
{
    [Range(0,1)] public float menuVolume=.16f;
    [Range(0,1)] public float windVolume=.10f;
    [Range(0,1)] public float packVolume=.065f;
    public AnimationCurve windBySpeed=new(new Keyframe(0,0),new Keyframe(50,.04f),new Keyframe(160,.35f),new Keyframe(320,1));
    [Range(.2f,4)] public float crossfade=1.2f;
    [Min(.05f)] public float fadeSeconds=.8f;
    [Range(0,1)] public float cockpitWind=.28f;
    [Range(0,1)] public float cockpitPack=.45f;
    [Min(10)] public float packDistance=85f;
    [Header("Quiet atmospheric background")]
    [Range(0,.1f)] public float menuWind=.013f;
    [Range(0,.1f)] public float stoppedWind=.012f;
    [Range(500,5000)] public float windCutoff=1800f;
    [Range(500,5000)] public float carsCutoff=2600f;
    [Min(2)] public float eventMinimumSeconds=8f;
    [Min(2)] public float eventMaximumSeconds=12f;
    [Min(10)] public float eventMinimumGap=24f;
    [Min(10)] public float eventMaximumGap=45f;
    [Range(0,1)] public float draftWindGain=.015f;
}

