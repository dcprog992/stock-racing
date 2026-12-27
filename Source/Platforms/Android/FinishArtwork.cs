using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class FinishArtwork : MaskableGraphic
{
    public enum Motif { Halo, Sparks }
    public Motif motif;
    VertexHelper mesh;
    float phase;

    public void Burst(float t)
    {
        if (phase == t) return;
        phase = t;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        mesh = vh;
        switch (motif)
        {
            case Motif.Halo: Halo(); break;
            case Motif.Sparks: Sparks(); break;
        }
        mesh = null;
    }

    void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
    {
        int i = mesh.currentVertCount;
        mesh.AddVert(a,tint,Vector2.zero); mesh.AddVert(b,tint,Vector2.zero);
        mesh.AddVert(c,tint,Vector2.zero); mesh.AddVert(d,tint,Vector2.zero);
        mesh.AddTriangle(i,i+1,i+2); mesh.AddTriangle(i,i+2,i+3);
    }

    void Halo()
    {
        var size = rectTransform.rect.size * .5f;
        Color fade = color;
        fade.a = 0;
        mesh.AddVert(Vector2.zero,color,Vector2.one);
        for (int i=0; i<=48; i++)
        {
            float a = i * Mathf.PI / 24;
            mesh.AddVert(new Vector2(size.x*Mathf.Cos(a),size.y*Mathf.Sin(a)),fade,Vector2.zero);
            if (i>0) mesh.AddTriangle(0,i,i+1);
        }
    }

    void Sparks()
    {
        if (phase<=0 || phase>=1) return;
        for (int i=0; i<36; i++)
        {
            float t = Mathf.Clamp01(phase*1.35f - (i%7)*.053f);
            float a = (i*137.5f)*Mathf.Deg2Rad;
            float radius = 70+(1-(1-t)*(1-t))*(66+i%9*13);
            Vector2 p = new Vector2(Mathf.Cos(a)*radius*1.25f,Mathf.Sin(a)*radius*.52f + 24*t-61*t*t);
            float spin = a+7*t;
            Vector2 dir = new Vector2(Mathf.Cos(spin),Mathf.Sin(spin));
            var u = dir * (i%3+4);
            var v = new Vector2(-dir.y,dir.x)*1.8f;
            var c = i%4==0 ? Color.white : color;
            c.a *= Mathf.Clamp01(t*8) * (1-t*t) * Mathf.Clamp01((p.y+104)*.04f);
            Quad(p-u-v,p+u-v,p+u+v,p-u+v,c);
        }
    }


}
