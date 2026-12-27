using System.Collections.Generic;
using UnityEngine;

// One quote per garage session. Only the currently selected variants are quoted.
public sealed class GarageCatalog
{
    const string Prefix = "StockRacing.Unlocked.";
    const string Imported = Prefix + "ImportedV1";
    static readonly int[] Rims = { 0, 900, 1100, 1300, 1450, 1700, 1950, 2200, 2400 };
    static readonly int[] Tires = { 0, 350, 450, 550, 650 };
    static readonly int[] Spoilers = { 0, 1500, 650, 1250, 2200 };
    static readonly int[] Fenders = { 0, 650, 1100 };
    static readonly int[] Bumpers = { 0, 800, 1400 };
    static readonly int[] Cabin = { 0, 250, 250 };
    // Index zero is a real sticker (square), not a stock option.
    static readonly int[] Stickers = { 80, 80, 80, 200, 200, 100, 300 };
    const int BodyColor = 250, RimColor = 150, SpacerKit = 450;
    readonly HashSet<string> pending = new();
    public int Total { get; private set; }
    public int Items => pending.Count;
    public int Cars { get; private set; }

    public void Clear()
    {
        pending.Clear();
        Total = Cars = 0;
    }

    void Add(int id, string group, int variant, int price)
    {
        if (price == 0) return;
        string key = Prefix + id + "." + group + "." + variant;
        if (PlayerPrefs.GetInt(key, 0) != 1 && pending.Add(key)) Total += price;
    }

    static int RGB(Color32 c) => (c.r << 16) | (c.g << 8) | c.b;

    public void QuoteCar(int id, DriverGarage.Finish? paint, RimChoice? wheels, int? tire,
                         int? spoiler, KitSelection? kit, CarStickers vinyl)
    {
        int before = Items;
        if (paint.HasValue)
        {
            int rgb = RGB(paint.Value.Paint);
            if (rgb != RGB(DriverGarage.Factory(id).Paint)) Add(id, "Paint", rgb, BodyColor);
        }
        if (wheels.HasValue)
        {
            var rim = wheels.Value;
            Add(id, "Rims", rim.Design, Rims[rim.Design]);
            if (rim.Spacer > 0) Add(id, "Spacer", 1, SpacerKit);
            if (rim.Painted)
            {
                int rgb = RGB(rim.DisplayColor(id));
                var stock = default(RimChoice).WithDesign(rim.Design);
                if (rgb != RGB(stock.DisplayColor(id))) Add(id, "RimPaint", rgb, RimColor);
            }
        }
        if (tire.HasValue) Add(id, "Tire", tire.Value, Tires[tire.Value]);
        if (spoiler.HasValue) Add(id, "Spoiler", spoiler.Value, Spoilers[spoiler.Value]);
        if (kit.HasValue)
        {
            var parts = kit.Value;
            Add(id, "BodyKit.1", parts[1], Fenders[parts[1]]);
            Add(id, "BodyKit.2", parts[2], Bumpers[parts[2]]);
            Add(id, "BodyKit.6", parts[6], Cabin[parts[6]]);
        }
        // The livery flag and paint coat are free. Only installed, nonempty layers count.
        if (vinyl != null)
        {
            int seen = 0;
            foreach (var layer in vinyl.layers)
            {
                int kind = layer.kind;
                if ((uint)kind >= Stickers.Length || (seen & (1 << kind)) != 0) continue;
                if (kind == 6 && string.IsNullOrWhiteSpace(layer.text)) continue;
                seen |= 1 << kind;
                Add(id, "Stickers", kind, Stickers[kind]);
            }
        }
        if (Items != before) ++Cars;
    }

    void Unlock()
    {
        foreach (string key in pending) PlayerPrefs.SetInt(key, 1);
        Clear();
    }

    // Call only with a fresh quote, immediately before saving the same drafts.
    internal bool TryPurchase()
    {
        if (!PlayerWallet.TrySpend(Total)) return false;
        Unlock();
        return true;
    }

    public void ImportInstalledOnce()
    {
        if (PlayerPrefs.GetInt(Imported, 0) == 1) return;
        Clear();
        // Include hidden Priora and read legacy paint aliases via DriverGarage.
        for (int id = 0; id < DriverGarage.Names.Length; ++id)
            QuoteCar(id, DriverGarage.ReadFinish(id), RimChoice.Read(id), WheelSet.ReadTire(id),
                     SpoilerSet.Read(id), KitSelection.Read(id), CarStickers.Read(id));
        Unlock();
        PlayerPrefs.SetInt(Imported, 1);
        PlayerPrefs.Save();
    }
}
