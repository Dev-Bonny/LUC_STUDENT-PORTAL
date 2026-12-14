using LUC.StudentPortal.Data;
using LUC.StudentPortal.Models;

namespace LUC.StudentPortal.Tests.Support;

public static class TestData
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    // A form that passes every rule. Each test changes only the field it is about.
    public static RegistrationFormViewModel ValidForm() => new()
    {
        FirstName = "Wanjiru",
        LastName = "Kamau",
        DateOfBirth = Today.AddYears(-20),
        NationalityCode = "KEN",
        DocumentType = IdDocumentType.NationalID,
        IdNumber = "12345678",
        PhoneNumber = "0712 345 678",
        ProgrammeCode = "BSC-CS",
        Intake = Intake.September,
        StudyMode = StudyMode.FullTime,
        ConsentGiven = true
    };

    // A complete submission row, for tests that need data already in the database.
    public static RegistrationSubmission Submission(string userId, string idNumber) => new()
    {
        UserId = userId,
        FirstName = "Existing",
        LastName = "Student",
        DateOfBirth = Today.AddYears(-20),
        NationalityCode = "KEN",
        IdDocumentType = IdDocumentType.NationalID,
        IdNumber = idNumber,
        Email = $"{userId}@example.com",
        PhoneNumber = "+254712345678",
        ProgrammeCode = "BSC-CS",
        Intake = Intake.September,
        AcademicYear = "2026/2027",
        StudyMode = StudyMode.FullTime,
        ConsentGivenAtUtc = DateTime.UtcNow
    };
}