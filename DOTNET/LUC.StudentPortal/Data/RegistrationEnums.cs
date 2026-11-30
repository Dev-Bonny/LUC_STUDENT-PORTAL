using System.ComponentModel.DataAnnotations;

namespace LUC.StudentPortal.Data;

// The enum value names must match the Business Central enum value names exactly,
// because the API accepts and returns them by name. [Display] only changes what
// the person sees in the dropdown.

public enum Gender
{
    NotSet = 0,
    Female = 1,
    Male = 2
}

public enum IdDocumentType
{
    NotSet = 0,
    [Display(Name = "National ID")] NationalID = 1,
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
    [Display(Name = "Full-time")] FullTime = 1,
    [Display(Name = "Part-time")] PartTime = 2,
    Evening = 3,
    [Display(Name = "Distance / e-learning")] Distance = 4
}

public enum SubmissionStatus
{
    Submitted = 0,
    Syncing = 1,
    Synced = 2,
    RetryPending = 3,
    Failed = 4
}