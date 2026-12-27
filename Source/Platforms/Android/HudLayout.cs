using UnityEngine;
using UnityEngine.UI;

public static class HudLayout
{
    public static string T(string ru,string en)=>L10n.English?en:ru;

    public static void SafeArea(RectTransform area)
    {
        if(Screen.width<=0 || Screen.height<=0)return;
        var safe=Screen.safeArea;
        area.anchorMin=new Vector2(safe.xMin/Screen.width,safe.yMin/Screen.height);
        area.anchorMax=new Vector2(safe.xMax/Screen.width,safe.yMax/Screen.height);
    }

    public static MobileButtonLayout Bind(RectTransform target,string id)
    {
        var item=target.gameObject.AddComponent<MobileButtonLayout>();
        item.Initialize("HUD."+id,target);
        return item;
    }

    public static RectTransform Slot(RectTransform parent,string id,Vector2 anchor,Vector2 position,Vector2 size)
    {
        var r=new GameObject("HUD "+id,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false);
        r.anchorMin=r.anchorMax=r.pivot=anchor;
        r.sizeDelta=size;r.anchoredPosition=position;
        Bind(r,id);
        return r;
    }

    static Text Label(RectTransform container,string value,int size)
    {
        var t=new GameObject("Readout",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
        t.rectTransform.SetParent(container,false);
        t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;
        t.rectTransform.offsetMin=t.rectTransform.offsetMax=Vector2.zero;
        t.font=Resources.Load<Font>("ExoHeavy");
        t.fontSize=size;t.fontStyle=FontStyle.Italic;t.alignment=TextAnchor.MiddleCenter;
        t.raycastTarget=false;t.supportRichText=true;t.text=value;
        return t;
    }

    static void Frame(RectTransform slot)
    {
        var g=slot.gameObject.AddComponent<GridGraphic>();
        g.symbol=GridGraphic.Symbol.Card;g.radius=9;
        g.color=new Color32(9,14,24,239);g.upper=new Color32(35,44,61,239);
        g.outline=new Color32(158,174,197,170);
    }

    public static RectTransform GridSlot(RectTransform parent)=>
        Slot(parent,"grid",new(.5f,1),new(0,-18),new(462,97));
    public static RectTransform LightsSlot(RectTransform parent)=>
        Slot(parent,"lights",new(.5f,1),new(0,-105),new(256,163));

    public static void Preview(RectTransform parent)
    {
        var grid=GridSlot(parent);
        grid.gameObject.AddComponent<Image>().color=Color.clear;
        var position=new GameObject("Grid position",typeof(RectTransform)).GetComponent<RectTransform>();
        position.SetParent(grid,false);
        position.anchorMin=position.anchorMax=position.pivot=new Vector2(.5f,1);
        position.sizeDelta=new Vector2(462,60);
        Frame(position);Label(position,T("РЯД 2 · СЛЕВА · 15 М","ROW 2 · LEFT · 15 M"),26);
        var lights=LightsSlot(parent);
        lights.gameObject.AddComponent<Image>().color=Color.clear;
        new GameObject("Preview lights").AddComponent<StartSignal>().Build(lights,true);
        new RaceReadouts(parent, null);
        var events=Slot(parent,"events",new(.5f,.795f),Vector2.zero,new(530,72));
        events.pivot=Vector2.one*.5f;
        var card=new GameObject("Slipstream",typeof(RectTransform),typeof(RaceBannerGraphic)).GetComponent<RectTransform>();
        card.SetParent(events,false);card.sizeDelta=new Vector2(396,72);
        card.GetComponent<RaceBannerGraphic>().SetEvent(RaceBannerGraphic.Event.Draft);
        Label(card,L10n.T("СЛИПСТРИМ"),36);
    }
}
