using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;
using Mark=GridGraphic.Symbol;

// Shared layout for the race setup, track detail, personal records and paint booth.
public sealed partial class GameMenu
{
    static readonly Color Edge=new Color32(255,255,255,40), Silver=new Color32(211,214,220,255),
        Glass=new Color32(18,18,20,220),Key=new Color32(33,34,38,235),Gold=new Color32(255,184,0,255);
    TextMeshProUGUI modelLabel,waitLabel,conditionLabel;
    Image emblem;
    GridGraphic Shape(Transform p,Mark kind,Color tint,float x,float y,float a,float b)
    {
        var g=Rect(p,kind.ToString(),x,y,a,b).gameObject.AddComponent<GridGraphic>();
        g.raycastTarget=false;g.symbol=kind;g.color=tint;g.upper=tint;
        return g;
    }
    GridGraphic Panel(Transform p,float x,float y,float a,float b,Color? tint=null,float radius=21)
    {
        var g=Shape(p,Mark.Card,tint??Glass,x,y,a,b);
        g.radius=radius;g.outline=Edge;
        g.upper=Color.Lerp(g.color,new Color(1,1,1,g.color.a),.033f);
        return g;
    }
    internal TextMeshProUGUI Type(Transform p,string copy,float size,float x,float y,float a,float b,Color? tint=null,bool heavy=false,TextAlignmentOptions align=TextAlignmentOptions.Center)
    {
        var label=Rect(p,copy,x,y,a,b).gameObject.AddComponent<TextMeshProUGUI>();
        label.font=GridType.Face(heavy);label.color=tint??White;
        label.alignment=align;label.fontSize=size;
        label.enableAutoSizing=true;label.fontSizeMin=size*.56f;label.fontSizeMax=size;
        label.textWrappingMode=TextWrappingModes.NoWrap;
        label.raycastTarget=false;label.text=L10n.T(copy);
        return label;
    }
    internal GridGraphic Hit(string id,Transform p,float x,float y,float a,float b,UnityAction click,Color? tint=null)
    {
        var g=Panel(p,x,y,a,b,tint??Key,14);
        g.name=id;g.raycastTarget=true;
        var btn=g.gameObject.AddComponent<Button>();
        btn.targetGraphic=g;
        var colors=btn.colors;colors.pressedColor=new Color(.68f,.65f,.59f);colors.disabledColor=new Color(.6f,.6f,.6f,.55f);btn.colors=colors;
        g.gameObject.AddComponent<UiFeedback>();btn.onClick.AddListener(UiSounds.Click);
        btn.onClick.AddListener(click);
        return g;
    }
    GridGraphic Keycap(string id,Transform p,Mark icon,float x,float y,float a,float b,UnityAction click)
    {
        var button=Hit(id,p,x,y,a,b,click);
        button.outline=new Color(1,1,1,.05f);
        Shape(button.transform,icon,White,.20f,.2f,.80f,.8f);
        return button;
    }
    static Texture2D menuSymbols;
    void MenuSymbol(Transform parent,Mark mark,Color color,float x,float y,float a,float b)
    {
        if(!menuSymbols)menuSymbols=Resources.Load<Texture2D>("UI/MenuSymbols");
        if(!menuSymbols){Shape(parent,mark,color,x,y,a,b);return;}
        int index=mark==Mark.Drivers?3:mark==Mark.Cup?2:mark==Mark.Ghost?1:0;
        var slot=Rect(parent,"Menu "+mark,x,y,a,b);
        var image=Rect(slot,"Symbol",0,0,1,1).gameObject.AddComponent<RawImage>();
        image.texture=menuSymbols;
        // Inset away from adjacent mip levels. The group silhouette uses the entire cell.
        float inset=index==3?0f:1f/24f;
        image.uvRect=new UnityEngine.Rect((index+inset)*.25f,inset,(1-2*inset)*.25f,1-2*inset);
        image.color=color;
        image.raycastTarget=false;
        var fit=image.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio=1;
    }

    void Head(bool records=false)
    {
        var band=Panel(page,-.1f,.892f,1.1f,1.09f,new Color32(7,8,11,245),0);
        band.upper=new Color32(15,16,19,255);
        var logo=Rect(page,"Stock Racing",.002f,.91f,.183f,1.002f);
        RaceArt.Place(logo, RaceArt.Icon.Logo);
        void Tab(string title,Mark icon,float x,float a,bool active,UnityAction click)
        {
            var g=Hit("Tab "+title,page,x,.91f,a,1,click,active?new Color32(88,58,4,236):new Color32(13,14,16,100));
            g.upper=active?new Color32(26,23,16,225):new Color32(26,27,30,125);
            g.outline=active?Gold:new Color(1,1,1,.055f);
            g.stroke=active?2.8f:1.6f;
            float center=icon==Mark.Flag?.157f:.145f;
            float radius=icon==Mark.Flag?.116f:.091f;
            MenuSymbol(g.transform,icon,active?Gold:Silver,center-radius,.236f,center+radius,.764f);
            Type(g.transform,title,29,.26f,.09f,.95f,.91f,active?White:Silver);
        }
        Tab("ГОНКА",Mark.Flag,.191f,.301f,!records&&!training,()=>Mode(false));
        Tab("ПРИЗРАК",Mark.Ghost,.307f,.438f,!records&&training,()=>Mode(true));
        Tab("РЕКОРДЫ",Mark.Cup,.444f,.578f,records,ShowRecords);
        if (showroom)
        {
            BuildDriver();
            InlineFunds(Rect(page,"Driver funds",.773f,.914f,.885f,.996f));
        }
        var setup=Keycap("НАСТРОЙКИ",page,Mark.Gear,.892f,.91f,.941f,1,ShowSettings);
        var quit=Keycap("ВЫХОД",page,Mark.Exit,.95f,.91f,.999f,1,ConfirmQuit);
        setup.color=quit.color=new Color32(10,11,12,228);
        setup.outline=quit.outline=Edge;
        void Mode(bool ghost)
        {
            training=ghost;
            SaveChoices();ShowHome();
        }
    }
    void BuildDriver()
    {
        BuildRankButton();
        var field=Rect(page,"Driver",.631f,.911f,.768f,1);
        var bg=field.gameObject.AddComponent<Image>();bg.color=Color.clear;
        var label=TextAt(field,"",29,.012f,.06f,.955f,.94f);
        label.font=Resources.Load<Font>("ExoSemi");
        label.GetComponent<LocalizedText>().UserContent=true;label.supportRichText=false;
        label.alignment=TextAnchor.MiddleRight;
        // InputField trims the visible substring before Text can auto-fit a long nickname.
        label.resizeTextForBestFit=false;
        label.horizontalOverflow=HorizontalWrapMode.Overflow;
        void FitNick(string value)
        {
            var settings=label.GetGenerationSettings(Vector2.zero);
            settings.fontSize=29;
            float width=label.cachedTextGeneratorForLayout.GetPreferredWidth(value,settings)/label.pixelsPerUnit;
            // Leave room for per-glyph pixel rounding on low-resolution screens.
            float room=label.rectTransform.rect.width*.88f;
            label.fontSize=width>room && room>0 ? Mathf.Clamp(Mathf.FloorToInt(29*room/width),12,29) : 29;
        }
        var input=field.gameObject.AddComponent<InputField>();
        input.targetGraphic=bg;input.textComponent=label;input.characterLimit=14;
        input.onValidateInput=(text,index,c)=>char.IsLetterOrDigit(c)||" _-.".Contains(c.ToString())?c:(char)0;
        input.placeholder=Type(field,"НИКНЕЙМ",25,.012f,.06f,.955f,.94f,Muted,false,TextAlignmentOptions.Right);
        input.onValueChanged.AddListener(FitNick);
        input.text=DriverGarage.Nick;
        input.onEndEdit.AddListener(value=>{
            DriverGarage.Rename(value);
            input.SetTextWithoutNotify(DriverGarage.Nick);
            if(!showroom)return;
            showroom.ShowCar();UpdateModel();
        });
    }
    void Viewport()
    {
        var area=Rect(page,"Inspect car",.353f,.175f,1,.891f);
        area.gameObject.AddComponent<Image>().color=Color.clear;
        area.gameObject.AddComponent<ShowroomDrag>().room=showroom;
        waitLabel=Type(area,"ЗАГРУЗКА",25,.28f,.012f,.75f,.081f,Gold);
        waitLabel.enabled=showroom && showroom.Loading;
    }
    public void ShowHome()
    {
        if(!overlay)return;
        Begin("home");Head(false);Viewport();
        Track();
        var rows=Panel(page,.003f,.184f,.343f,.486f);
        Counter("КРУГИ",Mark.Lap,.394f,laps,GameFlow.MaxLaps,n=>laps=n);
        Line(.386f);
        if(!training)
        {
            Counter("СОПЕРНИКИ",Mark.Drivers,.295f,rivals,GameFlow.MaxRivals,n=>rivals=n);
            Line(.286f);
            Row("СЛОЖНОСТЬ",Mark.Bars,.195f);
            var difficulty=Type(page,RaceDifficulty.Name(RaceDifficulty.Current),24,.193f,.195f,.296f,.277f,White,true);
            void Change(int step)
            {
                RaceDifficulty.Set((RaceDifficulty.Level)(((int)RaceDifficulty.Current+step+4)%4));
                difficulty.text=L10n.T(RaceDifficulty.Name(RaceDifficulty.Current));
            }
            Keycap("Difficulty -",page,Mark.Left,.158f,.195f,.194f,.277f,()=>Change(-1));
            Keycap("Difficulty +",page,Mark.Right,.296f,.195f,.332f,.277f,()=>Change(1));
        }
        else
        {
            Shape(page,Mark.Ghost,Gold,.022f,.228f,.067f,.342f);
            Type(page,"ПРИЗРАК",30,.085f,.21f,.31f,.365f,White,true,TextAlignmentOptions.Left);
        }
        if (training) ActionBar("ПРИЗРАК",HudLayout.T("ТРЕНИРОВКА","PRACTICE"),Mark.Ghost,StartRace);
        else ActionBar("ГОНКА","НАЧАТЬ ГОНКУ",Mark.Flag,StartRace);
        CarBar();
    }
    void Track()
    {
        var panel=Panel(page,.003f,.515f,.343f,.846f);
        var p=panel.transform;
        Type(p,"ТРАССА",29,.053f,.74f,.85f,.995f,White,false,TextAlignmentOptions.Left);
        var track=Hit("Yoyleland",p,.011f,.023f,.989f,.746f,ShowCircuit,Color.white);
        TrackImage(track,GameFlow.RivetSelected);
        Shape(track.transform,Mark.Right,White,.893f,.065f,.969f,.405f);
    }
    void TrackImage(GridGraphic track,bool rivet)
    {
        track.picture=Resources.Load<Texture2D>(rivet?"RivetPreview":"YoylelandPreview");
        track.color=Color.white;track.upper=Color.white;
        var shade=Shape(track.transform,Mark.Card,new Color(0,0,0,.95f),0,0,1,1);
        shade.upper=new Color(.015f,.02f,.03f,.025f);
        Type(track.transform,rivet?"RIVET OVAL":TrackTitle,39,.047f,.076f,.876f,.419f,White,true,TextAlignmentOptions.Left).fontStyle=FontStyles.Italic;
    }
    void ShowCircuit()
    {
        Begin("circuit","ТРАССА");
        bool selected=GameFlow.RivetSelected;
        GridGraphic left=null,right=null;
        void Select(bool rivet)
        {
            selected=rivet;
            left.color=left.upper=rivet?Key:Gold;
            right.color=right.upper=rivet?Gold:Key;
            left.SetVerticesDirty();right.SetVerticesDirty();
        }
        GridGraphic Card(bool rivet,float x)
        {
            var frame=Hit(rivet?"Rivet":"Vela",page,x,.292f,x+.455f,.78f,()=>Select(rivet));
            var image=Panel(frame.transform,.007f,.012f,.993f,.988f);
            TrackImage(image,rivet);
            var tag=Panel(image.transform,.035f,.778f,rivet?.58f:.47f,.935f,new Color(.03f,.04f,.05f,.89f),6);
            string caption=rivet?(L10n.English?"SHORT OVAL  /  804 M":"КОРОТКИЙ ОВАЛ  /  804 М"):
                                 (L10n.English?"SPEEDWAY":"СКОРОСТНОЙ ОВАЛ");
            Type(tag.transform,caption,23,.02f,0,.98f,1,Gold,true);
            return frame;
        }
        left=Card(false,.032f);right=Card(true,.513f);Select(selected);
        var ok=Hit("Choose track",page,.35f,.078f,.65f,.205f,()=>{GameFlow.SelectTrack(selected);ShowHome();},Gold);
        Type(ok.transform,"ВЫБРАТЬ",32,.05f,0,.95f,1,Dark,true);
    }
    void ConfirmQuit()
    {
        Begin("quit");
        var box=Panel(page,.254f,.273f,.746f,.727f).transform;
        Type(box,"ВЫЙТИ ИЗ ИГРЫ?",40,.02f,.51f,.98f,.92f,White,true);
        var no=Hit("Cancel exit",box,.05f,.12f,.485f,.438f,ShowHome);
        var yes=Hit("Exit game",box,.515f,.12f,.95f,.438f,()=>{
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
            #else
            Application.Quit();
            #endif
        },Gold);
        Type(no.transform,"НАЗАД",30,0,0,1,1);
        Type(yes.transform,"ВЫХОД",30,0,0,1,1,Dark,true);
    }
    const string TrackTitle="VELA SPEEDWAY";
    const string TrackSource="https://sketchfab.com/3d-models/yoyleland-international-speedway-nascar-x-bfdi-c6aa0b11a789415b8fe7b2ac8a122db1";
    const string TrackLicense="https://creativecommons.org/licenses/by/4.0/";
    void ShowAbout()
    {
        Begin("about");
        bool en=L10n.English;
        Shape(page,Mark.Stripes,Gold,.006f,.889f,.066f,.971f);
        Type(page,en?"ABOUT":"ОБ ИГРЕ",48,.079f,.858f,.48f,.996f,White,true,TextAlignmentOptions.Left).fontStyle=FontStyles.Italic;
        Type(page,"STOCK RACING   /   "+Application.version,27,.5f,.872f,.8f,.983f,Silver,true,TextAlignmentOptions.Right);
        var back=Hit("НАЗАД",page,.825f,.872f,1,.983f,Back);
        back.outline=Gold;
        Shape(back.transform,Mark.Left,Gold,.064f,.296f,.196f,.704f);
        Type(back.transform,"НАЗАД",30,.2f,.07f,.94f,.93f,White,true);
        Shape(page,Mark.Card,Edge,0,.842f,1,.844f);
        var box=Panel(page,.052f,.079f,.948f,.78f).transform;
        void Row(string text,float pos,float size,Color tint,bool bold=false)
        {
            Type(box,text,size,.043f,pos,.957f,pos+.105f,tint,bold,TextAlignmentOptions.Left);
        }
        Row(TrackTitle,.827f,43,Gold,true);
        Row("Yoyleland International Speedway [NASCAR X BFDI]",.683f,33,White,true);
        Row((en?"Original 3D model by ":"Автор исходной 3D-модели — ")+"RedUnLuckyBlockOSC",.576f,29,White);
        Row("Creative Commons Attribution 4.0 International   (CC BY 4.0)",.47f,27,Silver);
        Row(en?"Adapted for Stock Racing with new signs, textures, materials and collision geometry."
              :"Для Stock Racing изменены вывески, текстуры, материалы и геометрия столкновений.",.32f,26,Silver);
        void Link(string id,string label,float left,float right,string url)
        {
            var key=Hit(id,box,left,.071f,right,.237f,()=>Application.OpenURL(url));
            key.outline=Gold;
            Type(key.transform,label,28,.04f,.05f,.89f,.95f,White,true);
            Shape(key.transform,Mark.Right,Gold,.895f,.32f,.951f,.68f);
        }
        Link("Track source",en?"MODEL ON SKETCHFAB":"МОДЕЛЬ НА SKETCHFAB",.043f,.49f,TrackSource);
        Link("Track license",en?"LICENSE CC BY 4.0":"ЛИЦЕНЗИЯ CC BY 4.0",.51f,.957f,TrackLicense);
    }
    void ShowRecords()
    {
        Begin("records");Head(true);
        Shape(page,Mark.Stripes,Gold,.036f,.774f,.089f,.844f);
        Type(page,"ЛИЧНЫЕ РЕКОРДЫ",43,.096f,.754f,.66f,.864f,White,true,TextAlignmentOptions.Left).fontStyle=FontStyles.Italic;
        Type(page,GameFlow.TrackName,29,.68f,.754f,.963f,.864f,Gold,true,TextAlignmentOptions.Right);
        var board=Panel(page,.031f,.098f,.969f,.748f,new Color32(18,19,23,252)).transform;
        Type(board,"КРУГИ",24,.014f,.899f,.15f,1,Silver,true);
        Shape(board,Mark.Flag,Gold,.298f,.923f,.325f,.98f);
        Type(board,"ГОНКА",26,.325f,.9f,.424f,1,White,true);
        Shape(board,Mark.Ghost,Gold,.697f,.922f,.724f,.98f);
        Type(board,"ПРИЗРАК",26,.725f,.9f,.848f,1,White,true);
        for(int count=1;count<=GameFlow.MaxLaps;count++)
        {
            int distance=count;
            float top=.895f-.087f*(count-1),bottom=top-.081f;
            Type(board,count.ToString("00"),28,.013f,bottom,.15f,top,count==laps?Gold:White,true);
            Cell(false,.155f,.562f);Cell(true,.572f,.985f);
            void Cell(bool ghost,float x,float edge)
            {
                double best=SpeedwayRace.RecordFor(distance,ghost);
                bool selected=distance==laps && ghost==training;
                var cell=Hit((ghost?"Ghost ":"Race ")+distance,board,x,bottom,edge,top,()=>{
                    training=ghost;laps=distance;SaveChoices();ShowHome();
                },selected?new Color32(72,51,13,255):new Color32(31,32,36,255));
                cell.radius=9;cell.outline=selected?Gold:Color.clear;
                var value=Type(cell.transform,best>0?SpeedwayRace.FormatTime(best):"—",29,.06f,0,.94f,1,best>0?White:Muted,best>0);
                value.name="Best time";
                Shape(cell.transform,Mark.Right,selected?Gold:Muted,.923f,.255f,.96f,.745f);
            }
        }
        Type(page,"ВЫБЕРИ ВРЕМЯ ИЛИ ПУСТУЮ ЯЧЕЙКУ, ЧТОБЫ НАСТРОИТЬ ЗАЕЗД",21,.034f,.003f,.792f,.09f,Silver,false,TextAlignmentOptions.Left);
        var back=Hit("НАЗАД",page,.834f,.005f,.969f,.085f,ShowHome);
        Type(back.transform,"НАЗАД",26,0,0,1,1,White,true);
    }
    void Line(float y)=>Shape(page,Mark.Card,Edge,.019f,y,.328f,y+.0016f);
    void Row(string caption,Mark mark,float y)
    {
        if(mark==Mark.Drivers)MenuSymbol(page,mark,Silver,.018f,y+.012f,.043f,y+.07f);
        else Shape(page,mark,Silver,.017f,y+.012f,.044f,y+.07f);
        Type(page,caption,25,.052f,y,.155f,y+.082f,Silver,false,TextAlignmentOptions.Left);
    }
    void Counter(string caption,Mark mark,float y,int value,int max,System.Action<int> assign)
    {
        Row(caption,mark,y);
        var number=Type(page,value.ToString(),34,.221f,y,.283f,y+.082f,White,true);
        Button minus=null,plus=null;minus=Keycap(caption+" -",page,Mark.Minus,.173f,y,.217f,y+.082f,()=>Adjust(-1)).GetComponent<Button>();
        plus=Keycap(caption+" +",page,Mark.Plus,.288f,y,.332f,y+.082f,()=>Adjust(1)).GetComponent<Button>();
        minus.interactable=value>1;plus.interactable=value<max;
        void Adjust(int step)
        {
            value=Mathf.Clamp(value+step,1,max);assign(value);number.text=value.ToString();
            minus.interactable=value>1;plus.interactable=value<max;SaveChoices();
        }
    }
    void ActionBar(string id,string label,Mark icon,UnityAction action)
    {
        var g=Hit(id,page,.003f,.036f,.343f,.159f,action,Gold);
        g.upper=new Color32(255,204,36,255);g.outline=new Color(1,.875f,.45f,.8f);g.skew=.32f;g.radius=11;
        Shape(g.transform,icon,Dark,.087f,.21f,.213f,.79f);
        Type(g.transform,label,42,.219f,.08f,.916f,.93f,Dark,true).fontStyle=FontStyles.Italic;
    }
    void CarBar()
    {
        var bar=Panel(page,.425f,.062f,.953f,.17f).transform;
        var link=Hit("ГАРАЖ",bar,.691f,.075f,.99f,.925f,ShowGarage);
        link.outline=Gold;
        Shape(link.transform,Mark.Garage,Gold,.06f,.207f,.265f,.793f);
        Type(link.transform,"ГАРАЖ",29,.267f,.1f,.956f,.9f,White,true);
        emblem=RaceArt.Place(Rect(bar,"Badge",.049f,.073f,.19f,.927f),RaceArt.Icon.Vorlan);
        modelLabel=Type(bar,"",38,.203f,.05f,.675f,.95f,White,true,TextAlignmentOptions.Left);
        conditionLabel=Type(bar,"",19,.203f,.05f,.68f,.4f,Gold,true,TextAlignmentOptions.Left);
        UpdateModel();
    }
    void UpdateModel()
    {
        if(!modelLabel)return;
        int id=DriverGarage.Selected;
        if(conditionLabel)
        {
            var service=GarageRepairs.Read(id);
            int bill=service.Cost();
            conditionLabel.text=bill==0?"":(service.Critical!=0?HudLayout.T("НУЖЕН РЕМОНТ","REPAIR REQUIRED"):HudLayout.T("РЕМОНТ","REPAIRS"))+"   "+bill+" SR";
            conditionLabel.color=service.Critical!=0?ServiceRed:Gold;
            modelLabel.rectTransform.anchorMin=new Vector2(.203f,bill==0?.05f:.35f);
        }
        string[] words=DriverGarage.Names[id].Split(' ');
        modelLabel.text=words[0].ToUpperInvariant()+" <color=#FFB800>"+words[1]+"</color>";
        emblem.sprite = RaceArt.Get((RaceArt.Icon)((int)RaceArt.Icon.Vorlan + id));
        emblem.enabled = emblem.sprite;
    }
}
