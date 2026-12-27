using TMPro;
using UnityEngine;
using Mark=GridGraphic.Symbol;
using Art=BoothGraphic.Part;

public sealed partial class GameMenu
{
    RectTransform liveryRow,liveryDetail;
    GridGraphic plainCard,raceCard,plainCheck,raceCheck,numberPlate,numberStripe;
    TextMeshProUGUI plainTitle,raceTitle,smallNumber;
    BoothGraphic paintSwatch,paintSample;
    RectTransform teamPoster,plainPoster;
    GridGraphic posterBase,posterBand,posterTrim;
    TextMeshProUGUI posterNumber,posterName,posterCar,posterPaint,posterCoat;

    void BuildLiveryView()
    {
        bool en=L10n.English;
        liveryRow=Rect(page,"Livery choices",.022f,.028f,.712f,.182f);
        plainCard=Hit("Livery 0",liveryRow,0,0,.493f,1,()=>ChooseLivery(false));
        paintSwatch=BoothArt(plainCard.transform,Art.Gloss,White,.034f,.062f,.363f,.929f);
        plainTitle=Type(plainCard.transform,en?"PAINT ONLY":"МОЯ КРАСКА",32,.397f,.07f,.931f,.93f,
            White,true,TextAlignmentOptions.Left);
        plainCheck=Shape(plainCard.transform,Mark.Tick,BoothGold,.923f,.679f,.973f,.897f);

        raceCard=Hit("Livery 1",liveryRow,.507f,0,1,1,()=>ChooseLivery(true));
        numberPlate=Panel(raceCard.transform,.037f,.137f,.347f,.863f,Dark,7);
        numberPlate.skew=.21f;
        numberStripe=Shape(numberPlate.transform,Mark.Card,White,.68f,0,.941f,1);
        numberStripe.skew=.21f;
        numberStripe.radius=0;
        smallNumber=Type(numberPlate.transform,"",80,.074f,0,.664f,1,White,true);
        smallNumber.fontStyle=FontStyles.Italic;
        raceTitle=Type(raceCard.transform,"",36,.397f,.07f,.924f,.93f,White,true,TextAlignmentOptions.Left);
        raceTitle.fontStyle=FontStyles.Italic;
        raceCheck=Shape(raceCard.transform,Mark.Tick,BoothGold,.923f,.679f,.973f,.897f);

        liveryDetail=Rect(boothPanel,"Livery preview",.056f,.049f,.944f,.875f);
        plainPoster=Rect(liveryDetail,"Selected paint",0,0,1,1);
        paintSample=BoothArt(plainPoster,Art.Gloss,White,0,.378f,1,.939f);
        posterCoat=Type(plainPoster,"",38,0,.239f,1,.378f,White,true);
        posterPaint=Type(plainPoster,"",31,0,.146f,1,.247f,Silver);

        teamPoster=Rect(liveryDetail,"Team number",0,0,1,1);
        posterBase=Panel(teamPoster,0,.272f,1,1,Dark,14);
        var face=posterBase.transform;
        posterBand=Shape(face,Mark.Card,White,.013f,.071f,.987f,.403f);
        posterBand.radius=0;
        posterBand.skew=.94f;
        posterTrim=Shape(face,Mark.Stripes,White,.068f,.838f,.287f,.934f);
        posterName=Type(face,"",48,.062f,.642f,.938f,.818f,White,true,TextAlignmentOptions.Left);
        posterName.fontStyle=FontStyles.Italic;
        // The number sits on a contrasting plate even for the white and cream liveries.
        var plate=Panel(face,.081f,.196f,.919f,.621f,BoothInk,6);
        plate.skew=.19f;
        posterNumber=Type(plate.transform,"",194,.085f,0,.915f,1,White,true);
        posterNumber.fontStyle=FontStyles.Italic;
        posterCar=Type(teamPoster,"",32,.022f,.072f,.978f,.212f,White,true);
    }

    static void HighlightLivery(GridGraphic card,TextMeshProUGUI label,GridGraphic check,bool selected)
    {
        BoothSurface(card);
        card.outline=selected?BoothGold:BoothEdge;
        card.stroke=selected?4:1.75f;
        card.SetVerticesDirty();
        check.enabled=selected;
        label.color=selected?(Color)BoothGold:White;
    }

    void RefreshLiveryView()
    {
        HighlightLivery(plainCard,plainTitle,plainCheck,!boothLivery);
        HighlightLivery(raceCard,raceTitle,raceCheck,boothLivery);
        teamPoster.gameObject.SetActive(boothLivery);
        plainPoster.gameObject.SetActive(!boothLivery);
        Color primary=RaceLivery.Primary[boothCar],secondary=RaceLivery.Secondary[boothCar];
        Color text=primary.grayscale>.63f?(Color)BoothInk:White;
        numberPlate.color=numberPlate.upper=primary;
        numberStripe.color=numberStripe.upper=secondary;
        smallNumber.color=posterName.color=text;
        smallNumber.text=posterNumber.text=RaceLivery.Numbers[boothCar];
        raceTitle.text=posterName.text=RaceLivery.Names[boothCar];
        posterCar.text=DriverGarage.Names[boothCar].ToUpperInvariant();
        posterBase.color=Color.Lerp(primary,Color.black,.17f);
        posterBase.upper=primary;
        posterBand.color=posterBand.upper=secondary;
        posterTrim.color=secondary;

        var finish=boothFinishes[boothPaint.Coat];
        paintSwatch.part=paintSample.part=finish.art.part;
        paintSwatch.color=paintSample.color=boothPaint.Paint;
        paintSwatch.SetVerticesDirty();
        paintSample.SetVerticesDirty();
        posterCoat.text=finish.label.text;
        posterPaint.text="#"+ColorUtility.ToHtmlStringRGB(boothPaint.Paint);
    }
}
