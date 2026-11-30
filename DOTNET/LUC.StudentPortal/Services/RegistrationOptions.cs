namespace LUC.StudentPortal.Services;

public class RegistrationOptions
{
    public const string SectionName = "Registration";

    // For example 2026/2027. Changed by staff when a new intake opens.
    public string AcademicYear { get; set; } = string.Empty;
}