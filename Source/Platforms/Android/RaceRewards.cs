using System;

public static class RaceRewards
{
    // Percentages. RaceDifficulty.Level is zero-based, finish position is one-based.
    static readonly int[] Difficulty = { 80, 100, 125, 150 };
    static readonly int[] Place = { 100, 90, 82, 75, 68, 62, 56, 51, 47, 43, 40 };

    public static int Calculate(int completed, int rivals, RaceDifficulty.Level level, int place, bool dnf)
    {
        if ((uint)level >= Difficulty.Length || rivals < 1 || rivals > GameFlow.MaxRivals ||
            completed < 0 || completed > GameFlow.MaxLaps) return 0;
        if (!dnf && (completed == 0 || place < 1 || place > rivals + 1 || place > Place.Length)) return 0;

        int laps = Math.Max(1, completed); // A first-lap wreck still pays the minimum consolation.
        int percent = dnf ? 20 : Place[place - 1];
        long weighted = (20L + 80L * laps) * (70 + 3 * rivals) * Difficulty[(int)level] * percent;
        return (int)((weighted + 500000) / 1000000);
    }

    // Only earlier finishes beat the player. A tie on the same physics tick goes to the player.
    public static int PlaceAtFinish(SpeedwayOpponent.Result[] rivals, float playerTime)
    {
        int position = 1;
        foreach (var r in rivals)
            if (r.Finished && r.Time < playerTime) ++position;
        return position;
    }
}
