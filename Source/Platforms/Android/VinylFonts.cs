using UnityEngine;
using UnityEngine.UI;
using Mark=GridGraphic.Symbol;

public sealed partial class GameMenu
{
    Text selectedTypeface;
    RectTransform typefacePopup,typefaceArrow,typefacePosition;
    ScrollRect typefaceScroll;
    GridGraphic[] typefaceOptions;
    Text[] typefaceLabels;
    const float TypefaceSlots=4.5f;

    Text VinylSample(Transform parent,string value,int size,float x,float y,float a,float b)
    {
        var sample=TextAt(parent,value,size,x,y,a,b);
        sample.GetComponent<LocalizedText>().UserContent=true;
        sample.supportRichText=false;
        sample.alignment=TextAnchor.MiddleCenter;
        sample.resizeTextForBestFit=true;
        sample.resizeTextMinSize=15;
        sample.resizeTextMaxSize=size;
        return sample;
    }

    static void TypefaceLabel(Text label,int face)
    {
        label.text=StickerFonts.Names[face];
        label.font=StickerFonts.Get(face);
        label.fontStyle=StickerFonts.Style(face);
    }

    void BuildTypefaceButton()
    {
        typefacePopup=null;
        var toggle=Hit("Sticker fonts",vinylText,.05f,.355f,.95f,.483f,()=>SetTypefacePopup(true));
        BoothSurface(toggle);
        selectedTypeface=VinylSample(toggle.transform,"",37,.057f,.053f,.812f,.947f);
        selectedTypeface.alignment=TextAnchor.MiddleLeft;
        typefaceArrow=Shape(toggle.transform,Mark.Right,BoothGold,.827f,.264f,.963f,.736f).rectTransform;
        typefaceArrow.localRotation=Quaternion.Euler(0,0,90);
    }

    void BuildTypefacePopup()
    {
        // The shield captures taps outside the list without forwarding them to the car.
        typefacePopup=Rect(page,"Typeface choices",0,0,1,1);
        var shield=Hit("Close fonts",typefacePopup,0,0,1,1,()=>SetTypefacePopup(false),Color.clear);
        shield.upper=shield.outline=Color.clear;
        shield.GetComponent<UiFeedback>().enabled=false;
        var right=Rect(typefacePopup,"Font menu",boothPanel.anchorMin.x,boothPanel.anchorMin.y,
            boothPanel.anchorMax.x,boothPanel.anchorMax.y);
        var popup=Panel(right,.036f,.49f,.964f,.984f,new Color32(9,11,15,255),16);
        popup.outline=BoothEdge;
        popup.raycastTarget=true;
        typefaceScroll=popup.gameObject.AddComponent<ScrollRect>();
        typefaceScroll.horizontal=false;
        typefaceScroll.vertical=true;
        typefaceScroll.movementType=ScrollRect.MovementType.Clamped;
        typefaceScroll.decelerationRate=.085f;
        typefaceScroll.scrollSensitivity=55;
        var viewport=Rect(popup.transform,"Font list",.026f,.024f,.943f,.976f);
        viewport.gameObject.AddComponent<RectMask2D>();
        typefaceScroll.viewport=viewport;
        int count=StickerFonts.Names.Length;
        typefaceOptions=new GridGraphic[count];
        typefaceLabels=new Text[count];
        var content=Rect(viewport,"Font names",0,1-count/TypefaceSlots,1,1);
        typefaceScroll.content=content;
        for(int i=0;i<count;i++)
        {
            int face=i;
            var button=Hit("Sticker font "+i,content,0,1-(i+.967f)/count,1,1-(i+.033f)/count,()=>{
                SetTypefacePopup(false);
                SetStickerFont(face);
            });
            typefaceOptions[i]=button;
            var label=VinylSample(button.transform,"",38,.052f,.025f,.948f,.975f);
            TypefaceLabel(label,i);
            typefaceLabels[i]=label;
        }
        var track=Shape(popup.transform,Mark.Card,BoothEdge,.961f,.04f,.975f,.96f);
        track.gameObject.SetActive(count>TypefaceSlots);
        typefacePosition=Shape(track.transform,Mark.Card,BoothGold,0,0,1,1).rectTransform;
        typefaceScroll.onValueChanged.AddListener(value=>ShowTypefacePosition(value.y));
    }

    void ShowTypefacePosition(float value)
    {
        float proportion=Mathf.Min(1,TypefaceSlots/typefaceOptions.Length);
        float bottom=Mathf.Clamp01(value)*(1-proportion);
        typefacePosition.anchorMin=new Vector2(0,bottom);
        typefacePosition.anchorMax=new Vector2(1,bottom+proportion);
    }

    void SetTypefacePopup(bool open)
    {
        typefaceArrow.localRotation=Quaternion.Euler(0,0,open?-90:90);
        if(!open)
        {
            if(typefacePopup)typefacePopup.gameObject.SetActive(false);
            return;
        }
        if(!typefacePopup)BuildTypefacePopup();
        typefacePopup.gameObject.SetActive(true);
        int face=CurrentSticker.font;
        int count=typefaceOptions.Length;
        for(int i=0;i<count;i++)
        {
            BoothSurface(typefaceOptions[i],i==face);
            typefaceLabels[i].color=i==face?(Color)BoothInk:White;
        }
        // Reveal the chosen font in the middle when reopening a long list.
        typefaceScroll.StopMovement();
        float travel=Mathf.Max(0,count-TypefaceSlots);
        float first=Mathf.Clamp(face-1.75f,0,travel);
        var list=typefaceScroll.content;
        list.anchorMin=new Vector2(0,1-(count-first)/TypefaceSlots);
        list.anchorMax=new Vector2(1,1+first/TypefaceSlots);
        list.anchoredPosition=Vector2.zero;
        ShowTypefacePosition(travel>0 ? 1-first/travel : 1);
    }
}
