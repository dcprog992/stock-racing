using System;
using UnityEngine;
using TMPro;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class TabbedSettings:MonoBehaviour
{
    static int selected;readonly float[] scrollPositions={1,1,1,1,1};
    GameMenu menu;RectTransform sidebar,content;ScrollRect scroll;Font font;
    static readonly Color Ink=new Color32(33,34,38,245),TextColor=new Color(.94f,.95f,.95f),Muted=new Color(.60f,.66f,.70f),Accent=new Color32(255,184,0,255);
    static readonly string[] Tabs={"УПРАВЛЕНИЕ","ГРАФИКА","КАМЕРА","ИНТЕРФЕЙС","ЗВУК И СИСТЕМА"};
    public int ActiveTab=>selected;
    public void Initialize(GameMenu owner,int tab=-1)
    {
        menu=owner;font=Resources.Load<Font>("ExoSemi");if(tab>=0)selected=Mathf.Clamp(tab,0,4);
        sidebar=Rect(transform,"Categories",0,0,.235f,1);
        var host=Rect(transform,"Settings scroll",.27f,0,1,1);scroll=host.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;scroll.decelerationRate=.1f;
        var viewport=Rect(host,"Viewport",0,0,1,1);viewport.offsetMax = new Vector2(-22, 0);
        viewport.gameObject.AddComponent<Image>().color=Color.clear;viewport.gameObject.AddComponent<RectMask2D>();scroll.viewport=viewport;
        content=Rect(viewport,"Rows",0,1,1,1);content.pivot=new Vector2(.5f,1);var layout=content.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=2;layout.padding=new RectOffset(0,2,0,8);layout.childControlHeight=true;layout.childForceExpandHeight=false;layout.childControlWidth=layout.childForceExpandWidth=true;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;scroll.content=content;
        var rail=Rect(host,"Scroll rail",1,0,1,1);
        rail.offsetMin = new Vector2(-8, 0);
        rail.gameObject.AddComponent<Image>().color=new Color(1,1,1,.05f);var bar=rail.gameObject.AddComponent<Scrollbar>();bar.direction=Scrollbar.Direction.BottomToTop;var thumb=Rect(rail,"Scroll thumb",0,0,1,1);var thumbImage=thumb.gameObject.AddComponent<Image>();thumbImage.color=new Color32(255,184,0,207);bar.handleRect=thumb;bar.targetGraphic=thumbImage;scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
        OpenTab(selected);
    }
    public void OpenTab(int tab)
    {
        if (scroll && content && content.childCount > 0)
        {
            scrollPositions[selected] = Mathf.Clamp01(scroll.verticalNormalizedPosition);
            scroll.StopMovement();
        }
        PlayerPrefs.Save();selected=Mathf.Clamp(tab,0,4);Clear(sidebar);Clear(content);
        for(int i=0;i<Tabs.Length;i++)
        {
            int index=i;float top=1-i*.156f;
            var b=Button(sidebar,Tabs[i],0,top-.134f,1,top,()=>OpenTab(index),i==selected);
            var label=b.GetComponentInChildren<TextMeshProUGUI>();
            label.fontSizeMax=26;label.alignment=TextAlignmentOptions.Left;
            label.rectTransform.anchorMin=new Vector2(.093f,.035f);
            if(i==selected)label.color=Accent;
        }
        switch(selected){case 0:Controls();break;case 1:Graphics();break;case 2:Camera();break;case 3:Hud();break;default:Audio();break;}
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(content);
        scroll.verticalNormalizedPosition = content.rect.height > scroll.viewport.rect.height ? scrollPositions[selected] : 1f;
    }
    void Refresh()=>OpenTab(selected);
    static string T(string ru, string en) => HudLayout.T(ru, en);

    void Controls()
    {
#if UNITY_ANDROID || UNITY_EDITOR
        Choices(T("УПРАВЛЕНИЕ", "STEERING"), new[]{"СТРЕЛКИ","РУЛЬ","НАКЛОН"}, DrivingSettings.Mode,
            i => { DrivingSettings.SetMode(i); Refresh(); });
        if (DrivingSettings.TouchWheel)
        {
            var styles = new[]{ T("ВРАЩЕНИЕ","ROTATE"), T("АНАЛОГ","SLIDE") };
            Choices(T("ЖЕСТ НА РУЛЕ","WHEEL GESTURE"), styles, DrivingSettings.AnalogWheel ? 1 : 0,
                i => { DrivingSettings.SetAnalogWheel(i == 1); Refresh(); });
            if (DrivingSettings.AnalogWheel)
            {
                Range(T("ЧУВСТВИТЕЛЬНОСТЬ СДВИГА","SLIDE SENSITIVITY"), 0, 1,
                    DrivingSettings.SlideSensitivity, Percent, DrivingSettings.SetSlideSensitivity);
                Hint(T("Веди палец по рулю влево или вправо", "Slide left or right on the wheel"));
            }
            else
            {
                Range(T("ЧУВСТВИТЕЛЬНОСТЬ РУЛЯ","WHEEL SENSITIVITY"), .5f, 2,
                    DrivingSettings.Sensitivity, Percent, DrivingSettings.SetSensitivity);
                Range(T("СКОРОСТЬ РУЛЯ","STEERING SPEED"), .65f, 1.5f,
                    DrivingSettings.TurnRate, Percent, DrivingSettings.SetTurnRate);
            }
        }
        else if (DrivingSettings.Mode == 2)
        {
            Range(T("ЧУВСТВИТЕЛЬНОСТЬ НАКЛОНА","TILT SENSITIVITY"), .5f, 2,
                PlayerPrefs.GetFloat("StockRacing.TiltSensitivity", 1), Percent,
                v => PlayerPrefs.SetFloat("StockRacing.TiltSensitivity",v));
            Range("МЁРТВАЯ ЗОНА", 0, .15f, PresentationSettings.TiltDeadzone, Percent,
                v => PresentationSettings.Set("TiltDeadzone",v));
            ActionRow("КАЛИБРОВКА", "СБРОС", () => {
                foreach (var tilt in FindObjectsByType<TiltSteering>()) tilt.Recenter();
            });
        }
        var pedals = new[]{T("КНОПКА","BUTTON"), T("АНАЛОГ","ANALOG")};
        Choices("ГАЗ", pedals, DrivingSettings.AnalogGas ? 1 : 0,
            i => { DrivingSettings.SetAnalogGas(i == 1); Refresh(); });
        Choices("ТОРМОЗ", pedals, DrivingSettings.AnalogBrake ? 1 : 0,
            i => { DrivingSettings.SetAnalogBrake(i == 1); Refresh(); });
        if (DrivingSettings.AnalogGas || DrivingSettings.AnalogBrake)
            Hint(T("Веди палец вверх по педали, чтобы нажать сильнее", "Slide up on a pedal to increase pressure"));
#endif
        var aids = Row("ПОМОЩНИКИ");
        for (int i = 0; i < 3; i++)
        {
            var aid = (DrivingSettings.Aid)i;
            bool on = DrivingSettings.Enabled(aid);
            float x = .46f + i * .176f;
            var button = Button(aids, aid.ToString(), x, .13f, x + .167f, .87f,
                () => { DrivingSettings.SetAid(aid, !on); Refresh(); }, on);
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.text = aid + "  <size=70%>" + L10n.T(on ? "ВКЛ" : "ВЫКЛ") + "</size>";
        }
        Toggle("ПОМОЩЬ В ДРАФТЕ",ArcadeHandling.WakeAssist,v=>ArcadeHandling.WakeAssist=v);
#if UNITY_ANDROID || UNITY_EDITOR
        Button(sidebar, "РАСКЛАДКА", 0, .105f, 1, .2f, () => MobileLayoutEditor.Open(menu));
#endif
        Button(sidebar, T("КАК ИГРАТЬ","HOW TO PLAY"), 0, 0, 1, .095f, menu.ShowControls);
    }

    void Hint(string text)
    {
        var line = Rect(content, "Gesture hint", 0, 0, 1, 1);
        line.gameObject.AddComponent<LayoutElement>().preferredHeight = 42;
        Label(line, text, 21, .02f, .1f, 1, 1, new Color32(237,193,89,255));
    }

    void Graphics()
    {
        Choices("КАЧЕСТВО",new[]{"МИНИМУМ","СРЕДНЯЯ","УЛЬТРА"},GameGraphics.Level,i=>{GameGraphics.Set(i);Refresh();});
        Range("МАСШТАБ РЕНДЕРА",.5f,1,PresentationSettings.RenderScale,Percent,v=>PresentationSettings.Set("RenderScale",v));
        Range("ДАЛЬНОСТЬ",600,2400,PresentationSettings.DrawDistance,v=>Mathf.RoundToInt(v)+" "+L10n.T("М"),v=>{PresentationSettings.Set("DrawDistance",v);if(UnityEngine.Camera.main && UnityEngine.Camera.main.GetComponent<CameraFollow>())UnityEngine.Camera.main.farClipPlane=v;});
        Toggle("ДЫМ И ЧАСТИЦЫ",PresentationSettings.Particles,v=>PresentationSettings.Set("Particles",v));
        Range(T("ЛИМИТ FPS","FPS LIMIT"),1,4,GameGraphics.FrameLimit/30,
            step=>(Mathf.RoundToInt(step)*30).ToString(),GameGraphics.SetFrameLimit,true);
        Toggle(T("СЧЁТЧИК FPS","FPS COUNTER"),GameGraphics.ShowFps,GameGraphics.SetCounter);
    }
    void Camera()
    {
        Choices("ВИД ПО УМОЛЧАНИЮ",new[]{"ФИКС.","ДИНАМИКА","КАБИНА","КАПОТ"},(int)PresentationSettings.DefaultCamera,i=>{PresentationSettings.SetCamera(i);Refresh();});
        Range("ДВИЖЕНИЕ КАМЕРЫ",0,1.5f,PresentationSettings.CameraMotion,Percent,v=>PresentationSettings.Set("CameraMotion",v));
        Toggle("ИНДИКАТОР ДРАФТА",DraftSurfaceIndicator.Enabled,v=>PlayerPrefs.SetInt("StockRacing.DraftIndicator",v?1:0));
    }
    void Hud()
    {
        ActionRow(L10n.English?"HUD AND BUTTONS":"HUD И КНОПКИ","РАСКЛАДКА",()=>MobileLayoutEditor.Open(menu));
        Toggle("МИНИКАРТА",PresentationSettings.Minimap,v=>PresentationSettings.Set("Minimap",v));
        if (PresentationSettings.Minimap)
        {
            Choices("ФОРМА КАРТЫ",new[]{"КРУГ","КВАДРАТ"},PresentationSettings.RoundMap?0:1,i=>{PresentationSettings.Set("RoundMap",i==0);Refresh();});
            Choices("МАСШТАБ КАРТЫ",new[]{"БЛИЗКО","ОБЫЧНЫЙ","ДАЛЕКО"},PresentationSettings.MapZoom,i=>{PresentationSettings.Set("MapZoom",i);Refresh();});
        }
        Choices("СКОРОСТЬ",new[]{"КМ/Ч","MPH"},SpeedUnits.Miles?1:0,i=>{SpeedUnits.SetMiles(i==1);Refresh();});
    }
    void Audio()
    {
        Range("ОБЩАЯ",0,1,GameAudio.Volume,Percent,GameAudio.Set);
        Range("ДВИГАТЕЛЬ",0,1,PresentationSettings.EngineVolume,Percent,v=>PresentationSettings.Set("EngineVolume",v));
        Range("КОРОБКА ПЕРЕДАЧ",0,1,PresentationSettings.GearboxVolume,Percent,v=>PresentationSettings.Set("GearboxVolume",v));
        Range("ШИНЫ",0,1,PresentationSettings.TireVolume,Percent,v=>PresentationSettings.Set("TireVolume",v));
        Range("МУЗЫКА",0,1,RaceAmbience.MusicLevel,Percent,RaceAmbience.SetMusic);
        Range("ОКРУЖЕНИЕ",0,1,PresentationSettings.AmbienceVolume,Percent,v=>PresentationSettings.Set("AmbienceVolume",v));
        Toggle("ВИБРАЦИЯ",PlayerPrefs.GetInt("StockRacing.Haptics",1)!=0,v=>PlayerPrefs.SetInt("StockRacing.Haptics",v?1:0));
        Choices("ЯЗЫК",new[]{"RU","EN"},L10n.English?1:0,i=>{L10n.SetEnglish(i==1);Refresh();});
    }
    RectTransform Row(string caption)
    {
        var r = Rect(content, caption, 0, 0, 1, 1);
        r.gameObject.AddComponent<LayoutElement>().preferredHeight = 87;
        var line = Rect(r, "Divider", .02f, 0, .98f, 0);
        line.sizeDelta = new Vector2(0, 1.5f);
        var border = line.gameObject.AddComponent<Image>();
        border.color = new Color(1f,1f,1f,.12f);
        border.raycastTarget = false;
        Label(r,caption,24,.02f,0,.447f,1,TextColor);
        return r;
    }
    void Toggle(string label,bool value,Action<bool> set)
    {var row=Row(label);Button(row,value?"ВКЛ":"ВЫКЛ",.52f,.14f,.98f,.86f,()=>{set(!value);Refresh();},value);}
    void ActionRow(string label,string caption,UnityAction action){Button(Row(label),caption,.52f,.18f,.98f,.82f,action);}
    void Choices(string label,string[] options,int current,Action<int> change)
    {
        var row=Row(label);float w=.528f/options.Length;
        for(int i=0;i<options.Length;i++)
        {
            int index=i;
            var button=Button(row,options[i],.46f+i*w,.13f,.46f+(i+1)*w-.008f,.86f,()=>change(index),current==i);
            button.GetComponentInChildren<TextMeshProUGUI>().fontSizeMax=options.Length>3?21:23;
        }
    }
    void Range(string caption,float min,float max,float value,Func<float,string> format,UnityAction<float> set,bool wholeNumbers=false)
    {
        var row = Row(caption);
        var readout = Label(row,format(value),24,.887f,0,.98f,1,Accent);
        readout.alignment = TextAnchor.MiddleRight;
        var host = Rect(row,"Slider",.46f,.05f,.884f,.95f);
        host.gameObject.AddComponent<Image>().color = Color.clear;
        var slider = host.gameObject.AddComponent<Slider>();
        var strip = Rect(host,"Track",0,0,1,1);
        strip.offsetMin = new Vector2(14,0);
        strip.offsetMax = new Vector2(-14,0);
        var rail = Rect(strip,"Rail",0,.46f,1,.54f);
        rail.gameObject.AddComponent<Image>().color = new Color32(77,82,91,255);
        var fill = Rect(rail,"Fill",0,0,1,1);
        fill.gameObject.AddComponent<Image>().color = Accent;
        var handle = Rect(strip,"Handle",0,0,0,1);
        handle.sizeDelta = new Vector2(24,-32);
        var image = handle.gameObject.AddComponent<Image>();
        image.color = TextColor;
        slider.fillRect=fill;slider.handleRect=handle;slider.targetGraphic=image;
        slider.minValue=min;slider.maxValue=max;
        slider.wholeNumbers=wholeNumbers;
        slider.SetValueWithoutNotify(value);
        slider.onValueChanged.AddListener(v=>{set(v);readout.text=format(v);if(Application.isPlaying)UiSounds.Slider(v);});
        host.gameObject.AddComponent<SettingsSliderCommit>();
    }
    static string Percent(float value)=>Mathf.RoundToInt(value*100)+"%";
    Button Button(Transform parent,string caption,float x0,float y0,float x1,float y1,UnityAction action,bool active=false)
    {
        var card=menu.Hit(caption,parent,x0,y0,x1,y1,action,active?new Color32(88,58,4,236):Ink);
        card.upper=active?new Color32(39,31,16,243):new Color32(46,47,51,242);
        card.stroke=active?2.7f:1.55f;
        card.outline=active?Accent:new Color32(255,255,255,45);
        menu.Type(card.transform,caption,24,.035f,.04f,.965f,.96f,active?Accent:TextColor,true);
        return card.GetComponent<Button>();
    }
    Text Label(Transform parent,string caption,int size,float x0,float y0,float x1,float y1,Color color)
    {
        var r=Rect(parent,caption,x0,y0,x1,y1);var t=r.gameObject.AddComponent<Text>();t.font=font;t.fontSize=size;t.color=color;t.alignment=TextAnchor.MiddleLeft;t.raycastTarget=false;t.resizeTextForBestFit=true;t.resizeTextMinSize=14;t.resizeTextMaxSize=size;t.text=L10n.T(caption);r.gameObject.AddComponent<LocalizedText>();return t;
    }
    static RectTransform Rect(Transform parent,string name,float x0,float y0,float x1,float y1){var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=new Vector2(x0,y0);r.anchorMax=new Vector2(x1,y1);r.offsetMin=r.offsetMax=Vector2.zero;return r;}
    static void Clear(Transform parent){for(int i=parent.childCount-1;i>=0;i--){var go=parent.GetChild(i).gameObject;go.SetActive(false);if(Application.isPlaying)Destroy(go);else DestroyImmediate(go);}}
    void OnDisable()=>PlayerPrefs.Save();
}
public sealed class SettingsSliderCommit:MonoBehaviour,UnityEngine.EventSystems.IPointerUpHandler
{public void OnPointerUp(UnityEngine.EventSystems.PointerEventData data)=>PlayerPrefs.Save();void OnDisable()=>PlayerPrefs.Save();}
