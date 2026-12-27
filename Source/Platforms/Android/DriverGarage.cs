using UnityEngine;

public static class DriverGarage
{
    const string NameKey = "StockRacing.Driver";
    const string CarKey = "StockRacing.Car";
    // Slots 0 through 3 replace the former production models. Preserve 5/6 as save aliases.
    public const int Priora = 4;
    public const int Vorlan = 0;
    public const int Kessler = 1;
    public const int Rivant = 2;
    public const int Senra = 3;
    public const int StockCount = 4;
    public static bool UsesStockRig(int id) => id == Vorlan || id == Kessler || id == Rivant || id == Senra;
    static readonly int[] garageOrder = { Vorlan, Kessler, Rivant, Senra, Priora };
    public static readonly string[] Names = { "VORLAN SR-01", "KESSLER K02", "RIVANT R03", "SENRA S04", "LADA Priora" };
    public static string Nick => PlayerPrefs.GetString(NameKey, "");
    static bool BonusUnlocked => Nick.Equals("priora", System.StringComparison.OrdinalIgnoreCase);
    public static int Count => garageOrder.Length - (BonusUnlocked ? 0 : 1);
    public static int SelectedSlot => System.Array.IndexOf(garageOrder, Selected);
    public static int Adjacent(int id,int step) => garageOrder[(System.Array.IndexOf(garageOrder,id)+step+Count)%Count];
    public static void Cycle(int step) => Select(Adjacent(Selected,step));
    static int Available(int id)
    {
        if(id==5)return Vorlan;
        if(id==6)return Kessler;
        return id>=0 && id<Names.Length && (id!=Priora || BonusUnlocked) ? id : Vorlan;
    }

    // Fill the first row with different bodies. Extra rows only use the mobile rival rigs.
    public static int RivalModel(int slot)
    {
        int selected=Selected;
        if(slot>=StockCount-1)
        {
            // Complete the first set with the player's model, then rotate all four stock cars.
            int start=UsesStockRig(selected) ? selected : Vorlan;
            return garageOrder[(start+slot-(StockCount-1)) % StockCount];
        }
        int id=slot+1;
        return selected==id ? Vorlan : id;
    }
    public static int Selected
    {
        get
        {
            int id = PlayerPrefs.GetInt(CarKey, 0);
            return Available(id);
        }
    }

    public static readonly Color32[] Paints = {
        new Color32(239,242,248,255), new Color32(43,47,55,255),
        new Color32(217,37,29,255), new Color32(255,176,12,255),
        new Color32(26,104,235,255), new Color32(26,175,125,255),
        new Color32(148,68,227,255), new Color32(231,85,155,255)
    };
    // Keep both sets of old paint keys. When there is no stock paint, fall back to the slot colour.
    static int PaintId(int id) => id==Vorlan ? 5 : id==Kessler ? 6 : id;
    static int LegacyPaint(int id)
    {
        return Mathf.Clamp(PlayerPrefs.GetInt("StockRacing.Paint."+PaintId(id),PlayerPrefs.GetInt("StockRacing.Paint."+id,-1)),-1,Paints.Length-1);
    }
    public static int Paint => LegacyPaint(Selected);
    public static void SetPaint(int index)
    {
        PlayerPrefs.SetInt("StockRacing.Paint."+PaintId(Selected),index);
        PlayerPrefs.Save();
    }

    // Keep the 0.12 palette keys intact. The booth stores sRGB bytes and coat together.
    public readonly struct Finish
    {
        public readonly Color32 Paint;
        public readonly int Coat;
        public Finish(Color32 paint,int coat=0) { Paint=paint; Coat=coat; }
    }
    public static Finish Factory(int id) => new(id switch {
        Vorlan=>new Color32(30,32,36,255), Kessler=>new Color32(235,68,14,255),
        Rivant=>new Color32(18,156,150,255), Senra=>new Color32(197,24,37,255),
        _=>new Color32(165,165,165,255)
    });
    static string FinishKey(int id)=>"StockRacing.Finish."+PaintId(id);
    public static Finish ReadFinish(int id)
    {
        int data=PlayerPrefs.GetInt(FinishKey(id),-1);
        if(data>=0 && (data>>24)<=2)
            return new Finish(new Color32((byte)(data>>16),(byte)(data>>8),(byte)data,255),data>>24);
        int index=LegacyPaint(id);
        return index<0 ? Factory(id) : new Finish(Paints[index]);
    }
    public static void ApplyFinishes(int selected,Finish?[] drafts)
    {
        for(int i=0;i<drafts.Length;i++)
        {
            if(!(drafts[i] is Finish f) || Available(i)!=i) continue;
            Color32 c=f.Paint;
            PlayerPrefs.SetInt(FinishKey(i),(f.Coat<<24)|(c.r<<16)|(c.g<<8)|c.b);
        }
        Select(selected);
    }

    public static void Rename(string value)
    {
        PlayerPrefs.SetString(NameKey, value.Trim());
        Select(Selected);
    }

    public static void Select(int id)
    {
        PlayerPrefs.SetInt(CarKey, Available(id));
        PlayerPrefs.Save();
    }
}
