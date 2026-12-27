using UnityEngine;
using UnityEngine.EventSystems;

// Relative travel, independent of the knob's short visual rail and screen DPI.
// Each new drag starts at the saved size, with no jump on pointer-down.
[RequireComponent(typeof(GridGraphic))]
public sealed class StickerHandle : MonoBehaviour, IPointerDownHandler, IDragHandler,
    IPointerUpHandler, IInitializePotentialDragHandler
{
    public enum Axis { Width, Height, Both }
    public Axis axis;
    public System.Func<Sticker> capture;
    public System.Action<Sticker> preview;
    public System.Action release;
    public Color activeColor;

    int? pointer;
    Sticker layer;
    Vector2 origin, initial, direction, home;
    GridGraphic knob;
    BoothGraphic arrow;
    Color idleColor;
    float unit;

    public void OnInitializePotentialDrag(PointerEventData e)=>e.useDragThreshold=false;

    public void OnPointerDown(PointerEventData e)
    {
        if(pointer.HasValue || e.button!=PointerEventData.InputButton.Left)return;
        layer=capture();
        if(layer==null)return;
        pointer=e.pointerId;
        origin=e.position;
        initial=layer.Dimensions;
        unit=Mathf.Max(1f,Screen.height*.135f);
        knob=GetComponent<GridGraphic>();
        arrow=GetComponentInChildren<BoothGraphic>();
        idleColor=arrow.color;
        arrow.color=activeColor;
        home=knob.rectTransform.anchoredPosition;
        direction=axis==Axis.Width?Vector2.right:axis==Axis.Height?Vector2.down:new Vector2(1,-1).normalized;
    }

    public void OnDrag(PointerEventData e)
    {
        if(e.pointerId!=pointer)return;
        float travel=Vector2.Dot(e.position-origin,direction)/unit;
        var size=((RectTransform)transform.parent).rect.size;
        knob.rectTransform.anchoredPosition=home+
            Vector2.Scale(direction,size)*(.10f*Mathf.Clamp(travel*2,-1,1));
        float factor=Mathf.Pow(2,Mathf.Clamp(travel,-12,12));
        var next=initial;
        if(axis==Axis.Both)
        {
            // Stop both axes together at a limit so a long, thin stripe keeps its aspect.
            float min=Sticker.MinAxis/Mathf.Min(initial.x,initial.y);
            float max=Sticker.MaxAxis/Mathf.Max(initial.x,initial.y);
            next*=Mathf.Clamp(factor,min,max);
        }
        else
        {
            int i=(int)axis;
            next[i]=Mathf.Clamp(initial[i]*factor,Sticker.MinAxis,Sticker.MaxAxis);
        }
        if(next==layer.Dimensions)return;
        layer.scale=1;
        layer.scaleX=next.x;
        layer.scaleY=next.y;
        preview(layer);
    }

    public void OnPointerUp(PointerEventData e){if(e.pointerId==pointer)Release();}
    void OnDisable()=>Release();
    void OnApplicationFocus(bool focus){if(!focus)Release();}
    public void Release()
    {
        if(!pointer.HasValue)return;
        pointer=null;
        layer=null;
        if(knob)
        {
            knob.rectTransform.anchoredPosition=home;
            if(arrow)arrow.color=idleColor;
        }
        release();
    }
}
