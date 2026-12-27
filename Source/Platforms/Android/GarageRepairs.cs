using System;
using UnityEngine;
using PanelPart = CrashPanels.Part;

// Stored independently of paints, owned cosmetics, and race settlement. No live object references.
[Serializable]
internal sealed class GarageRepairs
{
    internal enum Part { Engine, Gearbox, FrontLeft, FrontRight, RearLeft, RearRight, Nose, Tail, Left, Right, Hood, Wing, Glass }
    internal const int Count = 13;
    internal const int All = (1 << Count) - 1;
    internal const int RunningGear = (1 << 6) - 1;
    static readonly int[] price = { 19,14,6,6,6,6,5,5,4,4,4,4,5 };
    static readonly PanelPart[] panels = {
        0,0,0,0,0,0,PanelPart.Nose,PanelPart.Tail,PanelPart.LeftArch|PanelPart.LeftSill,
        PanelPart.RightArch|PanelPart.RightSill,PanelPart.Hood,PanelPart.Wing,PanelPart.Glass
    };

    [SerializeField] float[] wear = new float[Count];
    [SerializeField] int missing;
    [SerializeField] int revision;
    [NonSerialized] int carId;
    internal int CarId => carId;
    internal PanelPart Missing => (PanelPart)missing;
    internal float this[Part part] => wear[(int)part];
    static string Key(int id) => "StockRacing.Damage.v1." + id;

    internal static GarageRepairs Read(int id)
    {
        if ((uint)id >= DriverGarage.Names.Length) throw new ArgumentOutOfRangeException(nameof(id));
        var state = new GarageRepairs();
        string json = PlayerPrefs.GetString(Key(id),"");
        if (!string.IsNullOrEmpty(json))
        {
            try { JsonUtility.FromJsonOverwrite(json,state); }
            catch (ArgumentException) { state = new GarageRepairs(); }
        }
        state.carId = id;
        if (state.wear == null || state.wear.Length != Count) Array.Resize(ref state.wear,Count);
        state.missing &= 4095;
        for (int i=0;i<Count;i++)
            state.wear[i] = float.IsFinite(state.wear[i]) ? Mathf.Clamp01(state.wear[i]) : 0;
        return state;
    }

    internal int Percent(int i) => (panels[i] & Missing)!=0 ? 100 :
        wear[i] >= 1 ? 100 : Mathf.Clamp(Mathf.RoundToInt(wear[i]*100f),wear[i]>0 ? 1 : 0,99);
    internal int Price(int i) => (panels[i] & Missing)!=0 ? price[i] : Mathf.CeilToInt(price[i]*wear[i]);
    internal int Cost(int mask = All)
    {
        int sum=0;
        for(int i=0;i<Count;i++) if((mask & (1<<i))!=0)sum+=Price(i);
        return sum;
    }
    internal int Critical
    {
        get
        {
            int bits=0;
            for(int i=0;i<6;i++)if(wear[i]>=1)bits|=1<<i;
            return bits;
        }
    }

    // Only offer the loaner if even the cheapest repair needed to start is out of reach.
    internal static bool LoanerAvailable()
    {
        for(int id=0;id<DriverGarage.Count;id++)
        {
            var state=Read(id);
            if(state.Cost(state.Critical)<=PlayerWallet.Balance)return false;
        }
        return true;
    }

    void Write()
    {
        revision++;
        PlayerPrefs.SetString(Key(carId),JsonUtility.ToJson(this));
    }

    internal bool Repair(int mask,int shown)
    {
        if(mask<=0 || (mask & ~All)!=0 || shown<=0)return false;
        var current=Read(carId);
        if(current.revision!=revision || current.Cost(mask)!=shown || !PlayerWallet.TrySpend(shown))return false;
        for(int i=0;i<Count;i++)
        {
            if((mask & (1<<i))==0)continue;
            current.wear[i]=0;
            current.missing &= ~(int)panels[i];
        }
        current.Write();
        PlayerPrefs.Save();
        return true;
    }

    bool Record(Part part,float value)
    {
        int i=(int)part;
        if(value<=wear[i])return false;
        wear[i]=Mathf.Clamp01(value);
        return true;
    }

    // The race owns the snapshot until settlement. Captures are absolute, never an added delta.
    internal bool Capture(CarController car)
    {
        var damage=car.Damage;
        if(!damage)return false;
        int previous=missing;
        missing|=(int)damage.DetachedParts;
        bool dirty=missing!=previous;
        dirty|=Record(Part.Engine,damage.Burning ? 1f : damage.MotorWear);
        dirty|=Record(Part.Gearbox,damage.GearboxWear);
        dirty|=Record(Part.Nose,damage.Front);
        dirty|=Record(Part.Tail,damage.Rear);
        dirty|=Record(Part.Left,damage.Left);
        dirty|=Record(Part.Right,damage.Right);
        for(int i=0;i<4;i++)dirty|=Record((Part)((int)Part.FrontLeft+i),car.WheelDetached(i)?1f:damage.WheelWear(i));
        if(dirty)Write();
        return dirty;
    }
}
