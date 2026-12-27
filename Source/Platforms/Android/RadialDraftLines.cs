using UnityEngine;
using UnityEngine.UI;

// One pooled UI mesh; the clear circle is measured in screen-height units, not aspect-scaled UVs.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class RadialDraftLines:MaskableGraphic
{
    public float Intensity {get;set;}
    float shown,clock;
    protected override void Awake(){base.Awake();raycastTarget=false;}
    public float Boost { get; set; }
    void Update()
    {
        if (Time.timeScale <= 0 || (Intensity <= 0 && shown <= 0)) return;
        shown = Mathf.MoveTowards(shown,Mathf.Clamp01(Intensity),Time.deltaTime*3);
        clock += Time.deltaTime * (.43f + shown*.77f + Boost*.6f);
        SetVerticesDirty();
    }
    public static float ClearRadius(Vector2 screen)=>screen.y*PackRacingConfig.Shared.safeRadius;
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();if(shown<.002f)return;
        var s=PackRacingConfig.Shared;var rect=rectTransform.rect;Vector2 center=rect.center;
        float inner = Mathf.Max(ClearRadius(rect.size),rect.height*.33f);
        float scale = rect.height / 900f;
        int count = GameGraphics.Level == 0 ? s.streakCount/2 : s.streakCount;
        for (int i=0; i<count; i++)
        {
            float angle = i*2.399963f;
            var dir = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            float outer = .52f*Mathf.Min(rect.width/Mathf.Max(.001f,Mathf.Abs(dir.x)),rect.height/Mathf.Max(.001f,Mathf.Abs(dir.y)));
            float start = Mathf.Max(inner,outer*.54f);
            float seed = Mathf.Repeat(i*.618034f,1);
            float t = Mathf.Repeat(clock*s.streakSpeed*scale*(.48f+seed*.5f)/(outer-start)+seed,1);
            float radius = Mathf.Lerp(start,outer,t);
            float length = s.streakLength*scale*(.5f+seed)*(.45f+shown+Boost*.5f);
            Vector2 a=center+dir*Mathf.Max(start,radius-length), b=center+dir*radius;
            Vector2 side=new Vector2(-dir.y,dir.x)*s.streakWidth*scale*(.35f+.5f*seed);
            float alpha=shown*s.streakAlpha*Mathf.Sin(t*Mathf.PI)*(.6f+seed)*(.3f+.95f*Mathf.Abs(dir.x));
            Color light = Color.Lerp(new Color(.65f,.88f,1),new Color(1,.78f,.36f),Boost);
            Beam(vh,a,b,side*3.4f,light,alpha*.26f);
            Beam(vh,a,b,side,light,alpha);
        }
    }

    static void Beam(VertexHelper vh,Vector2 a,Vector2 b,Vector2 side,Color light,float alpha)
    {
        int first = vh.currentVertCount;
        var middle = Vector2.Lerp(a,b,.72f);
        light.a = 0;
        vh.AddVert(a,light,Vector2.zero);
        vh.AddVert(b,light,Vector2.zero);
        light.a = alpha;
        vh.AddVert(middle+side,light,Vector2.zero);
        vh.AddVert(middle-side,light,Vector2.zero);
        vh.AddTriangle(first,first+2,first+3);
        vh.AddTriangle(first+1,first+3,first+2);
    }
}
