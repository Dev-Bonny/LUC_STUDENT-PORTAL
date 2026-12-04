namespace LUC.StudentPortal.Services;

public interface ISubmissionSyncService
{
    // One full attempt. Safe to call at any time: does nothing if the submission
    // is already synced, failed, or being worked on.
    Task SyncAsync(Guid submissionId, CancellationToken cancellationToken = default);

    // The first attempt right after submission, with a short time budget. Never throws.
    Task TrySyncQuicklyAsync(Guid submissionId, CancellationToken cancellationToken = default);
}