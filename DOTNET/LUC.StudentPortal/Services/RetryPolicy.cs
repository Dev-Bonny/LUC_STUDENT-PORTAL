namespace LUC.StudentPortal.Services;

public static class RetryPolicy
{
    // The attempt that has just failed counts: with 6, the 6th failure ends the retrying.
    public const int MaxAttempts = 6;

    private static readonly TimeSpan[] Delays =
    [
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(15),
        TimeSpan.FromHours(1),
        TimeSpan.FromHours(4)
    ];

    public static bool IsExhausted(int attemptsMade) => attemptsMade >= MaxAttempts;

    // Wait after the 1st failure, 2nd failure, ... (the last delay repeats).
    public static TimeSpan DelayAfter(int attemptsMade) =>
        Delays[Math.Clamp(attemptsMade - 1, 0, Delays.Length - 1)];
}