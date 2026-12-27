using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Art = BoothGraphic.Part;
using Mark = GridGraphic.Symbol;

public sealed partial class GameMenu
{
    static readonly Art[] StickerSymbols={Art.Square,Art.Triangle,Art.Circle,Art.Star,Art.Bolt,Art.Stripe};
    readonly GridGraphic[] stickerCards=new GridGraphic[7];
    GridGraphic placementCancel;
    BoothGraphic placementPreview;
    TextMeshProUGUI placementLetters;
    TextMeshProUGUI placementHeading,placementHint;
    RectTransform vinylRow,vinylPanel,vinylZone,vinylTools,vinylEmpty,vinylText,vinylShape;
    GridGraphic toolsTab,colorTab;
    TextMeshProUGUI toolsLabel,colorLabel,zoneTitle,layerTitle,angleTitle;
    BoothGraphic stickerSwatch,shapePreview;
    GridGraphic shapeBacking;
    Button previousLayer,nextLayer;
    const int VisibleLayers=4;
    readonly GridGraphic[] layerCards=new GridGraphic[VisibleLayers];
    readonly BoothGraphic[] layerShapes=new BoothGraphic[VisibleLayers];
    readonly Text[] layerSamples=new Text[VisibleLayers];
    int firstLayer;
    GridGraphic boldButton,italicButton;
    TextMeshProUGUI boldLabel,italicLabel;
    RectTransform transformPanel;
    Slider angleSlider;
    InputField stickerInput;
    bool syncingSticker,editingInk;
    int displayedLayer,displayedCount,displayedKind,displayedCar;

    void BuildVinylView()
    {
        bool en=L10n.English;
        // Below the balance and clear of both the toast and the sticker tools.
        vinylZone=Rect(page,"Placement hint",.535f,.801f,.718f,.875f);
        zoneTitle=Type(vinylZone,en?"SWIPE TO ROTATE":"СВАЙП ДЛЯ ОБЗОРА",27,0,0,1,1,White,true);
        placementCancel=Hit("Cancel placement",vinylZone,0,0,1,1,CancelPlacement);
        BoothSurface(placementCancel,true);
        Type(placementCancel.transform,en?"TAP THE BODY":"КОСНИСЬ КУЗОВА",27,.03f,0,.833f,1,BoothInk,true);
        var cross=Shape(placementCancel.transform,Mark.Plus,BoothInk,.824f,.169f,.968f,.831f);
        cross.rectTransform.localRotation=Quaternion.Euler(0,0,45);
        BuildStickerCatalog(en);

        vinylPanel=Rect(boothPanel,"Sticker editor",0,0,1,1);
        vinylEmpty=Rect(vinylPanel,"Placement guide",0,0,1,1);
        placementPreview=BoothArt(vinylEmpty,Art.Vinyl,BoothGold,.289f,.57f,.711f,.806f);
        placementLetters=Type(vinylEmpty,en?"Aa":"Аа",138,.145f,.57f,.855f,.806f,BoothGold,true);
        placementLetters.fontStyle=FontStyles.Italic;
        placementHeading=Type(vinylEmpty,"",34,.03f,.432f,.97f,.55f,White,true);
        placementHint=Type(vinylEmpty,"",28,.035f,.367f,.965f,.446f,Silver);
        Type(vinylEmpty,en?"Tap the body to place it":"Коснись кузова для установки",27,.035f,.288f,.965f,.367f,Silver);
        Type(vinylEmpty,en?"Two fingers to zoom and pan":"Два пальца — зум и сдвиг",26,.035f,.209f,.965f,.288f,Silver);

        toolsTab=Hit("Sticker tools",vinylPanel,.04f,.894f,.503f,.98f,()=>SwitchInk(false));
        toolsLabel=Type(toolsTab.transform,en?"EDIT":"ПРАВКА",28,.04f,0,.96f,1,White,true);
        colorTab=Hit("Sticker color",vinylPanel,.521f,.894f,.96f,.98f,()=>SwitchInk(true));
        stickerSwatch=BoothArt(colorTab.transform,Art.Chip,White,.076f,.119f,.365f,.881f);
        colorLabel=Type(colorTab.transform,en?"COLOR":"ЦВЕТ",28,.372f,0,.943f,1,White,true);

        vinylTools=Rect(vinylPanel,"Layer tools",0,0,1,1);
        previousLayer=Keycap("Previous layer",vinylTools,Mark.Left,.05f,.773f,.241f,.864f,
            ()=>SelectSticker((stickerIndex+StickerCount-1)%StickerCount)).GetComponent<Button>();
        nextLayer=Keycap("Next layer",vinylTools,Mark.Right,.759f,.773f,.95f,.864f,
            ()=>SelectSticker((stickerIndex+1)%StickerCount)).GetComponent<Button>();
        layerTitle=Type(vinylTools,"",29,.246f,.773f,.754f,.864f,White,true);

        for(int i=0;i<VisibleLayers;i++)
        {
            int slot=i;
            float left=.05f+i*.229f;
            var card=Hit("Layer slot "+slot,vinylTools,left,.642f,left+.213f,.753f,
                ()=>SelectSticker(firstLayer+slot));
            layerCards[i]=card;
            layerShapes[i]=BoothArt(card.transform,Art.Square,White,.16f,.16f,.84f,.84f);
            layerSamples[i]=VinylSample(card.transform,"",38,.07f,.06f,.93f,.94f);
        }
        vinylShape=Rect(vinylTools,"Selected shape",0,.228f,1,.619f);
        shapeBacking=Panel(vinylShape,.05f,.046f,.95f,.95f,Dark,12);
        shapePreview=BoothArt(vinylShape,Art.Square,White,.195f,.131f,.805f,.869f);
        Type(vinylTools,en?"Drag the sticker to move it":"Потяни за саму наклейку",26,.04f,.145f,.96f,.209f,Silver);
        BuildStickerText(en);
        // Empty space between controls belongs to the car viewport.
        transformPanel=Rect(page,"Sticker transforms",.018f,.308f,.209f,.87f);
        BuildScaleVisual(Rect(transformPanel,"Stretch",0,.26f,1,1));
        angleSlider=LayerSlider("Sticker angle",Art.Rotate,en?"ROTATE":"ПОВОРОТ",.018f,-180,180,SetStickerAngle,out angleTitle);
        var copy=Hit("Duplicate sticker",vinylTools,.05f,.032f,.509f,.129f,DuplicateSticker);
        BoothSurface(copy);
        Type(copy.transform,en?"DUPLICATE":"КОПИЯ",27,.035f,0,.965f,1,White,true);
        var remove=Hit("Delete sticker",vinylTools,.532f,.032f,.95f,.129f,DeleteSticker);
        BoothSurface(remove);
        Type(remove.transform,en?"DELETE":"УДАЛИТЬ",27,.04f,0,.96f,1,new Color32(255,131,122,255),true);
    }

    void BuildStickerCatalog(bool en)
    {
        vinylRow=Rect(page,"Add stickers",.019f,.022f,.7205f,.183f);
        var labels=en
            ?new[]{"SQUARE","TRIANGLE","CIRCLE","STAR","BOLT","STRIPE","TEXT"}
            :new[]{"КВАДРАТ","ТРЕУГОЛЬНИК","КРУГ","ЗВЕЗДА","МОЛНИЯ","ПОЛОСА","ТЕКСТ"};
        // Text is first in the tool strip. The stored shape IDs stay independent of this order.
        for(int slot=0;slot<labels.Length;slot++)
        {
            int kind=slot==0?6:slot-1;
            var button=Hit("Add sticker "+kind,vinylRow,(slot+.039f)/labels.Length,0,
                (slot+.961f)/labels.Length,1,()=>AddSticker(kind));
            stickerCards[kind]=button;
            BoothSurface(button);
            Shape(button.transform,Mark.Plus,BoothGold,.779f,.759f,.943f,.933f);
            if(kind==6)
            {
                var sample=Type(button.transform,en?"Aa":"Аа",73,.106f,.303f,.894f,.926f,White,true);
                sample.fontStyle=FontStyles.Italic;
            }
            else BoothArt(button.transform,StickerSymbols[kind],White,.222f,.345f,.778f,.874f);
            Type(button.transform,labels[kind],24,.04f,.035f,.96f,.283f,White,true);
        }
    }

    void BuildStickerText(bool en)
    {
        vinylText=Rect(vinylTools,"Lettering",0,0,1,1);
        var box=Panel(vinylText,.05f,.517f,.95f,.617f,new Color32(10,12,16,246),11);
        box.name="Sticker text";
        box.raycastTarget=true;
        var label=TextAt(box.transform,"",35,.049f,.035f,.857f,.965f);
        label.GetComponent<LocalizedText>().UserContent=true;
        label.supportRichText=false;
        label.horizontalOverflow=HorizontalWrapMode.Overflow;
        label.alignment=TextAnchor.MiddleLeft;
        var pen=Shape(box.transform,Mark.Card,Silver,.911f,.271f,.941f,.731f);
        pen.rectTransform.localRotation=Quaternion.Euler(0,0,-43);
        stickerInput=box.gameObject.AddComponent<InputField>();
        stickerInput.targetGraphic=box;
        stickerInput.textComponent=label;
        stickerInput.placeholder=Type(box.transform,en?"Enter text":"Введи текст",30,.049f,0,.85f,1,Muted,false,TextAlignmentOptions.Left);
        stickerInput.characterLimit=24;
        stickerInput.onValidateInput=(s,i,c)=>StickerFonts.Allows(c)?c:'\0';
        stickerInput.onValueChanged.AddListener(value=>{
            if(!syncingSticker && Page=="garage" && boothTab==3 && CurrentSticker?.kind==6)SetStickerText(value);
        });

        BuildTypefaceButton();
        boldButton=Hit("Sticker bold",vinylText,.05f,.224f,.488f,.325f,ToggleStickerBold);
        boldLabel=Type(boldButton.transform,en?"BOLD":"ЖИРНЫЙ",27,.04f,0,.96f,1,White,true);
        italicButton=Hit("Sticker italic",vinylText,.512f,.224f,.95f,.325f,ToggleStickerItalic);
        italicLabel=Type(italicButton.transform,en?"ITALIC":"КУРСИВ",27,.04f,0,.96f,1,White,true);
        italicLabel.fontStyle=FontStyles.Italic;
    }

    Slider LayerSlider(string id,Art icon,string caption,float bottom,float min,float max,UnityAction<float> apply,
        out TextMeshProUGUI value)
    {
        var row=Rect(transformPanel,id+" controls",.041f,bottom,.959f,bottom+.235f);
        void Shade(Graphic g)
        {
            var shadow=g.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color32(5,8,13,215);
            shadow.effectDistance=new Vector2(1.5f,-2);
        }
        Shade(BoothArt(row,icon,White,.009f,.622f,.124f,.921f));
        var title=Type(row,caption,25,.158f,.55f,.682f,.988f,White,true,TextAlignmentOptions.Left);
        title.outlineWidth=.18f;
        value=Type(row,"",27,.675f,.55f,.991f,.988f,BoothGold,true,TextAlignmentOptions.Right);
        value.outlineWidth=.18f;
        var host=Rect(row,id,.188f,.006f,.812f,.556f);
        host.gameObject.AddComponent<Image>().color=Color.clear;
        var slider=host.gameObject.AddComponent<Slider>();
        var rail=Shape(host,Mark.Card,new Color32(89,96,110,255),.099f,.447f,.901f,.553f);
        Shade(rail);
        slider.fillRect=Shape(rail.transform,Mark.Card,BoothGold,0,0,1,1).rectTransform;
        var handles=Rect(host,"Travel",.099f,0,.901f,1);
        var handle=Shape(handles,Mark.Dot,White,0,.20f,0,.80f);
        handle.rectTransform.sizeDelta=new Vector2(34,0);
        Shade(handle);
        slider.handleRect=handle.rectTransform;
        slider.targetGraphic=handle;
        slider.minValue=min;
        slider.maxValue=max;
        slider.onValueChanged.AddListener(number=>{
            if(!syncingSticker)apply(number);
        });
        float step=icon==Art.Rotate?1:.01f;
        void Nudge(string suffix,Mark symbol,float left,float amount)
        {
            var hit=Hit(id+suffix,row,left,.048f,left+.18f,.524f,()=>slider.value+=amount,Color.clear);
            hit.outline=Color.clear;
            var sign=Shape(hit.transform,symbol,White,.20f,.2f,.80f,.8f);
            Shade(sign);
            hit.GetComponent<Button>().targetGraphic=sign;
        }
        Nudge(" -",Mark.Minus,0,-step);
        Nudge(" +",Mark.Plus,.82f,step);
        return slider;
    }

    void SwitchInk(bool showColor)
    {
        SetTypefacePopup(false);
        editingInk=showColor;
        RefreshVinylView(false,ActivePaint);
    }

    void RefreshLayerCards()
    {
        firstLayer=Mathf.Max(0,stickerIndex/VisibleLayers)*VisibleLayers;
        for(int i=0;i<VisibleLayers;i++)
        {
            int index=firstLayer+i;
            var card=layerCards[i];
            card.gameObject.SetActive(index<StickerCount);
            if(index>=StickerCount)continue;
            var layer=zoneLayers[index];
            bool selected=index==stickerIndex;
            card.outline=selected?BoothGold:BoothEdge;
            card.stroke=selected?4:1.75f;
            // Give black vinyl its own light swatch backing.
            card.color=card.upper=((Color)layer.ink).grayscale<.24f?Silver:Dark;
            card.SetVerticesDirty();
            bool lettering=layer.kind==6;
            var sample=layerSamples[i];
            var shape=layerShapes[i];
            sample.enabled=lettering;
            shape.enabled=!lettering;
            if(lettering)
            {
                string text=string.IsNullOrWhiteSpace(layer.text)?"T":layer.text.Trim();
                sample.text=text.Length>2?text.Substring(0,2):text;
                sample.font=StickerFonts.ForText(layer.font,layer.text);
                sample.fontStyle=layer.Style;
                sample.color=layer.ink;
            }
            else
            {
                shape.part=StickerSymbols[layer.kind];
                shape.color=layer.ink;
                shape.SetVerticesDirty();
            }
        }
    }

    void RefreshVinylView(bool entering,Color32 paint)
    {
        bool en=L10n.English;
        int count=StickerCount;
        var sticker=CurrentSticker;
        bool placing=pendingKind>=0;
        bool hasLayer=!placing && sticker!=null;
        bool changed=entering || displayedCar!=boothCar || displayedKind!=pendingKind ||
            displayedLayer!=stickerIndex || displayedCount!=count;
        if(changed)
        {
            if(activeHandle)activeHandle.Release();
            displayedCar=boothCar;
            displayedKind=pendingKind;
            displayedLayer=stickerIndex;
            displayedCount=count;
            editingInk=false;
            SetTypefacePopup(false);
            zoneTitle.gameObject.SetActive(!placing);
            placementCancel.gameObject.SetActive(placing);
            placementLetters.gameObject.SetActive(pendingKind==6);
            placementPreview.gameObject.SetActive(pendingKind!=6);
            placementPreview.part=placing && pendingKind<StickerSymbols.Length ? StickerSymbols[pendingKind] : Art.Vinyl;
            placementPreview.SetVerticesDirty();
            placementHeading.text=placing ? (en?"PLACE STICKER":"ВЫБЕРИ МЕСТО") : (en?"ADD A STICKER":"ДОБАВЬ НАКЛЕЙКУ");
            placementHint.text=placing ? (en?"Swipe to rotate the car":"Поверни машину свайпом")
                : (en?"Choose text or a shape":"Выбери текст или фигуру");
            for(int i=0;i<stickerCards.Length;i++)
            {
                var card=stickerCards[i];
                BoothSurface(card);
                if(i==pendingKind)
                {
                    card.outline=BoothGold;
                    card.upper=new Color32(92,70,26,252);
                    card.stroke=4f;
                }
                card.SetVerticesDirty();
            }
            vinylEmpty.gameObject.SetActive(!hasLayer);
            toolsTab.gameObject.SetActive(hasLayer);
            colorTab.gameObject.SetActive(hasLayer);
            previousLayer.interactable=nextLayer.interactable=count>1;
            layerTitle.text=(en?"LAYER ":"СЛОЙ ")+(stickerIndex+1)+" / "+count;
        }
        vinylTools.gameObject.SetActive(hasLayer && !editingInk);
        transformPanel.gameObject.SetActive(hasLayer);
        paintTools.gameObject.SetActive(hasLayer && editingInk);
        if(!hasLayer)return;
        stickerSwatch.color=paint;
        BoothSurface(toolsTab,!editingInk);
        BoothSurface(colorTab,editingInk);
        toolsLabel.color=editingInk ? White : (Color)BoothInk;
        colorLabel.color=editingInk ? (Color)BoothInk : White;
        syncingSticker=true;
        try
        {
            RefreshScaleVisual(sticker);
            angleSlider.SetValueWithoutNotify(sticker.angle);
            angleTitle.text=Mathf.RoundToInt(sticker.angle)+"°";
            if(editingInk)return;

            RefreshLayerCards();
            bool text=sticker.kind==6;
            vinylShape.gameObject.SetActive(!text);
            vinylText.gameObject.SetActive(text);
            if(text)
            {
                if(changed || (!stickerInput.isFocused && stickerInput.text!=sticker.text))
                    stickerInput.SetTextWithoutNotify(sticker.text);
                int face=sticker.font;
                var inputFont=StickerFonts.ForText(face,sticker.text);
                var input=stickerInput.textComponent;
                if(changed || input.font!=inputFont || input.fontStyle!=sticker.Style)
                {
                    input.font=inputFont;
                    input.fontStyle=sticker.Style;
                    // Glyph advances change with the face, so refit the visible range of a long name.
                    stickerInput.ForceLabelUpdate();
                }
                TypefaceLabel(selectedTypeface,face);
                BoothSurface(boldButton,sticker.bold);
                boldLabel.color=sticker.bold?(Color)BoothInk:White;
                BoothSurface(italicButton,sticker.italic);
                italicLabel.color=sticker.italic?(Color)BoothInk:White;
            }
            else
            {
                shapeBacking.color=shapeBacking.upper=((Color)paint).grayscale<.24f?Silver:Dark;
                shapePreview.part=StickerSymbols[sticker.kind];
                shapePreview.color=paint;
                shapePreview.SetVerticesDirty();
            }
        }
        finally {syncingSticker=false;}
    }
}
