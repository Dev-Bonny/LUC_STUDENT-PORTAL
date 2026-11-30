namespace LUC.StudentPortal.Data;

// The names below must match the Business Central enum value names exactly,
// because the API accepts and returns them by name.

public enum Gender
{
    NotSet = 0,
    Female = 1,
    Male = 2
}

public enum IdDocumentType
{
    NotSet = 0,
    NationalID = 1,
    Passport = 2
}

public enum Intake
{
    NotSet = 0,
    January = 1,
    May = 2,
    September = 3
}

public enum StudyMode
{
    NotSet = 0,
    FullTime = 1,
    PartTime = 2,
    Evening = 3,
    Distance = 4
}

public enum SubmissionStatus
{
    Submitted = 0,
    Syncing = 1,
    Synced = 2,
    RetryPending = 3,
    Failed = 4
}