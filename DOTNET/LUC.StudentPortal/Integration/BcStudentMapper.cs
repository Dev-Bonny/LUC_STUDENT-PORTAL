using LUC.StudentPortal.Data;

namespace LUC.StudentPortal.Integration;

public static class BcStudentMapper
{
    public static BcStudentRequest ToRequest(RegistrationSubmission s) => new()
    {
        FirstName = s.FirstName,
        MiddleName = s.MiddleName,
        LastName = s.LastName,
        DateOfBirth = s.DateOfBirth,
        Gender = s.Gender == Gender.NotSet ? null : s.Gender,
        NationalityCode = s.NationalityCode,
        IdDocumentType = s.IdDocumentType,
        IdNumber = s.IdNumber,
        EmailAddress = s.Email,
        PhoneNumber = s.PhoneNumber,
        PostalAddress = s.PostalAddress,
        ProgrammeCode = s.ProgrammeCode,
        Intake = s.Intake,
        AdmissionAcademicYear = s.AcademicYear,
        StudyMode = s.StudyMode,
        AdmissionReference = s.AdmissionReference,
        PortalSubmissionId = s.Id,
        // EF Core returns dates from the database with no time-zone marker.
        // Mark it as UTC so it is written as ...Z and BC does not guess.
        SubmittedOn = DateTime.SpecifyKind(s.CreatedAtUtc, DateTimeKind.Utc)
    };
}