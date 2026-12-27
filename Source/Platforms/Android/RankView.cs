using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed partial class GameMenu
{
    static Texture2D rankAtlas;
    GameObject rankPopup;

    void RankBadge(RectTransform slot,int tier)
    {
        if(!rankAtlas)rankAtlas=Resources.Load<Texture2D>("UI/DriverRanks");
        if(!rankAtlas)
        {
            Type(slot,(tier+1).ToString(),34,0,0,1,1,Gold,true);
            return;
        }
        var badge=Rect(slot,"Driver badge",0,0,1,1).gameObject.AddComponent<RawImage>();
        badge.raycastTarget=false;
        badge.texture=rankAtlas;
        // The 4 x 2 sheet reads from the upper left. Keep mip sampling inside each cell.
        const float pad=.01f;
        badge.uvRect=new UnityEngine.Rect((tier%4+pad)*.25f,(1-tier/4+pad)*.5f,
            (1-2*pad)*.25f,(1-2*pad)*.5f);
        var fit=badge.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode=AspectRatioFitter.AspectMode.FitInParent;
        fit.aspectRatio=1;
    }

    static void RankTap(RectTransform area,UnityAction click,bool feedback=true)
    {
        var bg=area.gameObject.AddComponent<Image>();
        bg.color=Color.clear;
        var button=area.gameObject.AddComponent<Button>();
        button.targetGraphic=bg;
        if(feedback)area.gameObject.AddComponent<UiFeedback>();
        button.onClick.AddListener(UiSounds.Click);
        button.onClick.AddListener(click);
    }

    void BuildRankButton()
    {
        // The button is a sibling of the nickname input, so it cannot open the keyboard.
        var button=Rect(page,"Driver rank",.582f,.909f,.63f,1);
        RankTap(button,ShowRankPopup);
        RankBadge(Rect(button,"Rank emblem",.075f,.096f,.925f,.904f),DriverRank.Tier);
    }

    bool CloseRankPopup()
    {
        if(!rankPopup)return false;
        if(showroom)showroom.ShowModelName(true);
        rankPopup.SetActive(false);
        if(Application.isPlaying)Destroy(rankPopup);else DestroyImmediate(rankPopup);
        rankPopup=null;
        return true;
    }

    void ShowRankPopup()
    {
        if(rankPopup || GameFlow.Loading)return;
        if(showroom)showroom.ShowModelName(false);
        bool en=L10n.English;
        int tier=DriverRank.Tier, points=DriverRank.Points;
        bool last=tier==DriverRank.Count-1;
        int goal=DriverRank.Required(last?tier:tier+1);
        var root=Rect(page,"Rank popup",0,0,1,1);
        rankPopup=root.gameObject;
        RankTap(Rect(root,"Dismiss rank",-1,-1,2,2),()=>CloseRankPopup(),false);
        var panel=Panel(root,.409f,.545f,.803f,.879f,new Color32(13,15,19,255),19);
        panel.raycastTarget=true;
        panel.upper=new Color32(35,38,43,255);
        panel.outline=new Color32(96,100,104,235);
        var p=panel.transform;
        var close=Rect(p,"Close rank",.87f,.754f,1,1);
        RankTap(close,()=>CloseRankPopup());
        Type(close,"×",45,0,0,1,1,Silver);
        RankBadge(Rect(p,"Current rank",.032f,.592f,.217f,.957f),tier);
        Type(p,(en?"RANK  ":"РАНГ  ")+(tier+1)+" / "+DriverRank.Count,
            23,.244f,.793f,.86f,.943f,Gold,true,TextAlignmentOptions.Left);
        Type(p,DriverRank.Title(tier).ToUpperInvariant(),41,.242f,.60f,.89f,.819f,
            White,true,TextAlignmentOptions.Left);

        var rail=Panel(p,.052f,.526f,.948f,.557f,new Color32(70,74,80,255),6);
        rail.outline=Color.clear;
        float progress=last?1:points/(float)goal;
        if(progress>0)
        {
            var fill=Panel(rail.transform,0,0,progress,1,Gold,6);
            fill.outline=Color.clear;
        }
        Type(p,last?points+(en?" PTS":" ОЧКОВ"):points+" / "+goal+(en?" PTS":" ОЧКОВ"),
            25,.051f,.365f,.493f,.51f,White,true,TextAlignmentOptions.Left);
        if(last)
        {
            Type(p,en?"MAX RANK":"ВЫСШИЙ РАНГ",25,.5f,.365f,.95f,.51f,
                Gold,true,TextAlignmentOptions.Right);
            Type(p,en?"All seven ranks earned":"Все семь рангов получены",29,.04f,.072f,.96f,.32f,Silver);
        }
        else
        {
            int left=goal-points;
            Type(p,en?left+" PTS TO GO":"ОСТАЛОСЬ "+left,25,.5f,.365f,.948f,.51f,
                Gold,true,TextAlignmentOptions.Right);
            RankBadge(Rect(p,"Next rank",.044f,.058f,.17f,.317f),tier+1);
            Type(p,(en?"Next  ·  ":"Далее  ·  ")+DriverRank.Title(tier+1),28,.19f,.184f,.955f,.332f,
                White,true,TextAlignmentOptions.Left);
            Type(p,en?"Finish a race. +10 per lap, +10 for a win.":"Финишируй в гонке. +10 за круг, +10 за победу.",
                24,.19f,.046f,.955f,.188f,Silver,false,TextAlignmentOptions.Left);
        }
        if(Application.isPlaying)panel.gameObject.AddComponent<UiPageMotion>().Play();
    }
}
