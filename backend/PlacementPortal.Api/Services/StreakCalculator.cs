namespace PlacementPortal.Api.Services;

public static class StreakCalculator
{
    /// <summary>
    /// Participation streak: a wrong answer still advances it, answering twice in a
    /// day changes nothing, and any gap (or a first ever answer) starts again at 1.
    /// </summary>
    public static int Advance(int currentStreak, DateOnly? lastStreakDate, DateOnly today)
    {
        if (lastStreakDate == today)
        {
            return currentStreak;
        }

        if (lastStreakDate == today.AddDays(-1))
        {
            return currentStreak + 1;
        }

        return 1;
    }
}
