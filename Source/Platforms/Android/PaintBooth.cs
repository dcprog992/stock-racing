using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Finish=DriverGarage.Finish;
using Mark=GridGraphic.Symbol;

public sealed partial class GameMenu
{
    // One edit session for all cars. Neither swapping previews nor dragging writes preferences.
    readonly Finish?[] boothDrafts=new Finish?[DriverGarage.Names.Length];
    readonly RimChoice?[] rimDrafts=new RimChoice?[DriverGarage.Names.Length];
    readonly int?[] spoilerDrafts=new int?[DriverGarage.Names.Length];
    int boothSpoiler;
    readonly KitSelection?[] kitDrafts=new KitSelection?[DriverGarage.Names.Length];
    KitSelection boothKit;
    int kitCategory;
    int kitChoice=>kitCategory==0?boothSpoiler:boothKit[kitCategory];
    RimChoice boothRimsDraft;
    int boothTab,boothTire;
    bool rimMode=>boothTab==1;
    bool wheelFocused;
    ShowroomDrag boothDrag;
    Color32 ActivePaint=>boothTab==3 ? CurrentSticker?.ink ?? new Color32(255,255,255,255) : rimMode ? boothRimsDraft.DisplayColor(boothCar) : boothPaint.Paint;
    int boothCar;
    Finish boothPaint;
    BoothPicker picker;
    InputField paintCode;
    GridGraphic codeChip;
    Coroutine boothNotice;

    void ShowGarage()
    {
        if(!showroom)return;
        Begin("garage");
        quote.ImportInstalledOnce();
        committing = false;
        System.Array.Clear(boothDrafts,0,boothDrafts.Length);
        System.Array.Clear(rimDrafts,0,rimDrafts.Length);
        System.Array.Clear(tireDrafts,0,tireDrafts.Length);
        System.Array.Clear(spoilerDrafts,0,spoilerDrafts.Length);
        System.Array.Clear(kitDrafts,0,kitDrafts.Length);
        kitCategory=0;
        System.Array.Clear(stickerDrafts,0,stickerDrafts.Length);
        boothTab=0;
        repairPanel=repairSummary=null;
        serviceState=null;
        wheelFocused=false;
        var area=Rect(page,"Inspect car",0,.296f,.727f,.89f);
        area.gameObject.AddComponent<Image>().color=Color.clear;
        boothDrag=area.gameObject.AddComponent<ShowroomDrag>();
        boothDrag.room=showroom;
        waitLabel=Type(area,"ЗАГРУЗКА",28,.25f,.42f,.75f,.6f,Gold,true);
        waitLabel.enabled=showroom.Loading;
        BuildBoothView();
        Visit(DriverGarage.Selected);
    }
    void Visit(int id)
    {
        boothCar=id;
        serviceState=GarageRepairs.Read(id);
        serviceSelection=0;
        bodyPage=serviceState.Cost(GarageRepairs.RunningGear)==0 && serviceState.Cost()>0;
        boothPaint=boothDrafts[id]??DriverGarage.ReadFinish(id);
        boothRimsDraft=rimDrafts[id]??RimChoice.Read(id);
        UpdateBoothModel(id);
        boothTire=tireDrafts[id]??WheelSet.ReadTire(id);
        boothSpoiler=spoilerDrafts[id]??SpoilerSet.Read(id);
        boothKit=kitDrafts[id]??KitSelection.Read(id);
        stickerDrafts[id]??=CarStickers.Read(id);
        LoadLayers();
        showroom.PreviewVehicle(serviceState,boothPaint,boothRimsDraft,boothTire,stickerDrafts[id],boothSpoiler,boothKit);
        RenderChoice();
    }
    void BoothCycle(int step)=>Visit(DriverGarage.Adjacent(boothCar,step));
    void BoothCamera()
    {
        wheelFocused=false;
        showroom.ResetView();
        RenderChoice();
    }
    void ToggleWheelFocus()
    {
        if(!rimMode && boothTab!=2)return;
        wheelFocused=!wheelFocused;
        showroom.FocusWheel(wheelFocused);
        RenderChoice();
    }
    void SetBoothTab(int tab)
    {
        if(boothTab==tab)return;
        showroom.RepairView=tab==6;
        bool leavingStickers=boothTab==3;
        boothTab=tab;
        shownCost=-1;
        pendingKind=-1;
        draggedSticker=null;
        boothDrag.tapPrint=tab==3 ? TapBody : null;
        boothDrag.grabPrint=tab==3 ? GrabSticker : null;
        boothDrag.movePrint=tab==3 ? MoveSticker : null;
        showroom.VinylMode(tab==3);
        showroom.KitMode(tab==5?kitCategory:-1);
        if(tab==6 && wheelFocused)showroom.FocusWheel(false);
        if(tab==3 || tab==5 || tab==6)wheelFocused=false;
        if(!leavingStickers && wheelFocused && (tab==0 || tab==4))BoothCamera();
        else RenderChoice();
    }
    bool boothLivery=>stickerDrafts[boothCar].livery;
    void ChooseKitCategory(int part)
    {
        if(boothTab!=5 || kitCategory==part)return;
        kitCategory=part;
        showroom.KitMode(part);
        RefreshSpoilerView();
    }
    void ChooseKit(int design)
    {
        if(boothTab!=5 || kitChoice==design)return;
        if(kitCategory==0)
        {
            boothSpoiler=design;
            spoilerDrafts[boothCar]=design;
            showroom.PreviewSpoiler(design);
        }
        else
        {
            boothKit=boothKit.With(kitCategory,design);
            kitDrafts[boothCar]=boothKit;
            showroom.PreviewKit(boothKit);
        }
        RefreshSpoilerView();
        UpdateQuote();
    }
    void ChooseLivery(bool use)
    {
        if(boothLivery==use)return;
        stickerDrafts[boothCar].livery=use;
        UpdateSticker();
    }
    void ChooseTire(int design)
    {
        if(Page!="garage" || boothTab!=2)return;
        boothTire=design;
        tireDrafts[boothCar]=design;
        showroom.PreviewTire(design);
        RenderChoice();
    }
    void ChooseRim(int design)=>PreviewRim(boothRimsDraft.WithDesign(design));
    void ChooseSpacer(int mm)
    {
        var choice=boothRimsDraft.WithSpacer(mm);
        if(choice.Spacer!=boothRimsDraft.Spacer)PreviewRim(choice,true,true);
    }
    void PreviewRim(RimChoice draft,bool wheel=false,bool typing=false)
    {
        if(Page!="garage" || !rimMode)return;
        boothRimsDraft=draft;
        rimDrafts[boothCar]=draft;
        showroom.PreviewRim(draft);
        RenderChoice(wheel,typing);
    }
    void ChooseCoat(int coat)=>Preview(new Finish(boothPaint.Paint,coat),painting:false);
    void ChooseColor(Color32 paint,bool wheel=false,bool typing=false)
    {
        if(boothTab==3)
        {
            if(CurrentSticker==null)return;
            CurrentSticker.ink=paint;
            showroom.PreviewStickers(stickerDrafts[boothCar]);
            RenderChoice(wheel,typing);
        }
        else if(rimMode)PreviewRim(boothRimsDraft.WithColor(paint),wheel,typing);
        else Preview(new Finish(paint,boothPaint.Coat),wheel,typing);
    }
    void ResetBooth()
    {
        if(boothTab==3)ChooseColor(Color.white);
        else if(rimMode)PreviewRim(default);
        else Preview(DriverGarage.Factory(boothCar));
    }
    void Preview(Finish draft,bool wheel=false,bool typing=false,bool painting=true)
    {
        if(Page!="garage")return;
        boothPaint=draft;
        if(boothLivery && painting)
        {
            stickerDrafts[boothCar].livery=false;
            showroom.PreviewStickers(stickerDrafts[boothCar]);
        }
        boothDrafts[boothCar]=draft;
        showroom.PreviewPaint(draft);
        RenderChoice(wheel,typing);
    }
    bool updatingHex;
    void RefreshHex()
    {
        updatingHex=true;
        try { paintCode.SetTextWithoutNotify(ColorUtility.ToHtmlStringRGB(ActivePaint)); }
        finally { updatingHex=false; }
    }
    void RenderChoice(bool wheel=false,bool typing=false)
    {
        var paint=ActivePaint;
        if(!wheel)picker.SetPaint(paint);
        if(!typing)RefreshHex();
        codeChip.color=codeChip.upper=paint;
        RefreshBoothView(paint,boothPaint.Coat,boothRimsDraft.Design,!boothRimsDraft.Painted);
        UpdateQuote();
        RefreshRepairTab();
    }
    void CommitBooth()
    {
        if (Page != "garage" || committing) return;
        int displayed = shownCost;
        UpdateQuote();
        // Never charge a changed total, and never save a subset of a rejected order.
        if (displayed != quote.Total || !quote.TryPurchase()) return;
        committing = true;
        for(int i=0;i<rimDrafts.Length;i++)
        {
            if(rimDrafts[i].HasValue)rimDrafts[i].Value.Store(i);
            if(tireDrafts[i].HasValue)WheelSet.StoreTire(i,tireDrafts[i].Value);
            if(spoilerDrafts[i].HasValue)SpoilerSet.Store(i,spoilerDrafts[i].Value);
            if(kitDrafts[i].HasValue)kitDrafts[i].Value.Store(i);
            stickerDrafts[i]?.Store(i);
        }
        DriverGarage.ApplyFinishes(boothCar,boothDrafts);
        CloseBooth();
    }
    void CancelBooth()=>CloseBooth();
    void CloseBooth()
    {
        if(boothNotice!=null)StopCoroutine(boothNotice);
        boothNotice=null;
        ShowHome();
        showroom.ShowCar();
    }
    GameObject boothMessage;
    void BoothSoon(string label)=>BoothToast(label+(L10n.English?"  /  COMING SOON":"  /  СКОРО"));
    void BoothToast(string message)
    {
        if(boothNotice!=null)StopCoroutine(boothNotice);
        if(!boothMessage)
        {
            boothMessage=Panel(page,.225f,.783f,.53f,.866f,new Color32(16,18,22,244)).gameObject;
            Type(boothMessage.transform,"",26,.035f,.04f,.965f,.96f,Gold,true);
        }
        boothMessage.GetComponentInChildren<TextMeshProUGUI>(true).text=message;
        boothMessage.SetActive(true);
        boothNotice=StartCoroutine(HideBoothMessage());
    }
    System.Collections.IEnumerator HideBoothMessage()
    {
        yield return new WaitForSecondsRealtime(1.7f);
        if(boothMessage)boothMessage.SetActive(false);
        boothNotice=null;
    }
    void MakeBoothPicker(Transform parent,float x,float y,float a,float b)
    {
        picker=Rect(parent,"Color wheel",x,y,a,b).gameObject.AddComponent<BoothPicker>();
        picker.Changed=c=>ChooseColor(c,true);
    }
    void MakeBoothHex(Transform parent,float x,float y,float a,float b)
    {
        var g=Panel(parent,x,y,a,b,new Color32(10,12,16,246),11);
        g.name="HEX";g.raycastTarget=true;
        var row=g.transform;
        codeChip=Shape(row,Mark.Card,White,.034f,.17f,.159f,.83f);
        codeChip.radius=8;codeChip.outline=BoothEdge;
        Type(row,"#",34,.174f,0,.257f,1,Silver);
        var text=TextAt(row,"",35,.26f,.015f,.79f,.985f);
        text.GetComponent<LocalizedText>().UserContent=true;
        text.supportRichText=false;text.font=Resources.Load<Font>("ExoSemi");
        text.horizontalOverflow=HorizontalWrapMode.Overflow;
        text.resizeTextForBestFit=true;text.resizeTextMinSize=20;text.resizeTextMaxSize=35;
        text.alignment=TextAnchor.MiddleLeft;
        var pen=Shape(row,Mark.Card,Silver,.865f,.26f,.9f,.76f);
        pen.rectTransform.localRotation=Quaternion.Euler(0,0,-43);
        var line=Shape(row,Mark.Card,Silver,.838f,.195f,.945f,.24f);
        line.radius=0;
        paintCode=row.gameObject.AddComponent<InputField>();
        paintCode.targetGraphic=g;paintCode.textComponent=text;
        paintCode.characterLimit=6;
        paintCode.onValidateInput=(s,i,c)=>System.Uri.IsHexDigit(c)?char.ToUpperInvariant(c):'\0';
        paintCode.onValueChanged.AddListener(value=>{
            if(!updatingHex && value.Length==6 && ColorUtility.TryParseHtmlString("#"+value,out var c))
                ChooseColor(c,false,true);
        });
        paintCode.onEndEdit.AddListener(value=>{
            if(Page!="garage" || !paintCode)return;
            if(value.Length!=6)BoothToast(L10n.English?"ENTER 6 HEX DIGITS":"ВВЕДИ 6 ЗНАКОВ HEX");
            RefreshHex();
        });
    }
}
