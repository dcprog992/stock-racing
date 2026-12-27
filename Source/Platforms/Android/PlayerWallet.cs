using System;
using System.Globalization;
using UnityEngine;

// Local single-player wallet. All calls are synchronous on Unity's main thread.
public static class PlayerWallet
{
    const string Currency = "StockRacing.Currency";
    const string Session = "StockRacing.RaceSessionId";
    const string LastPaid = "StockRacing.LastPaidRace";
    const string Window = "StockRacing.Earnings.StartUtc";
    const string Earned = "StockRacing.Earnings.Total";
    const int Initial = 300;

    public static int Balance => Math.Max(0, PlayerPrefs.GetInt(Currency, Initial));

    internal static void Initialize()
    {
        if (PlayerPrefs.HasKey(Currency)) return;
        PlayerPrefs.SetInt(Currency, Initial);
        PlayerPrefs.Save();
    }

    public static int CurrentDivisor
    {
        get
        {
            long start = ReadLong(Window);
            return start > 0 && DateTime.UtcNow.Ticks - start < TimeSpan.TicksPerDay
                ? RewardDivisor(PlayerPrefs.GetInt(Earned, 0)) : 1;
        }
    }

    static long ReadLong(string key)
    {
        return long.TryParse(PlayerPrefs.GetString(key, ""), NumberStyles.None,
            CultureInfo.InvariantCulture, out long value) ? value : 0;
    }

    static void WriteLong(string key, long value) =>
        PlayerPrefs.SetString(key, value.ToString(CultureInfo.InvariantCulture));

    // Allocate once at green, never when reopening the results panel.
    internal static long BeginRace()
    {
        long id = checked(Math.Max(ReadLong(Session), ReadLong(LastPaid)) + 1);
        WriteLong(Session, id);
        PlayerPrefs.Save();
        return id;
    }

    // A soft progression limit for prolonged farming. Purchases never reset earnings.
    public static int RewardDivisor(int earned) =>
        earned < 15000 ? 1 : earned < 20000 ? 2 : earned < 25000 ? 4 : earned < 30000 ? 8 : 16;

    internal static int Settle(long id, int gross, out int divisor, int rankPoints = 0)
    {
        divisor = 1;
        if (gross <= 0 || id <= 0 || id != ReadLong(Session) || id <= ReadLong(LastPaid)) return 0;

        long now = DateTime.UtcNow.Ticks;
        long start = ReadLong(Window);
        int earned = Math.Max(0, PlayerPrefs.GetInt(Earned, 0));
        if (start == 0 || now - start >= TimeSpan.TicksPerDay)
        {
            WriteLong(Window, now);
            earned = 0;
        }
        divisor = RewardDivisor(earned);
        int balance = Balance;
        int amount = Math.Min(int.MaxValue - balance, Math.Max(1, (gross + divisor / 2) / divisor));
        WriteLong(LastPaid, id);
        DriverRank.Credit(rankPoints);
        PlayerPrefs.SetInt(Currency, balance + amount);
        PlayerPrefs.SetInt(Earned, (int)Math.Min(int.MaxValue, (long)earned + amount));
        PlayerPrefs.Save();
        return amount;
    }

    // The booth flushes the debit together with unlocks and equipment via DriverGarage.Select.
    internal static bool TrySpend(int total)
    {
        int balance = Balance;
        if (total < 0 || total > balance) return false;
        PlayerPrefs.SetInt(Currency, balance - total);
        return true;
    }
}
