using UnityEngine;
using UnityEngine.UI;
public sealed class RaceFeedback:MonoBehaviour
{
    SpeedwayRace race;CarController car;CanvasGroup group;Text popup;RadialDraftLines lines;Canvas windCanvas;
    float nextPopup,hidePopup,draftHeld,shownAt;
    int activePoints, awardFrame = -1;
    bool rewarded;
    RectTransform banner,meter,safeArea;
    ParticleSystem wind;CarAerodynamics previousLeader;
    void Start()
    {
        race=GetComponent<SpeedwayRace>();car=race.car;
        var root=new GameObject("Race feedback",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));root.transform.SetParent(transform,false);
        root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.GetComponent<Canvas>().sortingOrder=11;
        var scale=root.GetComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1600,900);scale.matchWidthOrHeight=1;
        group=root.GetComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
        var area=Box(root.transform,"Feedback safe area",Vector2.zero,Vector2.zero);
        area.anchorMin=Vector2.zero;area.anchorMax=Vector2.one;
        safeArea=area;
        var slot=Box(area,"Notification position",new Vector2(530,72),Vector2.zero);
        slot.anchorMin=slot.anchorMax=new Vector2(.5f,.795f);
        HudLayout.Bind(slot,"events");
        BuildBanner(slot);
        var radial=new GameObject("Radial draft wind",typeof(RectTransform)).GetComponent<RectTransform>();radial.SetParent(transform,false);windCanvas=radial.gameObject.AddComponent<Canvas>();windCanvas.renderMode=RenderMode.ScreenSpaceOverlay;windCanvas.sortingOrder=9;var windScale=radial.gameObject.AddComponent<CanvasScaler>();windScale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;windScale.referenceResolution=new Vector2(1600,900);windScale.matchWidthOrHeight=1;radial.anchorMin=Vector2.zero;radial.anchorMax=Vector2.one;radial.offsetMin=radial.offsetMax=Vector2.zero;radial.SetAsFirstSibling();var meshRect=new GameObject("Wind streak mesh",typeof(RectTransform)).GetComponent<RectTransform>();meshRect.SetParent(radial,false);meshRect.anchorMin=Vector2.zero;meshRect.anchorMax=Vector2.one;meshRect.offsetMin=meshRect.offsetMax=Vector2.zero;lines=meshRect.gameObject.AddComponent<RadialDraftLines>();
        race.ManeuverCompleted += ManeuverCallout;
        if(car.PackEffects)car.PackEffects.Feedback+=PackCallout;
    }
    void Update()
    {
        if(!car)return;
        HudLayout.SafeArea(safeArea);
        float draft=car.Aerodynamics?car.Aerodynamics.EffectiveDraft:0;
        draftHeld=draft>.3f && race.RacingActive?draftHeld+Time.deltaTime:0;
        if(draftHeld>.45f && !rewarded && Time.time>=hidePopup){Show("СЛИПСТРИМ");rewarded=true;}
        if(draft<.05f)rewarded=false;
        AnimateBanner();
        windCanvas.enabled = race.FeedbackVisible && PresentationSettings.Particles;
        lines.Boost = car.PackEffects ? car.PackEffects.Burst : 0f;
        lines.Intensity = windCanvas.enabled ? Mathf.Clamp01(draft*.85f + lines.Boost*.75f + Mathf.InverseLerp(310,345,car.GetSpeedKmh())*.12f) : 0;
        var leader = windCanvas.enabled && car.Aerodynamics ? car.Aerodynamics.Leader : null;
        if(leader!=previousLeader){if(wind)Destroy(wind.gameObject);wind=null;previousLeader=leader;}
        if(leader && draft>.1f && !wind)
        {
            var go=new GameObject("Draft roof wind");go.transform.SetParent(leader.transform,false);go.transform.localPosition=new Vector3(0,1.3f,-1.7f);go.transform.localRotation=Quaternion.Euler(0,180,0);
            wind=go.AddComponent<ParticleSystem>();wind.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=wind.main;main.startLifetime=.25f;main.startSpeed=16;main.startSize=.018f;main.startColor=new Color(1,1,1,.18f);main.maxParticles=24;main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=wind.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(1.5f,.3f,.1f);
            SmokeVisuals.Bind(wind);var renderer=go.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=8;wind.Play();
        }
        if(wind){var emission=wind.emission;emission.rateOverTime=race.RacingActive?draft*24:0;}
    }
    static RectTransform Box(Transform root,string name,Vector2 size,Vector2 offset)
    {
        var box=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(root,false);
        box.sizeDelta=size;
        box.anchoredPosition=offset;
        return box;
    }
    // At 72 units high reserve the ends for the stripes and pictogram, including text margins.
    const float BannerHeight = 72f, MinWidth = 390f, MaxWidth = 650f;
    const float LabelPadding = 160f, TextScale = .89f, Duration = 2.05f;
    RaceBannerGraphic plate;
    string activeText;
    bool english;

    void BuildBanner(Transform root)
    {
        banner=Box(root,"Race banner",new Vector2(MinWidth,BannerHeight),Vector2.zero);
        banner.anchorMin=banner.anchorMax=Vector2.one*.5f;
        plate=banner.gameObject.AddComponent<RaceBannerGraphic>();
        plate.raycastTarget=false;

        var label=Box(banner,"Event",new Vector2(0,64),new Vector2(-5.7f,3));
        popup=label.gameObject.AddComponent<Text>();
        popup.font=Resources.Load<Font>("ExoHeavy")??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        popup.fontSize=42;
        popup.fontStyle=FontStyle.Italic;
        popup.horizontalOverflow=HorizontalWrapMode.Overflow;
        popup.alignment=TextAnchor.MiddleCenter;
        popup.raycastTarget=false;

        meter=Box(banner,"Time",Vector2.zero,new Vector2(11.59f,6.18f));
        meter.anchorMin=meter.anchorMax=Vector2.zero;
        meter.pivot=new Vector2(0,.5f);
        var fill=meter.gameObject.AddComponent<Image>();
        fill.color=new Color32(255,191,18,255);
        fill.raycastTarget=false;
        group.alpha=0;
    }
    void ManeuverCallout(ManeuverBonus.Kind kind, int points)
    {
        if (points == 0)
        {
            if (kind == ManeuverBonus.Kind.NearMiss) Callout("+ВПРИТИРКУ");
            return;
        }
        string text = kind switch
        {
            ManeuverBonus.Kind.Bump => "ТОЛЧОК В БАМПЕР!",
            ManeuverBonus.Kind.Slingshot => "СЛИНГШОТ!",
            ManeuverBonus.Kind.NearMiss => "+ВПРИТИРКУ",
            _ => "СЛИПСТРИМ"
        };
        awardFrame = Time.frameCount;
        Show(text, points);
    }

    void PackCallout(string text)
    {
        if(race.RacingActive && awardFrame != Time.frameCount) Show(text);
    }
    void Callout(string text)
    {
        if(Time.time<nextPopup || Time.time<shownAt+.5f)return;
        nextPopup=Time.time+FeatureConfig.Shared.popupCooldown;
        Show(text);
    }
    void Show(string text, int points = 0)
    {
        // Choose the pictogram before translation. Both languages share the same artwork.
        plate.SetEvent(text switch
        {
            "СЛИНГШОТ!" => RaceBannerGraphic.Event.Slingshot,
            "+ВПРИТИРКУ" => RaceBannerGraphic.Event.NearMiss,
            "ТОЛЧОК В БАМПЕР!" => RaceBannerGraphic.Event.Bump,
            _ => RaceBannerGraphic.Event.Draft
        });
        activeText=text;
        activePoints=points;
        LayoutBanner();
        shownAt=Time.time;
        hidePopup=shownAt+Duration;
    }
    void LayoutBanner()
    {
        english=L10n.English;
        string caption = L10n.T(activeText);
        popup.text = activePoints > 0 ? caption.TrimStart('+') + "  +" + activePoints : caption;
        float naturalWidth=Mathf.Max(1f,popup.preferredWidth);
        float width=Mathf.Clamp(naturalWidth*TextScale+LabelPadding,MinWidth,MaxWidth);
        float scale=Mathf.Min(TextScale,(width-LabelPadding)/naturalWidth);
        popup.rectTransform.sizeDelta=new Vector2(naturalWidth+4,64);
        popup.rectTransform.localScale=new Vector3(scale,1,1);
        banner.sizeDelta=new Vector2(width,BannerHeight);
        meter.sizeDelta=new Vector2(width-41.66f,3.76f);
    }
    void AnimateBanner()
    {
        float left=hidePopup-Time.time;
        if(!race.FeedbackVisible || left<=0){group.alpha=0;return;}
        if(english!=L10n.English)LayoutBanner();
        float enter=Mathf.Clamp01((Time.time-shownAt)/.14f);
        float exit=Mathf.Clamp01(left/.24f);
        group.alpha=enter*exit;
        banner.anchoredPosition=new Vector2(-55*(1-enter)*(1-enter),12*(1-exit));
        banner.localScale=Vector3.one*(1+.055f*Mathf.Sin(enter*Mathf.PI));
        meter.localScale=new Vector3(Mathf.Clamp01(left/Duration),1,1);
    }
    void OnDestroy()
    {
        if (race) race.ManeuverCompleted -= ManeuverCallout;
        if (car && car.PackEffects) car.PackEffects.Feedback -= PackCallout;
        if (wind) Destroy(wind.gameObject);
    }
}


