using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Mark = GridGraphic.Symbol;
using Art = BoothGraphic.Part;

// All anchors are relative to the safe area. The middle of the page stays
// transparent to the showroom's orbit and zoom gestures.
public sealed partial class GameMenu
{
    static readonly Color32[] BoothColors = {
        new Color32(0,195,181,255), new Color32(243,57,61,255),
        new Color32(255,186,0,255), new Color32(55,105,234,255),
        new Color32(241,244,247,255), new Color32(37,42,52,255)
    };
    static readonly Color32[] BoothRimColors = {
        new Color32(203,210,220,255), new Color32(54,60,71,255),
        new Color32(205,136,70,255), new Color32(246,196,78,255),
        new Color32(244,244,241,255), new Color32(229,55,56,255)
    };
    static readonly Color32 BoothEdge = new Color32(216,230,252,58);
    static readonly Color32 BoothInk = new Color32(16,18,22,255);
    static readonly Color32 BoothGold = new Color32(255,191,9,255);
    readonly BoothGraphic[] boothChips = new BoothGraphic[BoothColors.Length];
    struct BoothChoice
    {
        public GridGraphic button,tick;
        public BoothGraphic art;
        public TextMeshProUGUI label;
    }
    // Display order is independent of the ids already stored in the garage.
    static readonly int[] RimOrder={0,5,6,7,8,1,2,3,4};
    static readonly string[] RimTitles={"","PULSE 5","FORK 6","VECTOR 10","AERO 8","RALLY 16","SPLIT 5","MESH 7","TOUR 12"};
    static readonly Art[] RimFallbacks={Art.Stock,Art.Pulse,Art.Fork,Art.Vector,Art.Aero,Art.Vector,Art.Fork,Art.Fork,Art.Vector};
    const float RimSlots=5.32f;
    readonly BoothChoice[] boothFinishes=new BoothChoice[3],boothRims=new BoothChoice[RimOrder.Length],boothTabs=new BoothChoice[7];
    readonly BoothChoice[] boothTires=new BoothChoice[5];
    RectTransform boothPanel,boothHeader,paintTools,tireRow,tireDetail,boothTabRow;
    RawImage tirePreview;
    TextMeshProUGUI tireName,tireZoom,resetTitle;
    BoothChoice wheelFocusButton;
    RectTransform finishRow,rimRow,rimIndicator;
    ScrollRect rimScroll;
    RectTransform spacerRow;
    Slider spacerSlider;
    TextMeshProUGUI spacerValue;
    Button spacerMinus,spacerPlus;
    int displayedSpacer;
    RawImage stockThumb;
    int stockThumbCar;
    TextMeshProUGUI boothModel,boothHeading;
    int highlightedTab,highlightedChoice;
    bool highlightedFocus;

    BoothGraphic BoothArt(Transform p, Art part, Color ink, float x, float y, float a, float b)
    {
        var g=Rect(p,part.ToString(),x,y,a,b).gameObject.AddComponent<BoothGraphic>();
        g.raycastTarget=false;
        g.part=part;
        g.color=ink;
        return g;
    }

    static void BoothSurface(GridGraphic g, bool gold=false)
    {
        g.radius=15;
        g.color=gold ? new Color32(255,182,0,255) : new Color32(24,27,33,245);
        g.upper=gold ? new Color32(255,207,57,255) : new Color32(48,52,58,238);
        g.outline=gold ? new Color32(255,220,97,255) : BoothEdge;
        g.stroke=1.7f;
    }

    void UpdateBoothModel(int id)
    {
        var name=DriverGarage.Names[id].ToUpperInvariant();
        int at=name.LastIndexOf(' ');
        boothModel.text=at<0 ? name : name.Substring(0,at)+" <color=#FFBF09>"+name.Substring(at+1)+"</color>";
    }

    void BuildBoothView()
    {
        bool en=L10n.English;
        highlightedTab=highlightedChoice=-1;
        // The soft fades have no hit area, including over the phone cutouts.
        var fade=Shape(page,Mark.Card,new Color32(2,3,6,3),-.2f,.834f,1.2f,1.02f);
        fade.upper=new Color32(2,3,6,222); fade.radius=0;
        var shade=Panel(page,.012f,.89f,.454f,.983f,new Color32(9,11,15,155),17);
        shade.outline=Color.clear;
        fade=Shape(page,Mark.Card,new Color32(2,3,5,183),-.2f,-.025f,1.2f,.38f);
        fade.upper=Color.clear; fade.radius=0;

        Shape(page,Mark.Stripes,BoothGold,.022f,.914f,.056f,.958f);
        Type(page,en?"GARAGE":"ГАРАЖ",50,.062f,.894f,.16f,.98f,White,true,TextAlignmentOptions.Left).fontStyle=FontStyles.Italic;
        var divider=Shape(page,Mark.Card,new Color32(255,255,255,104),.17f,.916f,.171f,.956f);
        divider.radius=0;
        Keycap("Previous car",page,Mark.Left,.183f,.896f,.229f,.977f,()=>BoothCycle(-1));
        boothModel=Type(page,"",37,.235f,.896f,.397f,.977f,White,true);
        boothModel.fontStyle=FontStyles.Italic;
        UpdateBoothModel(DriverGarage.Selected);
        Keycap("Next car",page,Mark.Right,.403f,.896f,.449f,.977f,()=>BoothCycle(1));

        wheelFocusButton.button=Hit("Wheel focus",page,.614f,.896f,.662f,.977f,ToggleWheelFocus);
        wheelFocusButton.art=BoothArt(wheelFocusButton.button.transform,Art.Focus,White,.19f,.17f,.81f,.83f);
        var cameraButton=Hit("Reset camera",page,.67f,.896f,.718f,.977f,BoothCamera);
        BoothSurface(cameraButton);
        BoothArt(cameraButton.transform,Art.Camera,White,.22f,.19f,.78f,.81f);
        var cancel=Hit("Cancel paint",page,.726f,.896f,.83f,.977f,CancelBooth);
        BoothSurface(cancel);
        Type(cancel.transform,en?"CANCEL":"ОТМЕНА",29,.04f,0,.96f,1,White,true);
        var apply=Hit("Apply paint",page,.838f,.896f,.978f,.977f,CommitBooth);
        BoothSurface(apply,true);
        BuildGarageCheckout(apply);

        var panel=Panel(page,.732f,.03f,.978f,.8695f,new Color32(15,17,21,245),20);
        panel.upper=new Color32(35,39,45,245);
        panel.outline=BoothEdge;
        panel.raycastTarget=true;
        boothPanel=panel.rectTransform;
        boothHeader=Rect(boothPanel,"Booth heading",0,0,1,1);
        var slash=Shape(boothHeader,Mark.Card,BoothGold,.057f,.934f,.087f,.966f);
        slash.skew=.29f; slash.radius=0;
        boothHeading=Type(boothHeader,"",30,.116f,.91f,.579f,.99f,White,true,TextAlignmentOptions.Left);
        Shape(boothHeader,Mark.Card,BoothEdge,.595f,.949f,.94f,.951f);
        var right=paintTools=Rect(boothPanel,"Color controls",0,0,1,1);
        MakeBoothPicker(right,.061f,.44f,.939f,.893f);
        MakeBoothHex(right,.061f,.302f,.939f,.3995f);
        for(int i=0;i<BoothColors.Length;i++)
        {
            int index=i;
            float x=.052f+i*.896f/BoothColors.Length;
            // Keep the entire cell tappable, even on the narrowest screens.
            var chip=Hit("Color "+i,right,x,.164f,x+.896f/BoothColors.Length,.265f,
                ()=>ChooseColor((rimMode?BoothRimColors:BoothColors)[index]),Color.clear);
            chip.upper=chip.outline=Color.clear;
            boothChips[i]=BoothArt(chip.transform,Art.Chip,BoothColors[i],0,0,1,1);
        }
        var reset=Hit("Reset paint",right,.061f,.034f,.939f,.129f,ResetBooth);
        BoothSurface(reset);
        BoothArt(reset.transform,Art.Reset,White,en?.268f:.205f,.232f,en?.37f:.307f,.768f);
        resetTitle=Type(reset.transform,"",29,en?.395f:.33f,0,.949f,1,White,false,TextAlignmentOptions.Left);

        boothTabRow=Rect(page,"Garage categories",.022f,.198f,.7124f,.2885f);
        void Tab(int i,Art symbol,string title,float x,float end,float left)
        {
            var tab=Hit("Booth "+symbol,boothTabRow,x*.86f,0,end*.86f,1,()=>SetBoothTab(i));
            var ink=new Color32(230,232,237,255);
            var art=BoothArt(tab.transform,symbol,ink,left,.23f,left+.18f,.77f);
            var label=Type(tab.transform,title,29,left+.222f,0,.965f,1,ink,true,TextAlignmentOptions.Left);
            boothTabs[i]=new BoothChoice{button=tab,art=art,label=label};
        }
        // Give the longer category names extra room on the narrow safe area.
        Tab(0,Art.Paint,en?"PAINT":"КРАСКА",0,.148f,en?.159f:.085f);
        Tab(1,Art.Wheel,en?"WHEELS":"ДИСКИ",.158f,.306f,en?.078f:.12f);
        Tab(2,Art.Tire,en?"TIRES":"ШИНЫ",.316f,.448f,en?.132f:.093f);
        Tab(3,Art.Vinyl,en?"STICKERS":"НАКЛЕЙКИ",.458f,.64f,en?.113f:.063f);
        Tab(4,Art.Livery,en?"LIVERIES":"ЛИВРЕИ",.65f,.805f,en?.086f:.1f);
        Tab(5,Art.Spoiler,en?"BODY KITS":"ОБВЕСЫ",.815f,1,en?.096f:.138f);

        var repair=Hit("Booth Repair",boothTabRow,.87f,0,1,1,()=>SetBoothTab(6));
        boothTabs[6]=new BoothChoice{button=repair,label=Type(repair.transform,en?"REPAIR":"РЕМОНТ",29,.045f,0,.955f,1,White,true)};

        finishRow=Rect(page,"Paint finishes",0,0,1,1);
        rimRow=Rect(page,"Rim designs",.019f,.011f,.7205f,.191f);
        rimScroll=null;
        spacerRow=null;
        tireRow=tireDetail=vinylRow=liveryRow=spoilerRow=null;
        stockThumbCar=-1;
        void Tile(int i,Art sample,string title)
        {
            float x=.022f+i*.23267f;
            var tile=Hit("Finish "+i,finishRow,x,.03f,x+.22367f,.183f,()=>ChooseCoat(i));
            boothFinishes[i]=new BoothChoice {
                button=tile,
                art=BoothArt(tile.transform,sample,White,.027f,.125f,.45f,.875f),
                label=Type(tile.transform,title,30,.478f,.055f,.942f,.945f,White,true,TextAlignmentOptions.Left),
                tick=Shape(tile.transform,Mark.Tick,BoothGold,.906f,.741f,.979f,.948f)
            };
        }
        Tile(0,Art.Gloss,en?"GLOSS":"ГЛЯНЕЦ");
        Tile(1,Art.Metal,en?"METALLIC":"МЕТАЛЛИК");
        Tile(2,Art.Matte,en?"MATTE":"МАТОВЫЙ");
    }

    // Create the strip on the first visit to Wheels. The paint tab never needs
    // to load the wheel textures or allocate their graphics.
    void BuildRimGallery()
    {
        rimScroll=rimRow.gameObject.AddComponent<ScrollRect>();
        rimScroll.horizontal=true;
        rimScroll.vertical=false;
        rimScroll.movementType=ScrollRect.MovementType.Clamped;
        rimScroll.decelerationRate=.085f;
        rimScroll.scrollSensitivity=55;
        var viewport=Rect(rimRow,"Viewport",0,.063f,1,1);
        viewport.gameObject.AddComponent<Image>().color=Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        rimScroll.viewport=viewport;
        int count=RimOrder.Length;
        var strip=Rect(viewport,"Rim cards",0,0,count/RimSlots,1);
        rimScroll.content=strip;

        for(int slot=0;slot<count;slot++)
        {
            int i=RimOrder[slot];
            var title=i==0 ? (L10n.English?"STOCK":"СТОК") : RimTitles[i];
            var button=Hit("Rim "+i,strip,(slot+.029f)/count,.023f,(slot+.971f)/count,.979f,()=>ChooseRim(i));
            button.radius=19;
            var texture=i==0 ? null : Resources.Load<Texture2D>("Rims/Thumb"+i);
            boothRims[i]=WheelCard(button,title,texture,RimFallbacks[i],out var image);
            if(i==0)stockThumb=image;
        }

        // A thin position indicator outside the touch area of the cards.
        var track=Shape(rimRow,Mark.Card,new Color32(218,228,240,54),.005f,0,.995f,.022f);
        rimIndicator=Shape(track.transform,Mark.Card,BoothGold,0,0,RimSlots/count,1).rectTransform;
        rimScroll.onValueChanged.AddListener(pos=>UpdateRimIndicator(pos.x));
        BuildSpacerControls();
    }

    void BuildSpacerControls()
    {
        displayedSpacer=-1;
        spacerRow=Rect(page,"Spacer controls",.017f,.748f,.227f,.88f);
        var title=Type(spacerRow,L10n.English?"SPACER":"ВЫЛЕТ",29,.038f,.594f,.56f,1,White,true,TextAlignmentOptions.Left);
        spacerValue=Type(spacerRow,"",31,.56f,.594f,.962f,1,BoothGold,true,TextAlignmentOptions.Right);
        spacerValue.name="Spacer value";
        title.outlineWidth=spacerValue.outlineWidth=.18f;

        void Shade(Graphic g)
        {
            var shadow=g.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color32(5,8,13,215);
            shadow.effectDistance=new Vector2(1.5f,-2);
        }
        var host=Rect(spacerRow,"Rim spacer",.196f,0,.804f,.61f);
        host.gameObject.AddComponent<Image>().color=Color.clear;
        spacerSlider=host.gameObject.AddComponent<Slider>();
        var rail=Shape(host,Mark.Card,new Color32(114,123,136,255),.083f,.45f,.917f,.55f);
        Shade(rail);
        spacerSlider.fillRect=Shape(rail.transform,Mark.Card,BoothGold,0,0,1,1).rectTransform;
        var travel=Rect(host,"Travel",.083f,0,.917f,1);
        var knob=Shape(travel,Mark.Dot,White,0,.27f,0,.73f);
        knob.rectTransform.sizeDelta=new Vector2(36,0);
        Shade(knob);
        spacerSlider.handleRect=knob.rectTransform;
        spacerSlider.targetGraphic=knob;
        spacerSlider.minValue=0;
        spacerSlider.maxValue=RimChoice.MaxSpacer;
        spacerSlider.wholeNumbers=true;
        spacerSlider.onValueChanged.AddListener(value=>ChooseSpacer((int)value));

        Button Step(string suffix,Mark symbol,float left,int delta)
        {
            var hit=Hit("Rim spacer "+suffix,spacerRow,left,0,left+.196f,.61f,
                ()=>spacerSlider.value+=delta,Color.clear);
            hit.upper=hit.outline=Color.clear;
            var sign=Shape(hit.transform,symbol,White,.23f,.23f,.77f,.77f);
            Shade(sign);
            var button=hit.GetComponent<Button>();
            button.targetGraphic=sign;
            return button;
        }
        spacerMinus=Step("-",Mark.Minus,0,-1);
        spacerPlus=Step("+",Mark.Plus,.804f,1);
    }

    static RawImage FittedWheel(RectTransform frame,Texture2D texture)
    {
        var preview=Rect(frame,"Wheel",0,0,1,1).gameObject;
        var image=preview.AddComponent<WheelThumbnail>();
        image.raycastTarget=false;
        image.texture=texture;
        image.enabled=texture;
        return image;
    }

    BoothChoice WheelCard(GridGraphic button,string title,Texture2D texture,Art fallback,out RawImage image)
    {
        var frame=Rect(button.transform,"Wheel preview",.095f,.222f,.905f,.972f);
        image=FittedWheel(frame,texture);
        return new BoothChoice {
            button=button,
            art=texture ? null : BoothArt(frame,fallback,White,0,0,1,1),
            label=Type(button.transform,title,26,.035f,.015f,.965f,.227f,White,true),
            tick=Shape(button.transform,Mark.Tick,BoothGold,.837f,.748f,.956f,.946f)
        };
    }

    void BuildTireGallery()
    {
        bool en=L10n.English;
        string[] titles={en?"STOCK":"СТОК","STOCK RACING","APEX SPORT","TURBO GRIP","VELOCITY RS"};
        tireRow=Rect(page,"Tire designs",.019f,.019f,.7205f,.191f);
        for(int slot=0;slot<boothTires.Length;slot++)
        {
            int i=slot;
            var button=Hit("Tire "+i,tireRow,(i+.029f)/titles.Length,.023f,(i+.971f)/titles.Length,.979f,()=>ChooseTire(i));
            button.radius=19;
            var texture=Resources.Load<Texture2D>("Tires/Preview"+i);
            boothTires[i]=WheelCard(button,titles[i],texture,Art.Tire,out _);
        }
        tireDetail=Rect(boothPanel,"Tire detail",0,0,1,1);
        tirePreview=FittedWheel(Rect(tireDetail,"Sidewall",.055f,.303f,.945f,.881f),null);
        tireName=Type(tireDetail,"",38,.04f,.191f,.96f,.299f,White,true);
        tireName.fontStyle=FontStyles.Italic;
        var focus=Hit("Tire zoom",tireDetail,.061f,.037f,.939f,.146f,ToggleWheelFocus);
        BoothSurface(focus);
        BoothArt(focus.transform,Art.Focus,BoothGold,.065f,.22f,.207f,.78f);
        tireZoom=Type(focus.transform,"",27,.232f,0,.951f,1,White,true);
    }

    void UpdateRimIndicator(float position)
    {
        float span=RimSlots/RimOrder.Length;
        float start=Mathf.Clamp01(position)*(1-span);
        rimIndicator.anchorMin=new Vector2(start,0);
        rimIndicator.anchorMax=new Vector2(start+span,1);
    }

    void RevealRim(int design,bool entering)
    {
        int slot=System.Array.IndexOf(RimOrder,design);
        float travel=RimOrder.Length-RimSlots;
        rimScroll.StopMovement();
        float first=entering ? 0 : Mathf.Clamp01(rimScroll.horizontalNormalizedPosition)*travel;
        if(slot<first || slot+1>first+RimSlots)
            first=Mathf.Clamp(slot+.5f-RimSlots*.5f,0,travel);
        // Keep the selected card visible even if the safe area changes just
        // after opening the garage. Subsequent swipes move the anchored offset.
        var strip=rimScroll.content;
        strip.anchorMin=new Vector2(-first/RimSlots,0);
        strip.anchorMax=new Vector2((RimOrder.Length-first)/RimSlots,1);
        strip.anchoredPosition=Vector2.zero;
        UpdateRimIndicator(first/travel);
    }

    static void BoothHighlight(BoothChoice choice,bool active)
    {
        BoothSurface(choice.button,active);
        choice.button.SetVerticesDirty();
        Color ink=active?(Color)BoothInk:White;
        if(choice.art)choice.art.color=ink;
        if(choice.label)choice.label.color=ink;
    }

    void RefreshBoothView(Color32 paint,int finish,int design,bool factoryRimColor)
    {
        int tab=boothTab;
        bool tires=tab==2,stickers=tab==3,liveries=tab==4,spoilers=tab==5;
        bool wheels=tab==1 || tires;
        bool service=tab==6;
        bool changed=tab!=highlightedTab;
        if(changed)
        {
            highlightedTab=tab;
            boothPanel.gameObject.SetActive(!spoilers && !service);
            if(repairPanel)repairPanel.gameObject.SetActive(service);
            if(repairSummary)repairSummary.gameObject.SetActive(service);
            boothTabRow.anchorMax=new Vector2(spoilers?.978f:service?.642f:.7124f,boothTabRow.anchorMax.y);
            var inspect=(RectTransform)boothDrag.transform;
            inspect.anchorMax=new Vector2(spoilers?1:service?.646f:.727f,inspect.anchorMax.y);
            if(spoilers && !spoilerRow)BuildSpoilerView();
            if(spoilerRow)spoilerRow.gameObject.SetActive(spoilers);
            finishRow.gameObject.SetActive(tab==0);
            rimRow.gameObject.SetActive(tab==1);
            if(spacerRow)spacerRow.gameObject.SetActive(tab==1);
            wheelFocusButton.button.gameObject.SetActive(wheels);
            for(int i=0;i<boothTabs.Length;i++)BoothHighlight(boothTabs[i],tab==i);
            if(tires && !tireRow)BuildTireGallery();
            if(tireRow)
            {
                tireRow.gameObject.SetActive(tires);
                tireDetail.gameObject.SetActive(tires);
            }
            if(stickers && !vinylRow)BuildVinylView();
            if(vinylRow)
            {
                vinylRow.gameObject.SetActive(stickers);
                vinylPanel.gameObject.SetActive(stickers);
                vinylZone.gameObject.SetActive(stickers);
                if(!stickers)
                {
                    transformPanel.gameObject.SetActive(false);
                    SetTypefacePopup(false);
                }
            }
            if(liveries && !liveryRow)BuildLiveryView();
            if(liveryRow)
            {
                liveryRow.gameObject.SetActive(liveries);
                liveryDetail.gameObject.SetActive(liveries);
            }
            bool en=L10n.English;
            boothHeader.gameObject.SetActive(!stickers);
            paintTools.gameObject.SetActive(tab==0 || tab==1);
            resetTitle.text=stickers ? (en?"WHITE":"БЕЛЫЙ") : (en?"FACTORY":"ЗАВОДСКОЙ");
            boothHeading.text=liveries ? (en?"LIVERY":"ЛИВРЕЯ")
                : tires ? (en?"SIDEWALL":"БОКОВИНА")
                : rimMode ? (en?"RIM COLOR":"ЦВЕТ ДИСКОВ") : (en?"BODY COLOR":"ЦВЕТ КУЗОВА");
        }
        if(service)
        {
            ShowRepairs();
            return;
        }
        if(spoilers)
        {
            RefreshSpoilerView();
            return;
        }
        if(liveries)
        {
            RefreshLiveryView();
            return;
        }
        if(tab==1)
        {
            if(!rimScroll)BuildRimGallery();
            int mm=boothRimsDraft.Spacer;
            if(displayedSpacer!=mm)
            {
                displayedSpacer=mm;
                spacerSlider.SetValueWithoutNotify(mm);
                spacerValue.text=mm+(L10n.English?" mm":" мм");
                spacerMinus.interactable=mm>0;
                spacerPlus.interactable=mm<RimChoice.MaxSpacer;
            }
            bool newCar=boothCar!=stockThumbCar;
            if(newCar)
            {
                stockThumbCar=boothCar;
                stockThumb.texture=Resources.Load<Texture2D>("Rims/Stock"+boothCar);
                stockThumb.enabled=stockThumb.texture!=null;
                boothRims[0].art.enabled=!stockThumb.enabled;
            }
            if(changed || newCar || highlightedChoice!=design)
                RevealRim(design,changed || newCar);
        }
        if(wheels && (changed || highlightedFocus!=wheelFocused))
        {
            highlightedFocus=wheelFocused;
            BoothHighlight(wheelFocusButton,wheelFocused);
            if(tires)
            {
                tireZoom.text=wheelFocused ? (L10n.English?"FULL CAR":"ВСЯ МАШИНА")
                    : (L10n.English?"WHEEL CLOSE-UP":"ПРИБЛИЗИТЬ");
            }
        }
        if(tires && (changed || highlightedChoice!=boothTire))
        {
            tirePreview.texture=Resources.Load<Texture2D>("Tires/Preview"+boothTire);
            tirePreview.enabled=tirePreview.texture;
            tireName.text=boothTires[boothTire].label.text;
        }
        var palette=rimMode?BoothRimColors:BoothColors;
        for(int i=0;i<boothChips.Length;i++)
        {
            var c=palette[i];
            if(changed)boothChips[i].color=c;
            boothChips[i].Selected=c.r==paint.r && c.g==paint.g && c.b==paint.b;
        }
        if(stickers)
        {
            RefreshVinylView(changed,paint);
            return;
        }
        var choices=tires?boothTires:rimMode?boothRims:boothFinishes;
        int selected=tires?boothTire:rimMode?design:finish;
        for(int i=0;i<choices.Length;i++)
        {
            var choice=choices[i];
            if(!tires && choice.art && choice.art.enabled)
                choice.art.color=rimMode && factoryRimColor && i>0 ? BoothRimColors[0] : paint;
            if(!changed && selected==highlightedChoice)continue;
            bool active=i==selected;
            var tile=choice.button;
            tile.color=active ? new Color32(29,27,22,252) : new Color32(15,17,21,245);
            tile.upper=wheels
                ? (active ? new Color32(82,71,45,250) : new Color32(62,69,80,245))
                : (active ? new Color32(55,50,38,250) : new Color32(35,39,45,245));
            tile.outline=active ? BoothGold : BoothEdge;
            tile.stroke=active?4f:1.75f;
            tile.SetVerticesDirty();
            choice.label.color=active ? (Color)BoothGold : White;
            choice.tick.enabled=active;
        }
        highlightedChoice=selected;
    }
}
