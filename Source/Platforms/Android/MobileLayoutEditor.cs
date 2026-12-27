using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class MobileLayoutEditor:MonoBehaviour
{
    private GameMenu menu;
    private MobileControls controls;
    private MobileButtonLayout selected;
    private Slider slider;
    private Text caption;
    private bool preview;
    private RectTransform hud;

    private int layer=-1;
    private Text mode;
    void SwitchLayer()
    {
        layer=(layer+1)%3;
        MobileControls.PreviewHud=layer==0;
        foreach(var item in hud.GetComponentsInChildren<MobileButtonLayout>(true))
        {
            bool start=item.Id=="HUD.lights" || item.Id=="HUD.grid";
            bool shared=item.Id=="HUD.route" || item.Id=="HUD.laps";
            item.gameObject.SetActive(layer!=2 && (shared || start==(layer==1)));
        }
        mode.text=layer==0?HudLayout.T("К СТАРТУ","START GRID"):
                  layer==1?HudLayout.T("К КНОПКАМ","EDIT BUTTONS"):HudLayout.T("К HUD","EDIT HUD");
        selected=null;slider.interactable=false;
        caption.text=layer==0?HudLayout.T("Выбери элемент HUD","Select a HUD element"):
                     layer==1?HudLayout.T("Выбери элемент стартовой решётки","Select a starting grid item"):HudLayout.T("Выбери кнопку на экране","Select a button");
    }
    void ResetLayout()
    {
        foreach(var item in controls.GetComponentsInChildren<MobileButtonLayout>(true))item.Restore();
        foreach(var item in hud.GetComponentsInChildren<MobileButtonLayout>(true))item.Restore();
        PlayerPrefs.Save();if(selected)Select(selected);
    }
    public static void Open(GameMenu menu)
    {
        if(FindAnyObjectByType<MobileLayoutEditor>())return;
        var editor=new GameObject("Button layout editor").AddComponent<MobileLayoutEditor>();editor.menu=menu;
    }
    IEnumerator Start()
    {
        MobileDriveInput.Reset();MobileControls.Editing=true;
        controls=FindAnyObjectByType<MobileControls>();preview=!controls;
        if(preview){controls=new GameObject("Layout preview controls").AddComponent<MobileControls>();controls.PreviewOnly=true;}
        menu.Hide();
        var canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
        var scaler=gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=1;
        gameObject.AddComponent<GraphicRaycaster>();
        hud=Rect("Editable HUD",transform,Vector2.one*.5f,Vector2.zero,Vector2.zero);
        HudLayout.SafeArea(hud);

        HudLayout.Preview(hud);
        var panel=Rect("Layout editor panel",transform,Vector2.one*.5f,Vector2.zero,new Vector2(820,220));
        panel.gameObject.AddComponent<Image>().color=new Color32(16,21,31,248);
        Label(panel,HudLayout.T("ПЕРЕТАЩИ ЭЛЕМЕНТ · ИЗМЕНИ РАЗМЕР","DRAG AN ITEM · RESIZE"),21,new Vector2(20,-15),new Vector2(620,35));
        caption=Label(panel,"Выбери кнопку на экране",18,new Vector2(20,-60),new Vector2(780,30));
        var rail=Rect("Button size",panel,new Vector2(0,1),new Vector2(25,-111),new Vector2(770,30));
        slider=rail.gameObject.AddComponent<Slider>();slider.minValue=.65f;slider.maxValue=1.65f;
        var bg=Rect("Size rail",rail,new Vector2(0,.5f),Vector2.zero,new Vector2(770,6));bg.gameObject.AddComponent<Image>().color=new Color32(64,87,108,255);
        var handle=Rect("Size handle",rail,new Vector2(0,.5f),Vector2.zero,new Vector2(28,34));handle.gameObject.AddComponent<Image>().color=new Color32(255,191,18,255);
        slider.handleRect=handle;slider.targetGraphic=handle.GetComponent<Image>();slider.interactable=false;
        slider.onValueChanged.AddListener(UiSounds.Slider);
        slider.onValueChanged.AddListener(v=>{if(selected){selected.SetScale(v);UpdateCaption();}});
        Button(panel,"layout-reset","СБРОСИТЬ",new Vector2(20,-162),ResetLayout);
        mode=Button(panel,"layout-mode","HUD",new Vector2(290,-162),SwitchLayer);
        var move=Button(panel,"layout-move",HudLayout.T("СДВИНУТЬ","MOVE PANEL"),new Vector2(635,-10),()=>{
            panel.anchoredPosition=panel.anchoredPosition.y==0?new Vector2(0,320):Vector2.zero;
        });
        ((RectTransform)move.transform.parent).sizeDelta=move.rectTransform.sizeDelta=new Vector2(165,46);
        SwitchLayer();
        Button(panel,"layout-save","ГОТОВО",new Vector2(560,-162),Close);
        yield return null;
        foreach(var button in controls.GetComponentsInChildren<Button>(true))button.interactable=false;
    }
    public void Select(MobileButtonLayout item){selected=item;slider.interactable=true;slider.SetValueWithoutNotify(item.Scale);UpdateCaption();}
    void UpdateCaption(){caption.text=Name(selected.Id.Replace("HUD.",""))+"  /  РАЗМЕР "+Mathf.RoundToInt(selected.Scale*100)+"%";}
    static string Name(string id)=>id switch{"lights"=>HudLayout.T("СВЕТОФОР","START LIGHTS"),"grid"=>HudLayout.T("СТАРТОВАЯ ПОЗИЦИЯ","GRID POSITION"),"route"=>HudLayout.T("МИНИКАРТА","MINIMAP"),"speed"=>HudLayout.T("ПРИБОРЫ","INSTRUMENTS"),"times"=>HudLayout.T("ВРЕМЯ КРУГА","LAP TIME"),"condition"=>HudLayout.T("СОСТОЯНИЕ МАШИНЫ","CAR STATUS"),"laps"=>HudLayout.T("ПОЗИЦИЯ И КРУГИ","POSITION AND LAPS"),"events"=>HudLayout.T("УВЕДОМЛЕНИЯ","NOTIFICATIONS"),"Accelerator"=>"ГАЗ","Brake"=>"ТОРМОЗ","Handbrake"=>"РУЧНИК","Steering wheel"=>"РУЛЬ","Steer left"=>"РУЛЬ ВЛЕВО","Steer right"=>"РУЛЬ ВПРАВО","Clutch"=>"СЦЕПЛЕНИЕ","Gear up"=>"ПЕРЕДАЧА +","Gear down"=>"ПЕРЕДАЧА −","Camera"=>"КАМЕРА","Transmission"=>"КОРОБКА","Pause"=>"ПАУЗА","Settings"=>"НАСТРОЙКИ",_=>"СТАРТ"};
    public void Close()
    {
        if(controls)foreach(var item in controls.GetComponentsInChildren<MobileButtonLayout>(true))item.Save();
        if(hud)foreach(var item in hud.GetComponentsInChildren<MobileButtonLayout>(true))item.Save();
        foreach(var item in FindObjectsByType<MobileButtonLayout>(FindObjectsInactive.Include))
            if(item.Id.StartsWith("HUD.") && !item.transform.IsChildOf(hud))item.Reload();
        MobileControls.Editing=false;MobileDriveInput.Reset();
        if(controls){if(preview)Destroy(controls.gameObject);else foreach(var button in controls.GetComponentsInChildren<Button>(true))button.interactable=true;}
        menu.ShowSettings();Destroy(gameObject);
    }
    void OnDestroy(){MobileControls.Editing=false;MobileDriveInput.Reset();}
    void Update(){if(hud)HudLayout.SafeArea(hud);if(Input.GetKeyDown(KeyCode.Escape))Close();}
    RectTransform Rect(string name,Transform parent,Vector2 anchor,Vector2 pos,Vector2 size)
    {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=r.pivot=anchor;r.anchoredPosition=pos;r.sizeDelta=size;return r;}
    Text Label(Transform parent,string text,int size,Vector2 pos,Vector2 bounds)
    {var r=Rect("Label",parent,new Vector2(0,1),pos,bounds);var t=r.gameObject.AddComponent<Text>();t.font=Resources.Load<Font>("ExoSemi")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.text=text;t.fontSize=size;t.color=Color.white;t.raycastTarget=false;return t;}
    Text Button(Transform parent,string name,string text,Vector2 pos,UnityEngine.Events.UnityAction action)
    {var r=Rect(name,parent,new Vector2(0,1),pos,new Vector2(240,45));r.gameObject.AddComponent<Image>().color=new Color32(49,62,81,255);r.gameObject.AddComponent<Button>().onClick.AddListener(action);var label=Label(r,text,18,Vector2.zero,new Vector2(240,45));label.alignment=TextAnchor.MiddleCenter;return label;}
}

