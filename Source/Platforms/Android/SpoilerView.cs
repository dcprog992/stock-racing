using TMPro;
using UnityEngine;
using Art=BoothGraphic.Part;
using Mark=GridGraphic.Symbol;

public sealed partial class GameMenu
{
    // Keep saved category IDs separate from their position in the tab strip.
    static readonly int[] KitCategoryIds={0,1,2,6};
    static readonly Art[][] KitProfiles={
        new[]{Art.FactoryTail,Art.Apex,Art.Lip,Art.Bridge,Art.GT},
        new[]{Art.PlainArch,Art.BoltArch,Art.WideArch},
        new[]{Art.PlainFront,Art.Splitter,Art.Canards},
        new[]{Art.EmptyMirror,Art.Dice,Art.Tree}
    };
    static readonly string[][] KitNamesRu={
        new[]{"ЗАВОДСКОЙ","A01 APEX","A02 LIP","A03 BRIDGE","A04 GT"},
        new[]{"ШТАТНЫЕ","НА ЗАКЛЁПКАХ","ШИРОКИЕ В ЦВЕТ"},
        new[]{"ШТАТНЫЙ","СПЛИТТЕР","С КАНАРДАМИ"},
        new[]{"БЕЗ АКСЕССУАРА","ИГРАЛЬНЫЕ КОСТИ","ЁЛОЧКА"}
    };
    static readonly string[][] KitNamesEn={
        new[]{"STOCK","A01 APEX","A02 LIP","A03 BRIDGE","A04 GT"},
        new[]{"STOCK","BOLT-ON FLARES","PAINTED FLARES"},
        new[]{"STOCK","SPLITTER","CANARDS"},
        new[]{"NONE","HANGING DICE","PINE TREE"}
    };
    readonly BoothChoice[] kitTabs=new BoothChoice[KitProfiles.Length];
    readonly BoothChoice[] spoilerChoices=new BoothChoice[5],kitChoices=new BoothChoice[3];
    RectTransform spoilerRow,wingOptions,partOptions;
    int displayedCategory;

    void BuildSpoilerView()
    {
        var tray=Panel(page,.022f,.014f,.978f,.186f,new Color32(13,16,21,245),17);
        tray.upper=new Color32(34,39,47,242);
        tray.name="Body kit controls";
        spoilerRow=tray.rectTransform;
        var titles=L10n.English
            ?new[]{"SPOILERS","FENDERS","FRONT BUMPER","INTERIOR"}
            :new[]{"СПОЙЛЕРЫ","КРЫЛЬЯ","ПЕРЕДНИЙ БАМПЕР","САЛОН"};
        float[] stops={0,.24f,.46f,.78f,1};
        Shape(spoilerRow,Mark.Card,BoothEdge,.012f,.544f,.988f,.554f);
        for(int i=0;i<titles.Length;i++)
        {
            int category=KitCategoryIds[i];
            var tab=Hit("Kit category "+category,spoilerRow,stops[i],.554f,stops[i+1],1,
                ()=>ChooseKitCategory(category),Color.clear);
            tab.upper=tab.outline=Color.clear;
            kitTabs[i]=new BoothChoice{
                button=tab,
                label=Type(tab.transform,titles[i],28,.035f,.04f,.965f,.99f,Silver,true),
                tick=Shape(tab.transform,Mark.Card,BoothGold,.162f,0,.838f,.054f)
            };
        }
        wingOptions=BuildKitOptions("Spoiler ",spoilerChoices);
        partOptions=BuildKitOptions("Kit ",kitChoices);
        displayedCategory=-1;
    }

    RectTransform BuildKitOptions(string prefix,BoothChoice[] choices)
    {
        var row=Rect(spoilerRow,prefix+"variants",0,.018f,1,.539f);
        int count=choices.Length;
        for(int i=0;i<count;i++)
        {
            int design=i;
            float start=(float)i/count;
            if(i>0)Shape(row,Mark.Card,BoothEdge,start-.0005f,.17f,start+.0005f,.83f);
            var button=Hit(prefix+i,row,start+.002f,.015f,(i+1f)/count-.002f,.985f,
                ()=>ChooseKit(design),Color.clear);
            button.upper=button.outline=Color.clear;
            choices[i]=new BoothChoice
            {
                button=button,
                art=BoothArt(button.transform,Art.FactoryTail,Silver,count==5?.049f:.071f,.12f,.382f,.88f),
                label=Type(button.transform,"",29,.42f,.04f,.97f,.96f,White,true,TextAlignmentOptions.Left)
            };
        }
        return row;
    }

    void RefreshSpoilerView()
    {
        int slot=Mathf.Max(0,System.Array.IndexOf(KitCategoryIds,kitCategory));
        bool wings=slot==0;
        var choices=wings?spoilerChoices:kitChoices;
        if(displayedCategory!=slot)
        {
            displayedCategory=slot;
            wingOptions.gameObject.SetActive(wings);
            partOptions.gameObject.SetActive(!wings);
            for(int i=0;i<kitTabs.Length;i++)
            {
                bool active=i==slot;
                kitTabs[i].label.color=active?(Color)BoothGold:Silver;
                kitTabs[i].tick.enabled=active;
            }
            var labels=(L10n.English?KitNamesEn:KitNamesRu)[slot];
            for(int i=0;i<choices.Length;i++)
            {
                var item=choices[i];
                item.label.text=labels[i];
                item.art.part=KitProfiles[slot][i];
                item.art.SetVerticesDirty();
            }
        }
        for(int i=0;i<choices.Length;i++)
        {
            bool selected=i==kitChoice;
            var item=choices[i];
            item.button.color=selected ? new Color32(109,76,15,145) : Color.clear;
            item.art.color=selected ? (Color)BoothGold : Silver;
            item.label.color=selected ? (Color)BoothGold : White;
        }
    }
}
