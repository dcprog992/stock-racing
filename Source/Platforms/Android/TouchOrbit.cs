using UnityEngine;
using UnityEngine.EventSystems;
public sealed class TouchOrbit:MonoBehaviour
{
    int finger=-1;CameraFollow follow;
    public Vector2 Delta {get;private set;}
    public bool Held=>finger>=0;
    void Awake(){follow=GetComponent<CameraFollow>();}
    public static bool CanBegin(Vector2 normalized,bool overUi)=>!overUi && FeatureConfig.Shared.orbitZone.Contains(normalized);
    public void ResetLook(){finger=-1;Delta=Vector2.zero;}
    void Update()
    {
        Delta=Vector2.zero;
        if(!follow || follow.CurrentView!=CameraFollow.View.Dynamic || Time.timeScale==0){ResetLook();return;}
        bool found=false;
        for(int i=0;i<Input.touchCount;i++)
        {
            var touch=Input.GetTouch(i);
            if(finger<0 && touch.phase==TouchPhase.Began && CanBegin(new Vector2(touch.position.x/Screen.width,touch.position.y/Screen.height),EventSystem.current && EventSystem.current.IsPointerOverGameObject(touch.fingerId)))finger=touch.fingerId;
            if(touch.fingerId!=finger)continue;found=true;
            if(touch.phase==TouchPhase.Ended || touch.phase==TouchPhase.Canceled){ResetLook();return;}
            Delta=new Vector2(touch.deltaPosition.x/Screen.width,touch.deltaPosition.y/Screen.height);
        }
        if(!found)ResetLook();
    }
    void OnDisable()=>ResetLook();
}
