using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Single UI mesh, no per-drag texture uploads. Keep the hue even at black or grey.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class BoothPicker : MaskableGraphic, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
{
    public Action<Color32> Changed;
    const float Half=.235f;
    float hue,saturation,value;
    int? pointer;
    bool onRing;
    public void SetPaint(Color32 paint)
    {
        Color.RGBToHSV(paint,out float h,out saturation,out value);
        if(saturation>0 && value>0) hue=h;
        SetVerticesDirty();
    }
    public void OnInitializePotentialDrag(PointerEventData e)=>e.useDragThreshold=false;
    public void OnPointerDown(PointerEventData e)
    {
        if(pointer.HasValue || e.button!=PointerEventData.InputButton.Left)return;
        pointer=e.pointerId;
        Pick(e,true);
    }
    public void OnDrag(PointerEventData e){if(pointer==e.pointerId)Pick(e,false);}
    public void OnPointerUp(PointerEventData e){if(pointer==e.pointerId)pointer=null;}
    protected override void OnDisable(){pointer=null;base.OnDisable();}
    void OnApplicationFocus(bool focus){if(!focus)pointer=null;}
    void Pick(PointerEventData e,bool first)
    {
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,e.position,e.pressEventCamera,out var p))return;
        var r=rectTransform.rect;
        p=(p-r.center)/Mathf.Max(1,Mathf.Min(r.width,r.height));
        if(first)
        {
            if(p.sqrMagnitude>.55f*.55f){pointer=null;return;}
            onRing=Mathf.Max(Mathf.Abs(p.x),Mathf.Abs(p.y))>Half+.027f;
        }
        if(onRing)
        {
            hue=Mathf.Repeat(Mathf.Atan2(-p.y,p.x)/(2*Mathf.PI),1);
            if(value<.001f || saturation<.001f){value=.88f;saturation=.92f;}
        }
        else
        {
            saturation=Mathf.Clamp01(.5f+p.x/(2*Half));
            value=Mathf.Clamp01(.5f+p.y/(2*Half));
        }
        Changed?.Invoke(Color.HSVToRGB(hue,saturation,value));
        SetVerticesDirty();
    }
    static Vector2 Dir(float h)=>new Vector2(Mathf.Cos(2*Mathf.PI*h),-Mathf.Sin(2*Mathf.PI*h));
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r=rectTransform.rect;
        float size=Mathf.Min(r.width,r.height);
        void Point(Vector2 p,Color tint)=>mesh.AddVert(r.center+p*size,tint,Vector2.zero);
        void Quad(int i,int j)
        {
            mesh.AddTriangle(i,j,i+1);
            mesh.AddTriangle(i+1,j,j+1);
        }
        void Ring(Vector2 center,float radius,float stroke,int n,Color tint,bool spectrum=false)
        {
            for(int i=0;i<=n;i++)
            {
                float t=(float)i/n;
                Color c=spectrum?Color.HSVToRGB(t,1,1):tint;
                var dir=Dir(t);
                int ix=mesh.currentVertCount;
                Point(center+dir*(radius-stroke),c);
                Point(center+dir*(radius+stroke),c);
                if(i>0)Quad(ix-2,ix);
            }
        }
        Ring(Vector2.zero,.429f,.057f,120,Color.white,true);
        const int steps=12;
        for(int y=0;y<=steps;y++)
        for(int x=0;x<=steps;x++)
        {
            float s=(float)x/steps,v=(float)y/steps;
            Point(new Vector2(s-.5f,v-.5f)*(Half*2),Color.HSVToRGB(hue,s,v));
            if(x>0 && y>0)
            {
                int i=mesh.currentVertCount-2;
                Quad(i-steps-1,i);
            }
        }
        void Knob(Vector2 p,float radius)
        {
            Ring(p,radius,.012f,36,new Color(0,0,0,.62f));
            Ring(p,radius,.007f,36,Color.white);
        }
        Knob(Dir(hue)*.429f,.052f);
        Knob(new Vector2(saturation-.5f,value-.5f)*(Half*2),.036f);
    }
}
