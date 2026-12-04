namespace LUC.StudentPortal.Services;

public class SyncWorkerOptions
{
    public const string SectionName = "SyncWorker";

    public bool Enabled { get; set; } = true;
    public int IntervalSeconds { get; set; } = 30;
    public int BatchSize { get; set; } = 20;
    public int StuckAfterMinutes { get; set; } = 5;
}