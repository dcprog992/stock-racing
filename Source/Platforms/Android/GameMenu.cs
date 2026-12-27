using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[DefaultExecutionOrder(-200)]
public sealed partial class GameMenu : MonoBehaviour
{
    static int escapeFrame=-1;
    public static bool EscapeHandled=>escapeFrame==Time.frameCount;
    public string Page {get;private set;}="home";
    const string TrainingKey="StockRacing.LastTraining",LapsKey="StockRacing.LastLaps";
    GameObject overlay;RectTransform safe,page;Image backdrop;Font font;
    SpeedwayRace race;MenuShowroom showroom;bool training;int laps, rivals;
    const string RivalsKey = "StockRacing.LastRivals";
    Text loadingText;RectTransform loadingFill;
    static readonly Color White=new Color32(242,243,240,255),Muted=new Color32(171,177,181,255),Accent=new Color32(255,184,0,255),Dark=new Color32(14,17,21,255);
    IEnumerator Start()
    {
        PlayerWallet.Initialize();
        gameObject.AddComponent<FpsReadout>();
        font=Resources.Load<Font>("ExoSemi");race=FindAnyObjectByType<SpeedwayRace>();
        training=PlayerPrefs.GetInt(TrainingKey,0)!=0;laps=Mathf.Clamp(PlayerPrefs.GetInt(LapsKey,1),1,GameFlow.MaxLaps);
        rivals=Mathf.Clamp(PlayerPrefs.GetInt(RivalsKey,GameFlow.DefaultRivals),1,GameFlow.MaxRivals);
        var canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=60;
        var scaler=gameObject.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=1;
        gameObject.AddComponent<GraphicRaycaster>();
        overlay=Rect(transform,"Menu",0,0,1,1).gameObject;backdrop=overlay.AddComponent<Image>();backdrop.raycastTarget=true;
        safe=Rect(overlay.transform,"Safe area",0,0,1,1);page=Rect(safe,"Page",.035f,.04f,.965f,.96f);
        if(!race)showroom=gameObject.AddComponent<MenuShowroom>();
        yield return null;
        if(race && race.GameplayVisible)Hide();else if(race)ShowRace();
        else if(GameFlow.OpenRepairs){GameFlow.OpenRepairs=false;ShowGarage();SetBoothTab(6);}
        else ShowHome();
    }
    void Update()
    {
        if(waitLabel && showroom) waitLabel.enabled=showroom.Loading;
        if(safe && Screen.width>0 && Screen.height>0)
        {var area=Screen.safeArea;safe.anchorMin=new Vector2(area.xMin/Screen.width,area.yMin/Screen.height);safe.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);}
        if(Input.GetKeyDown(KeyCode.Escape) && overlay && overlay.activeSelf && !GameFlow.Loading && !MobileControls.Editing)
        {escapeFrame=Time.frameCount;Back();}
    }
    void Begin(string name,string title="")
    {
        CloseRankPopup();
        PlayerPrefs.Save();Page=name;overlay.SetActive(true);loadingText=null;loadingFill=null;
        for(int i=page.childCount-1;i>=0;i--){var child=page.GetChild(i).gameObject;child.SetActive(false);if(Application.isPlaying)Destroy(child);else DestroyImmediate(child);}
        bool booth=name=="garage";
        page.anchorMin=booth?Vector2.zero:new Vector2(.035f,.04f);
        page.anchorMax=Vector2.one-page.anchorMin;
        bool studio=name=="home" || name=="garage";
        backdrop.color=studio && showroom?new Color(0,0,0,.06f):new Color(.035f,.045f,.055f,.96f);
        if(showroom){showroom.Visible=studio;if(studio)showroom.Focus(name=="garage");}
        if(title.Length>0){TextAt(page,title,44,0,.85f,.7f,1);ButtonAt(page,"НАЗАД",.8f,.86f,1,1,Back);}
    }
    void Back(){if(CloseRankPopup())return;if(Page=="about")ShowSettings();else if(Page=="garage")CancelBooth();else if(Page=="records" || Page=="circuit" || Page=="quit")ShowHome();else if(Page=="home" && !race)ConfirmQuit();else if(Page=="controls")ShowDrivingSettings();else if(race){if(Page=="race")race.ResumeRace();else ShowRace();}else ShowHome();}
    public void Hide(){if(overlay && overlay.activeSelf){overlay.SetActive(false);MobileDriveInput.Reset();}if(showroom)showroom.Visible=false;}
    public void ShowSetup()=>ShowHome();
    void SaveChoices(){PlayerPrefs.SetInt(TrainingKey,training?1:0);PlayerPrefs.SetInt(LapsKey,laps);PlayerPrefs.SetInt(RivalsKey,rivals);PlayerPrefs.Save();}
    void StartRace()
    {
        if(GameFlow.Loading)return;
        if(!training && GarageRepairs.Read(DriverGarage.Selected).Critical!=0)
        {
            ShowGarage();
            SetBoothTab(6);
            return;
        }
        SaveChoices();MobileDriveInput.Reset();GameFlow.Play(training,laps,this,rivals);
    }
    public void ShowSettings()=>ShowSettingsTab(-1);
    public void ShowDrivingSettings()=>ShowSettingsTab(0);
    void ShowSettingsTab(int tab)
    {
        Begin("settings");
        Shape(page,GridGraphic.Symbol.Stripes,Gold,.006f,.889f,.066f,.971f);
        Type(page,"НАСТРОЙКИ",48,.079f,.858f,.59f,.996f,White,true,TMPro.TextAlignmentOptions.Left).fontStyle=TMPro.FontStyles.Italic;
        var back=Hit("НАЗАД",page,.825f,.872f,1,.983f,Back);
        back.outline=Gold;
        Shape(back.transform,GridGraphic.Symbol.Left,Gold,.064f,.296f,.196f,.704f);
        Type(back.transform,"НАЗАД",30,.2f,.07f,.94f,.93f,White,true);
        Shape(page,GridGraphic.Symbol.Card,Edge,0,.842f,1,.844f);
        var about=Hit("About",page,.627f,.872f,.808f,.983f,ShowAbout);
        Type(about.transform,L10n.English?"ABOUT":"ОБ ИГРЕ",28,.04f,.07f,.96f,.93f,White,true);
        var host=Rect(page,"Tabbed settings",0,0,1,.82f);
        host.gameObject.AddComponent<TabbedSettings>().Initialize(this,tab);
    }
    public void ShowControls()
    {
        Begin("controls","УПРАВЛЕНИЕ");
        #if UNITY_ANDROID
        string steering = DrivingSettings.Mode == 2 ? HudLayout.T("НАКЛОНЯЙ ТЕЛЕФОН","TILT YOUR PHONE")
            : !DrivingSettings.TouchWheel ? HudLayout.T("УДЕРЖИВАЙ СТРЕЛКИ","HOLD THE ARROWS")
            : DrivingSettings.AnalogWheel ? HudLayout.T("ВЕДИ ПАЛЕЦ ПО РУЛЮ ВЛЕВО И ВПРАВО","SLIDE LEFT OR RIGHT ON THE WHEEL")
            : HudLayout.T("ВРАЩАЙ РУЛЬ ПАЛЬЦЕМ","ROTATE THE WHEEL");
        string pedal(bool analog) => analog ? HudLayout.T("ВЕДИ ВВЕРХ","SLIDE UP") : HudLayout.T("УДЕРЖИВАЙ","HOLD");
        TextAt(page,steering+"\n"+HudLayout.T("ГАЗ","THROTTLE")+" — "+pedal(DrivingSettings.AnalogGas)
            +"\n"+HudLayout.T("ТОРМОЗ","BRAKE")+" — "+pedal(DrivingSettings.AnalogBrake),27,0,.19f,.52f,.79f);
        TextAt(page,HudLayout.T("ГАЗ + РУЧНИК — ЛАУНЧ\nСТАРТ — У ЛИНИИ\nA / M — КОРОБКА\n+ / − — ПЕРЕДАЧИ",
            "THROTTLE + HANDBRAKE — LAUNCH\nSTART — AT THE LINE\nA / M — GEARBOX\n+ / − — SHIFT"),27,.54f,.19f,1,.79f);
        #else
        TextAt(page,"W / ↑   ГАЗ\nS / ↓   ТОРМОЗ\nA D / ← →   РУЛЬ\nПРОБЕЛ   РУЧНИК",28,0,.19f,.5f,.79f);
        TextAt(page,"Q / E   ПЕРЕДАЧИ\nSHIFT   СЦЕПЛЕНИЕ\nC   КАМЕРА     I   HUD\nENTER   СТАРТ     ESC   ПАУЗА",28,.52f,.19f,1,.79f);
        #endif
    }
    public void ShowRace()
    {
        if(!overlay)return;if(!race){ShowHome();return;}if(race.GameplayVisible){Hide();return;}if(race.IsReady){ShowHome();return;}
        Begin("race","ПАУЗА");
        ButtonAt(page,"ПРОДОЛЖИТЬ",.20f,.57f,.80f,.74f,()=>race.ResumeRace(),true);
        ButtonAt(page,race.NeedsRepair || race.Borrowed ? HudLayout.T("В РЕМОНТ","REPAIRS") : "ЗАНОВО",.20f,.35f,.48f,.51f,()=>race.RestartRace());
        ButtonAt(page,"НАСТРОЙКИ",.52f,.35f,.80f,.51f,ShowSettings);
        bool canRetire = race.CanRetire;
        if (canRetire)
            ButtonAt(page,HudLayout.T("СОЙТИ","RETIRE"),.20f,.13f,.48f,.29f,race.RetireFromPause);
        ButtonAt(page,"В МЕНЮ",canRetire ? .52f : .20f,.13f,.80f,.29f,()=>GameFlow.Home(this));
    }
    public void ShowLoading(float progress)
    {
        if(Page!="loading" || !loadingFill)
        {
            Begin("loading");TextAt(page,"ЗАГРУЗКА",40,.2f,.52f,.8f,.70f);
            loadingText=TextAt(page,"0%",26,.2f,.35f,.8f,.48f,Muted);
            var rail=Rect(page,"Progress",.2f,.28f,.8f,.29f);var image=rail.gameObject.AddComponent<Image>();image.color=new Color(.2f,.22f,.25f);image.raycastTarget=false;
            loadingFill=Rect(rail,"Fill",0,0,0,1);var fill=loadingFill.gameObject.AddComponent<Image>();fill.color=Accent;fill.raycastTarget=false;
        }
        loadingFill.anchorMax=new Vector2(Mathf.Clamp01(progress),1);loadingText.text=Mathf.RoundToInt(progress*100)+"%";
    }
    void Segments(string id,string[] labels,int selected,Action<int> choose,float x0,float y0,float x1,float y1)
    {float width=(x1-x0)/labels.Length;for(int i=0;i<labels.Length;i++){int index=i;var button=ButtonAt(page,labels[i],x0+i*width,y0,x0+(i+1)*width-.008f,y1,()=>choose(index),false);button.name=id+"-"+i;
        if(i==selected){button.GetComponent<Image>().color=new Color(.17f,.18f,.20f,.95f);var line=Rect(button.transform,"Selected",0,0,1,.04f).gameObject.AddComponent<Image>();line.color=Accent;line.raycastTarget=false;}}}
    Button ButtonAt(Transform parent,string caption,float x0,float y0,float x1,float y1,UnityAction action,bool primary=false,bool enabled=true)
    {
        var r=Rect(parent,caption,x0,y0,x1,y1);var image=r.gameObject.AddComponent<Image>();image.color=primary?Accent:new Color(.055f,.065f,.08f,.9f);
        StudioPanel.Style(image);
        var button=r.gameObject.AddComponent<Button>();button.targetGraphic=image;button.interactable=enabled;
        var t=TextAt(r,caption,28,.025f,.03f,.975f,.97f,primary?Dark:White,FontStyle.Bold);t.alignment=TextAnchor.MiddleCenter;
        r.gameObject.AddComponent<UiFeedback>();button.onClick.AddListener(UiSounds.Click);if(action!=null)button.onClick.AddListener(action);return button;
    }
    void SliderAt(float min,float max,float current,float x0,float y0,float x1,float y1,UnityAction<float> change)
    {
        var r=Rect(page,"Slider",x0,y0,x1,y1);r.gameObject.AddComponent<Image>().color=Color.clear;
        var slider=r.gameObject.AddComponent<Slider>();
        var rail=Rect(r,"Rail",.01f,.46f,.99f,.54f);rail.gameObject.AddComponent<Image>().color=Muted;
        var area=Rect(r,"Fill area",.01f,.46f,.99f,.54f);var fill=Rect(area,"Fill",0,0,1,1);fill.gameObject.AddComponent<Image>().color=Accent;
        var handles=Rect(r,"Handles",.01f,.15f,.99f,.85f);var handle=Rect(handles,"Handle",0,0,0,1);handle.sizeDelta=new Vector2(30,0);var image=handle.gameObject.AddComponent<Image>();image.color=White;
        slider.fillRect=fill;slider.handleRect=handle;slider.targetGraphic=image;slider.minValue=min;slider.maxValue=max;slider.value=current;
        slider.onValueChanged.AddListener(v=>{if(Application.isPlaying){UiSounds.Slider(v);change(v);}});
    }
    Text TextAt(Transform parent,string text,int size,float x0,float y0,float x1,float y1,Color? color=null,FontStyle style=FontStyle.Normal)
    {
        var r=Rect(parent,text,x0,y0,x1,y1);var t=r.gameObject.AddComponent<Text>();t.font=font;t.text=text;r.gameObject.AddComponent<LocalizedText>();t.fontSize=size;t.fontStyle=style;t.color=color??White;t.raycastTarget=false;t.alignment=TextAnchor.MiddleLeft;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;return t;
    }
    static RectTransform Rect(Transform parent,string name,float x0,float y0,float x1,float y1)
    {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=new Vector2(x0,y0);r.anchorMax=new Vector2(x1,y1);r.offsetMin=r.offsetMax=Vector2.zero;return r;}
}


