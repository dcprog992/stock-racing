using UnityEngine;

// One local career across all cars. Never infer progress from spendable SR.
internal static class DriverRank
{
    const string Key = "StockRacing.Rank.Points.v1";
    internal const int Count = 7;
    static readonly int[] thresholds = { 0, 100, 350, 900, 1800, 3200, 5000 };
    static readonly string[] russian = {
        "Новичок", "Любитель", "Клубный пилот", "Гонщик", "Мастер", "Профессионал", "Легенда"
    };
    static readonly string[] english = {
        "Rookie", "Amateur", "Club Driver", "Racer", "Master", "Professional", "Legend"
    };

    internal static int Required(int tier) => thresholds[tier];
    internal static string Title(int tier) => (L10n.English ? english : russian)[tier];
    internal static int Points => Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, Required(Count-1));
    internal static int Tier
    {
        get
        {
            int points = Points, tier = 0;
            while (tier + 1 < Count && points >= Required(tier + 1)) tier++;
            return tier;
        }
    }

    internal static int ForFinish(int laps, int place) =>
        place < 1 || place > GameFlow.MaxRivals + 1 || laps < 1 || laps > GameFlow.MaxLaps
            ? 0 : 10 * laps + (place == 1 ? 10 : 0);

    // Called inside the wallet's once-per-session settlement, before PlayerPrefs.Save.
    internal static void Credit(int points)
    {
        if (points > 0) PlayerPrefs.SetInt(Key, Mathf.Min(Points + points, Required(Count-1)));
    }
}
