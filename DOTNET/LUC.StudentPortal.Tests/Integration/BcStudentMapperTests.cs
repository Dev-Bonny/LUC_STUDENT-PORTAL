using LUC.StudentPortal.Data;
using LUC.StudentPortal.Integration;

namespace LUC.StudentPortal.Tests.Integration;

public class BcStudentMapperTests
{
    private static RegistrationSubmission NewSubmission() => new()
    {
        UserId = "user-1",
        FirstName = "Wanjiru",
        LastName = "Kamau",
        DateOfBirth = new DateOnly(2005, 2, 14),
        Gender = Gender.Female,
        NationalityCode = "KEN",
        IdDocumentType = IdDocumentType.NationalID,
        IdNumber = "12345678",
        Email = "wanjiru@example.com",
        PhoneNumber = "+254712345678",
        ProgrammeCode = "BSC-CS",
        Intake = Intake.September,
        AcademicYear = "2026/2027",
        StudyMode = StudyMode.FullTime,
        // EF Core hands dates back from the database with no time-zone marker.
        CreatedAtUtc = new DateTime(2026, 12, 1, 9, 30, 0, DateTimeKind.Unspecified)
    };

    [Fact]
    public void ToRequest_UsesTheSubmissionIdAsTheIdempotencyKey()
    {
        var submission = NewSubmission();

        var request = BcStudentMapper.ToRequest(submission);

        Assert.Equal(submission.Id, request.PortalSubmissionId);
    }

    [Fact]
    public void ToRequest_MapsFieldsWhoseNamesDifferBetweenPortalAndBusinessCentral()
    {
        var request = BcStudentMapper.ToRequest(NewSubmission());

        Assert.Equal("wanjiru@example.com", request.EmailAddress);
        Assert.Equal("2026/2027", request.AdmissionAcademicYear);
    }

    [Fact]
    public void ToRequest_UnsetGender_IsSentAsNull()
    {
        var submission = NewSubmission();
        submission.Gender = Gender.NotSet;

        Assert.Null(BcStudentMapper.ToRequest(submission).Gender);
    }

    [Fact]
    public void ToRequest_ChosenGender_IsSentAsIs()
    {
        Assert.Equal(Gender.Female, BcStudentMapper.ToRequest(NewSubmission()).Gender);
    }

    [Fact]
    public void ToRequest_SubmittedOn_IsMarkedAsUtc()
    {
        var submission = NewSubmission();

        var request = BcStudentMapper.ToRequest(submission);

        Assert.Equal(DateTimeKind.Utc, request.SubmittedOn.Kind);
        Assert.Equal(submission.CreatedAtUtc.Ticks, request.SubmittedOn.Ticks);
    }

    [Fact]
    public void Request_DoesNotContainFieldsOwnedByBusinessCentral()
    {
        // Business Central owns these. The portal must not even be able to send them.
        var names = typeof(BcStudentRequest).GetProperties().Select(p => p.Name).ToList();

        foreach (var forbidden in new[] { "Id", "StudentNumber", "Status", "AdmissionDate", "YearOfStudy" })
            Assert.DoesNotContain(forbidden, names);
    }
}