using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Mark = GridGraphic.Symbol;
using Align = TMPro.TextAlignmentOptions;
using Result = SpeedwayOpponent.Result;

public sealed partial class SpeedwayFinishOverlay : MonoBehaviour
{
    static readonly Color Gold = new Color32(255,191,15,255);
    static readonly Color White = new Color32(247,249,252,255);
    static readonly Color Silver = new Color32(203,216,232,255);
    static readonly Color Muted = new Color32(157,171,192,255);
    static readonly Color Red = new Color32(255,116,82,255);
    static readonly Color Ink = new Color32(12,16,24,255);
    static readonly Color Hairline = new Color32(209,222,239,57);
    static readonly Color[] Medals = { Gold, Silver, new Color32(233,148,88,255) };
    static string T(string ru,string en) => HudLayout.T(ru,en);
    SpeedwayRace race;
    SpeedwayOpponent fleet;
    CanvasGroup curtain;
    RectTransform stage;
    Rect safe;
    int width, height;
    bool leaving, resultsFinal;
    float nextRefresh;
    string nickname;
    TextMeshProUGUI wallet, progress;
    readonly List<Result> entries = new(GameFlow.MaxRivals+1);
    Row[] rows;

    void Start() => race = GetComponent<SpeedwayRace>();

    void LateUpdate()
    {
        if (!race || !race.HasFinished || race.IsPaused || GameFlow.Loading)
        {
            if (curtain && curtain.gameObject.activeSelf) curtain.gameObject.SetActive(false);
            return;
        }
        if (!curtain) Present();
        if (!curtain.gameObject.activeSelf) curtain.gameObject.SetActive(true);
        if (safe!=Screen.safeArea || width!=Screen.width || height!=Screen.height) Fit();
        Animate();
        if (!resultsFinal && Time.unscaledTime >= nextRefresh) RefreshResults();
    }

    // 1600 x 900 design units. The outer dimmer extends behind display cutouts.
    void Fit()
    {
        safe = Screen.safeArea;
        width = Screen.width;
        height = Screen.height;
        var area = safe.width>0 && safe.height>0 ? safe : new Rect(0,0,width,height);
        stage.anchoredPosition = area.center - new Vector2(width,height)*.5f;
        stage.localScale = Vector3.one * Mathf.Min(area.width/1600f,area.height/900f);
    }

    void Present()
    {
        fleet = race.GetComponent<SpeedwayOpponent>();
        nickname = string.IsNullOrWhiteSpace(DriverGarage.Nick) ? T("ВЫ","YOU") : DriverGarage.Nick;
        var root = new GameObject("Finish results",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster));
        root.transform.SetParent(transform,false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 45;
        curtain = root.AddComponent<CanvasGroup>();
        var backdrop = new GameObject("Track shade",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        backdrop.transform.SetParent(root.transform,false);
        backdrop.rectTransform.anchorMin = Vector2.zero;
        backdrop.rectTransform.anchorMax = Vector2.one;
        backdrop.rectTransform.offsetMin = backdrop.rectTransform.offsetMax = Vector2.zero;
        backdrop.raycastTarget = true;
        backdrop.color = new Color32(6,10,17,219);
        stage = Box(root.transform,"Finish stage",0,0,1600,900);
        stage.anchorMin = stage.anchorMax = Vector2.one*.5f;
        Fit();
        fleetSize = fleet ? fleet.VehicleCount + 1 : 1;
        finishBalance = PlayerWallet.Balance;
        BuildHeader();
        BuildHero();
        if (race.IsTraining) BuildPractice();
        else BuildTable();
        BuildActions();
        BuildFlight();
        if (!resultsFinal) RefreshResults();
    }

    static RectTransform Box(Transform parent,string name,float x,float y,float w,float h)
    {
        var r = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent,false);
        r.anchorMin = r.anchorMax = Vector2.up;
        r.pivot = Vector2.one*.5f;
        r.sizeDelta = new Vector2(w,h);
        r.anchoredPosition = new Vector2(x+w*.5f,-y-h*.5f);
        return r;
    }

    static TextMeshProUGUI Text(Transform parent,string copy,float x,float y,float w,float h,
                              float size, Color color, bool bold=false, Align align=Align.Left,bool italic=false)
    {
        var t = Box(parent,"Text",x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = GridType.Face(bold);
        t.fontStyle = italic ? FontStyles.Italic : FontStyles.Normal;
        t.fontSize = size;
        t.enableAutoSizing = true;
        t.fontSizeMax = size;
        t.fontSizeMin = size*.53f;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Truncate;
        t.richText = false;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.text = copy;
        return t;
    }

    static GridGraphic Shape(Transform p,Mark symbol,Color c,float x,float y,float w,float h,float skew=0)
    {
        var g = Box(p,symbol.ToString(),x,y,w,h).gameObject.AddComponent<GridGraphic>();
        g.symbol = symbol;
        g.color = g.upper = c;
        g.skew = skew;
        g.radius = 0;
        g.raycastTarget = false;
        return g;
    }

    static FinishArtwork Art(Transform p,FinishArtwork.Motif motif,Color c,float x,float y,float w,float h)
    {
        var g = Box(p,motif.ToString(),x,y,w,h).gameObject.AddComponent<FinishArtwork>();
        g.motif = motif;
        g.color = c;
        g.raycastTarget = false;
        return g;
    }

    void BuildHeader()
    {
        RaceArt.Place(Box(stage,"Stock Racing",62,28,377,65),RaceArt.Icon.Logo);
        string track = gameObject.scene.name == GameFlow.RivetScene ? "RIVET OVAL" : "VELA SPEEDWAY";
        Text(stage,track,489,33,350,55,26,Silver,true,Align.Left,true);
        Text(stage,nickname,905,31,379,60,30,White,true,Align.Right);
        targetCoin = Box(stage,"Wallet coin",1308,32,58,58);
        hasIcon = EconomyIcon.Add(targetCoin,0,0,1,1);
        wallet = Text(stage,"",1376,27,158,66,38,Gold,true);
        Shape(stage,Mark.Card,Hairline,64,111,582,2);
    }

    int fleetSize;
    void BuildHero()
    {
        int position = race.FinalPosition;
        bool training = race.IsTraining, dnf = race.PlayerDNF;
        bool medal = !training && !dnf && position>=1 && position<=3;
        Color accent = dnf ? Red : medal ? Medals[position-1] : Gold;
        hero = Box(stage,"Player result",60,140,600,590);
        var shader = Resources.Load<Shader>("UI/Podium");
        var halo = Art(hero,FinishArtwork.Motif.Halo,new Color(accent.r,accent.g,accent.b,medal ? .12f : .065f),-50,-73,700,342);
        if (shader && shader.isSupported)
        {
            glow = new Material(shader);
            glow.SetFloat("_Place",0);
            halo.material = glow;
        }
        if (medal)
        {
            burst = Art(hero,FinishArtwork.Motif.Sparks,accent,0,-17,600,230);
            award = Box(hero,"Trophy",99,-22,402,235);
            var image = RaceArt.Place(award, RaceArt.Icon.Cup);
            if (shader && shader.isSupported)
            {
                trophy = new Material(shader);
                trophy.SetFloat("_Place",position);
                image.material = trophy;
            }
        }
        else
        {
            award = Box(hero,"Race result",191,-5,218,206);
            RaceArt.Place(award,training ? RaceArt.Icon.Timer : dnf ? RaceArt.Icon.Retirement : RaceArt.Icon.Finish);
        }
        string title = training ? T("ТРЕНИРОВКА","PRACTICE") : dnf ? T("СХОД","DNF")
            : position==1 ? T("ПОБЕДА","VICTORY") : T("ФИНИШ","FINISH");
        Text(hero,title,4,210,592,123,training?76:109,dnf?Red:White,true,Align.Center,true);
        Shape(hero,Mark.Card,Hairline,56,353,488,2);
        string caption = training || dnf ? T("КРУГИ","LAPS") : T("МЕСТО","POSITION");
        string result = training || dnf ? race.CompletedPlayerLaps+" / "+race.LapLimit : position+" / "+fleetSize;
        Text(hero,caption,44,367,200,34,19,Silver,true,Align.Center);
        Text(hero,result,44,396,200,64,46,accent,true,Align.Center,true);
        Shape(hero,Mark.Card,Hairline,251,373,2,74);
        Text(hero,dnf || training ? T("МАШИНА","CAR") : T("ВРЕМЯ ЗАЕЗДА","RACE TIME"),268,367,296,34,19,Silver,true,Align.Center);
        Text(hero,dnf || training ? DriverGarage.Names[DriverGarage.Selected] : race.ResultTime,268,396,296,64,45,White,true,Align.Center,true);
        if (training)
        {
            Text(hero,T("БЕЗ НАГРАДЫ","NO PAYOUT"),44,488,512,70,25,Silver,true,Align.Center);
            return;
        }
        prize = Box(hero,"Payout",25,482,550,100);
        string label = dnf ? T("ЗА СХОД","DNF") : T("НАГРАДА","REWARD");
        if (race.RewardDivisor>1) label += "  1/"+race.RewardDivisor;
        Text(prize,label,0,10,166,80,25,Silver,true,Align.Right);
        if (race.ManeuverReward > 0)
            Text(prize,T("ИЗ НИХ ЗА МАНЁВРЫ +","INCLUDING DRIVING BONUS +") + race.ManeuverReward + " SR",
                0,92,550,31,20,Silver,true,Align.Center);
        sourceCoin = Box(prize,"Reward coin",412,10,80,80);
        hasIcon &= EconomyIcon.Add(sourceCoin,0,0,1,1);
        Text(prize,"+"+race.Reward+(hasIcon?"":" SR"),176,0,224,100,65,Gold,true,Align.Center,true);
    }

    void BuildActions()
    {
        actions = Box(stage,"Result actions",64,757,596,84);
        ButtonAt(0,253,T("В МЕНЮ","MENU"),false,Mark.Left);
        bool repair=race.NeedsRepair || race.Borrowed;
        ButtonAt(263,333,repair?T("В РЕМОНТ","REPAIRS"):T("ЕЩЁ РАЗ","RETRY"),true,repair?Mark.Garage:Mark.Lap);
        if(race.RecordInvalid)
            Text(stage,T("ВНЕ ТРАССЫ  /  БЕЗ РЕКОРДА","OFF TRACK  /  NO RECORD"),64,850,596,36,19,Gold,true,Align.Center);
    }

    void ButtonAt(float x,float w,string copy,bool primary,Mark icon)
    {
        var g = Shape(actions,Mark.Card,primary ? Gold : (Color)new Color32(30,37,48,255),x,0,w,84,.22f);
        g.radius=7;
        g.upper=primary ? new Color32(255,208,48,255) : new Color32(48,58,72,255);
        g.outline=primary ? (Color)new Color32(255,221,92,255) : Hairline;
        g.stroke=1.5f;
        g.raycastTarget=true;
        var tint=primary ? Ink : White;
        Shape(g.transform,icon,tint,primary?42:25,22,40,40);
        Text(g.transform,copy,primary?84:60,0,w-(primary?116:84),84,32,tint,true,Align.Center,true);
        var button = g.gameObject.AddComponent<Button>();
        button.targetGraphic=g;
        g.gameObject.AddComponent<UiFeedback>();
        button.onClick.AddListener(() => {
            if (leaving || GameFlow.Loading) return;
            leaving=true;
            UiSounds.Click();
            if (primary) race.RestartRace();
            else GameFlow.Home(FindAnyObjectByType<GameMenu>());
        });
    }

    void BuildPractice()
    {
        resultsFinal = true;
        board = Box(stage,"Training",756,245,780,430);
        RaceArt.Place(Box(board,"Timer",17,6,56,56),RaceArt.Icon.Timer);
        Text(board,T("ПРИЗРАК","GHOST"),96,0,630,65,46,White,true,Align.Left,true);
        Shape(board,Mark.Card,Hairline,16,86,740,2);
        Text(board,T("ЛИЧНЫЙ РЕКОРД","PERSONAL BEST"),16,118,735,42,25,Silver,true);
        Text(board,race.BestTime,16,158,730,125,94,Gold,true,Align.Left,true);
        Text(board,T("ВРЕМЯ ЗАЕЗДА","RACE TIME"),16,300,355,50,24,Silver,true);
        Text(board,race.ResultTime,380,286,375,75,46,White,true,Align.Right,true);
    }
    sealed class Row
    {
        public readonly RectTransform root;
        readonly GridGraphic bar;
        readonly TextMeshProUGUI rank, driver, laps, time, you;
        public readonly Vector2 home;
        public readonly CanvasGroup group;

        public Row(RectTransform parent,int index,float step)
        {
            float h = step-3;
            root = Box(parent,"Place "+(index+1),0,119+step*index,780,h);
            home = root.anchoredPosition;
            group = root.gameObject.AddComponent<CanvasGroup>();
            bar = Shape(root,Mark.Card,Ink,0,0,780,h,.14f);
            bar.radius = 4;
            float size = Mathf.Min(29, h*.55f);
            rank = Text(root,"",10,0,69,h,size,White,true,Align.Center,true);
            driver = Text(root,"",100,0,346,h,size,White,true);
            you = Text(root,T("ВЫ","YOU"),385,0,63,h,19,Ink,true,Align.Right,true);
            laps = Text(root,"",458,0,95,h,size-3,Silver,false,Align.Center);
            time = Text(root,"",554,0,196,h,size,White,true,Align.Right,true);
        }

        public void Set(Result r,int place,int total)
        {
            bool me = r.IsPlayer;
            bar.color = me ? new Color32(252,172,4,255) : new Color32(17,23,33,217);
            bar.upper = me ? new Color32(255,209,59,255) : new Color32(32,40,52,216);
            rank.text = r.Retired ? "—" : place.ToString("00");
            rank.color = me ? Ink : r.Finished && place<=3 ? Medals[place-1] : Muted;
            float nameWidth = me ? 279 : 346;
            driver.rectTransform.sizeDelta = new Vector2(nameWidth,root.sizeDelta.y);
            driver.rectTransform.anchoredPosition = new Vector2(100+nameWidth*.5f,-root.sizeDelta.y*.5f);
            driver.text = r.Name;
            driver.color = me ? Ink : White;
            you.enabled = me && r.Name!=you.text;
            laps.text = r.Laps+"/"+total;
            laps.color = me ? Ink : Silver;
            time.text = r.Finished ? SpeedwayRace.FormatTime(r.Time) :
                        r.Retired ? T("СХОД","DNF") : T("НА ТРАССЕ","RACING");
            time.color = me ? Ink : r.Finished ? White : r.Retired ? Red : Muted;
        }
    }

    void BuildTable()
    {
        float step = Mathf.Min(76,564f/fleetSize);
        float y = 151+(564-step*fleetSize)*.31f;
        board = Box(stage,"Classification",756,y,780,119+step*fleetSize);
        RaceArt.Place(Box(board,"Flag",0,3,55,50),RaceArt.Icon.Finish);
        Text(board,T("РЕЗУЛЬТАТЫ","RESULTS"),63,0,447,58,43,White,true,Align.Left,true);
        progress = Text(board,"",515,5,243,48,21,Silver,true,Align.Right);
        Shape(board,Mark.Card,Hairline,0,67,777,2);
        Text(board,T("ПОЗ.","POS"),7,72,76,45,18,Muted,true,Align.Center);
        Text(board,T("ПИЛОТ","DRIVER"),100,72,320,45,18,Muted,true);
        Text(board,T("КРУГИ","LAPS"),458,72,95,45,18,Muted,true,Align.Center);
        Text(board,T("ВРЕМЯ","TIME"),558,72,192,45,18,Muted,true,Align.Right);
        rows = new Row[fleetSize];
        for (int i=0;i<rows.Length;i++) rows[i] = new Row(board,i,step);
    }

    void RefreshResults()
    {
        nextRefresh = Time.unscaledTime + .2f;
        entries.Clear();
        if (fleet) entries.AddRange(fleet.GetResults());
        entries.Add(new Result {
            IsPlayer = true, Name = nickname, Time = (float)race.PlayerFinishTime,
            Finished = !race.PlayerDNF, Retired = race.PlayerDNF, Laps = race.CompletedPlayerLaps
        });
        entries.Sort(CompareResult);
        int running = 0;
        for (int i=0; i<rows.Length; ++i)
        {
            bool exists = i < entries.Count;
            rows[i].root.gameObject.SetActive(exists);
            if (!exists) continue;
            var r = entries[i];
            if (!r.Finished && !r.Retired) ++running;
            int place = r.IsPlayer && race.FinalPosition>0 ? race.FinalPosition : i+1;
            rows[i].Set(r,place,race.LapLimit);
        }
        resultsFinal = running == 0;
        progress.text = resultsFinal ? T("ИТОГ","FINAL") : T("НА ТРАССЕ  ","RACING  ")+running;
        progress.color = resultsFinal ? Silver : Gold;
    }

    static int CompareResult(Result a, Result b)
    {
        if (a.Finished != b.Finished) return a.Finished ? -1 : 1;
        if (a.Finished)
        {
            int order = a.Time.CompareTo(b.Time);
            return order != 0 ? order : b.IsPlayer.CompareTo(a.IsPlayer);
        }
        if (a.Retired != b.Retired) return a.Retired ? 1 : -1;
        int laps = b.Laps.CompareTo(a.Laps);
        return laps != 0 ? laps : b.Progress.CompareTo(a.Progress);
    }
}
