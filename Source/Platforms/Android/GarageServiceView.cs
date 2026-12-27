using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Mark=GridGraphic.Symbol;

public sealed partial class GameMenu
{
    static readonly Color ServiceRed=new Color32(255,131,102,255);
    static readonly string[] PartRu={"Двигатель","Коробка передач","Левое переднее колесо","Правое переднее колесо","Левое заднее колесо","Правое заднее колесо",
        "Передний бампер","Задний бампер","Левый борт","Правый борт","Капот","Спойлер","Стёкла"};
    static readonly string[] PartEn={"Engine","Gearbox","Front left wheel","Front right wheel","Rear left wheel","Rear right wheel",
        "Front bumper","Rear bumper","Left side","Right side","Hood","Spoiler","Glass"};
    GarageRepairs serviceState;
    GameObject repairPanel,repairSummary;
    int serviceSelection;
    bool bodyPage;
    void RefreshRepairTab()
    {
        var tab=boothTabs[6];
        tab.button.outline=boothTab==6?BoothGold:serviceState.Critical!=0?ServiceRed:serviceState.Cost()>0?BoothGold:BoothEdge;
        tab.button.SetVerticesDirty();
    }

    void ShowRepairs()
    {
        if(repairPanel){repairPanel.SetActive(false);Destroy(repairPanel);}
        if(repairSummary){repairSummary.SetActive(false);Destroy(repairSummary);}
        var state=serviceState;
        int critical=state.Critical, all=state.Cost();
        bool en=L10n.English;
        int damaged=0;
        for(int i=0;i<GarageRepairs.Count;i++)if(state.Price(i)>0)damaged|=1<<i;
        serviceSelection&=damaged;
        int mask=serviceSelection;
        var panel=Panel(page,.658f,.03f,.978f,.8695f,new Color32(15,18,23,250),19);
        panel.raycastTarget=true;
        repairPanel=panel.gameObject;
        var p=panel.transform;
        Type(p,en?"REPAIRS":"РЕМОНТ",37,.05f,.898f,.55f,.993f,White,true,TextAlignmentOptions.Left);
        Type(p,all==0?(en?"READY":"ИСПРАВНО"):(en?"TOTAL  ":"ВСЕГО  ")+all+" SR",26,.53f,.902f,.95f,.99f,
             all==0?Silver:Gold,true,TextAlignmentOptions.Right);

        void PageButton(bool body,string name,float x)
        {
            bool active=bodyPage==body;
            var button=Hit(body?"Body service":"Mechanical service",p,x,.811f,x+.453f,.893f,
                ()=>{if(bodyPage!=body){bodyPage=body;ShowRepairs();}},active?new Color32(55,51,36,255):Key);
            button.outline=active?BoothGold:BoothEdge;
            int bill=state.Cost(body?GarageRepairs.All^GarageRepairs.RunningGear:GarageRepairs.RunningGear);
            Type(button.transform,name+(bill>0?"   "+bill+" SR":""),24,.035f,.04f,.965f,.96f,active?Gold:Silver,true);
        }
        PageButton(false,en?"MECHANICAL":"УЗЛЫ",.04f);
        PageButton(true,en?"BODY":"КУЗОВ",.507f);
        Type(p,en?"PART":"ДЕТАЛЬ",19,.055f,.752f,.46f,.81f,Muted,true,TextAlignmentOptions.Left);
        Type(p,en?"DAMAGE":"УРОН",19,.56f,.752f,.76f,.81f,Muted,true);
        Type(p,en?"COST":"ЦЕНА",19,.74f,.752f,.94f,.81f,Muted,true,TextAlignmentOptions.Right);

        for(int j=0;j<(bodyPage?7:6);j++)
        {
            int index=bodyPage?j+6:j,bit=1<<index;
            int value=state.Price(index);
            bool selected=(mask&bit)!=0;
            float top=.75f-j*.079f;
            var line=Hit("Repair "+(GarageRepairs.Part)index,p,.035f,top-.076f,.965f,top,()=>{
                if(value==0 || serviceState!=state || boothTab!=6)return;
                serviceSelection^=bit;ShowRepairs();
            },selected?new Color32(88,63,12,230):Color.clear);
            line.radius=7;
            line.upper=line.color;
            line.outline=selected?BoothGold:Color.clear;
            line.raycastTarget=value>0;
            var row=line.transform;
            Color tint=selected?Gold:value>0?White:Muted;
            if(selected)Shape(row,Mark.Tick,Gold,.022f,.29f,.075f,.71f);
            string label=(en?PartEn:PartRu)[index];
            Type(row,label,26,selected?.09f:.026f,0,.55f,1,tint,true,TextAlignmentOptions.Left);
            Type(row,state.Percent(index)+"%",24,.59f,0,.745f,1,(critical&bit)!=0?ServiceRed:value>0?Gold:Muted,true);
            Type(row,value==0?"—":value+" SR",25,.757f,0,.971f,1,tint,true,TextAlignmentOptions.Right);
            if(!selected)Shape(row,Mark.Card,BoothEdge,.025f,0,.972f,.016f).radius=0;
        }
        int total=state.Cost(mask);
        bool enough=PlayerWallet.Balance>=total;
        var select=Hit("All parts",p,.04f,.113f,.96f,.185f,()=>{
            serviceSelection=mask==damaged?0:damaged;ShowRepairs();
        });
        select.GetComponent<Button>().interactable=all!=0;
        Type(select.transform,all==0?(en?"NO REPAIRS NEEDED":"РЕМОНТ НЕ НУЖЕН"):
            mask==damaged?(en?"CLEAR SELECTION":"СНЯТЬ ВЫБОР"):(en?"SELECT ALL":"ВЫБРАТЬ ВСЁ"),23,.03f,0,.97f,1,Silver,true);
        string title=!enough?(en?"SHORT BY  ":"НЕ ХВАТАЕТ  ")+(total-PlayerWallet.Balance)+" SR"
            :total==0?(en?"SELECT PARTS":"ВЫБЕРИ ДЕТАЛИ")
            :(mask==damaged?(en?"REPAIR ALL":"ПОЧИНИТЬ ВСЁ"):(en?"REPAIR":"ПОЧИНИТЬ"))+"   "+total+" SR";
        var confirm=Hit("Confirm repair",p,.04f,.018f,.96f,.103f,()=>PayForRepairs(state,mask,total));
        bool can=total>0 && enough;
        BoothSurface(confirm,can);
        confirm.GetComponent<Button>().interactable=can;
        Type(confirm.transform,title,29,.035f,0,.965f,1,can?BoothInk:enough?Muted:ServiceRed,true);

        var info=Rect(page,"Condition report",.022f,.027f,.642f,.18f);
        repairSummary=info.gameObject;
        bool loaner=critical!=0 && GarageRepairs.LoanerAvailable();
        float end=loaner?.655f:.99f;
        string headline=critical!=0?(en?"REPAIRS REQUIRED TO RACE":"ДЛЯ СТАРТА НУЖЕН РЕМОНТ"):
            all==0?(en?"READY TO RACE":"МАШИНА ИСПРАВНА"):(en?"READY TO RACE WITH DAMAGE":"МОЖНО ЕХАТЬ С ПОВРЕЖДЕНИЯМИ");
        Type(info,headline,33,.008f,.46f,end,.95f,critical!=0?ServiceRed:White,true,TextAlignmentOptions.Left);
        string help=loaner?(en?"Borrow a car for one race to earn SR.":"Подменная машина на один заезд, чтобы заработать SR.")
            :critical!=0?(en?"Fix the parts marked in red or choose another car.":"Почини детали, отмеченные красным, или выбери другую машину.")
            :all>0?(en?"Repairs are saved separately from tuning.":"Ремонт сохраняется отдельно от тюнинга.")
            :(en?"Damage from races is saved for each car.":"Повреждения в гонке сохраняются у каждой машины отдельно.");
        Type(info,help,24,.008f,.16f,end,.53f,Silver,false,TextAlignmentOptions.Left);
        if(loaner)
        {
            var button=Hit("Loaner",info,.67f,.18f,.998f,.9f,()=>{
                if(GameFlow.Loading || !GarageRepairs.LoanerAvailable())return;
                GameFlow.Loaner=true;MobileDriveInput.Reset();GameFlow.Play(false,laps,this,rivals);
            });
            button.outline=Gold;
            Type(button.transform,en?"BORROW & RACE":"ВЗЯТЬ ПОДМЕННУЮ",25,.036f,0,.964f,1,Gold,true);
        }
    }

    void PayForRepairs(GarageRepairs shown,int mask,int total)
    {
        if(Page!="garage" || boothTab!=6 || committing || serviceState!=shown ||
            shown.CarId!=boothCar || serviceSelection!=mask || total<=0)return;
        bool paid=shown.Repair(mask,total);
        serviceState=GarageRepairs.Read(boothCar);
        showroom.UpdateCondition(serviceState);
        serviceSelection=0;
        garageBalance.text=PlayerWallet.Balance.ToString()+(garageBalance.text.EndsWith(" SR")?" SR":"");
        ShowRepairs();RefreshRepairTab();UpdateQuote();
        BoothToast(paid?HudLayout.T("РЕМОНТ ВЫПОЛНЕН","REPAIRED")+"   −"+total+" SR"
                       :HudLayout.T("ПРОВЕРЬ СУММУ","CHECK THE AMOUNT"));
    }
}
