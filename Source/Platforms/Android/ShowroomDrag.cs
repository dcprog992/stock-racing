using UnityEngine;
using UnityEngine.EventSystems;

// Capture only the pointer that started in the unobstructed car viewport.
public sealed class ShowroomDrag : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler, IScrollHandler
{
    public MenuShowroom room;
    public System.Action<Vector2> movePrint,tapPrint;
    public System.Func<Vector2,bool> grabPrint;
    bool moved,printing,pinched;
    Vector2 down;
    int? pointer,second;
    Vector2 firstPos,secondPos;
    public void OnInitializePotentialDrag(PointerEventData e)=>e.useDragThreshold=false;
    public void OnPointerDown(PointerEventData e)
    {
        if(e.button!=PointerEventData.InputButton.Left || !room)return;
        if(!pointer.HasValue)
        {
            pointer=e.pointerId;
            down=firstPos=e.position;
            moved=printing=pinched=false;
            room.Grab();
        }
        else if(room.Garage && !second.HasValue && e.pointerId!=pointer)
        {
            pinched=true;
            printing=false;
            second=e.pointerId;
            secondPos=e.position;
            room.Grab();
        }
    }
    public void OnScroll(PointerEventData e){if(room)room.ZoomBy(Mathf.Exp(Mathf.Clamp(e.scrollDelta.y,-2f,2f)*.1f));}
    public void OnDrag(PointerEventData e)
    {
        if(!room || (e.pointerId!=pointer && e.pointerId!=second))return;
        float oldGap=Vector2.Distance(firstPos,secondPos);
        if(e.pointerId==pointer)firstPos=e.position;else secondPos=e.position;
        if(!second.HasValue)
        {
            if(pinched)return;
            Vector2 change=e.delta;
            if(tapPrint!=null && !moved)
            {
                change=firstPos-down;
                if(change.magnitude<Slop)return;
                moved=true;
                printing=grabPrint!=null && grabPrint(down);
            }
            if(printing)movePrint?.Invoke(firstPos);
            else room.OrbitBy(change/Mathf.Max(Screen.height,1));
        }
        else if(oldGap>3)
        {
            room.ZoomBy(Vector2.Distance(firstPos,secondPos)/oldGap);
            room.PanBy(e.delta*.5f);
        }
    }
    float Slop=>Mathf.Max(6,Screen.height*.012f);
    public void OnPointerUp(PointerEventData e)
    {
        if(e.pointerId==second){second=null;return;}
        if(e.pointerId!=pointer)return;
        if(second.HasValue){pointer=second;firstPos=secondPos;second=null;}
        else
        {
            bool tap=!pinched && !moved && Vector2.Distance(e.position,down)<Slop;
            Release();
            if(tap)tapPrint?.Invoke(e.position);
        }
    }
    void OnDisable()=>Release();
    void OnApplicationFocus(bool focus){if(!focus)Release();}
    void Release(){if(pointer.HasValue && room)room.Release();pointer=second=null;}
}
