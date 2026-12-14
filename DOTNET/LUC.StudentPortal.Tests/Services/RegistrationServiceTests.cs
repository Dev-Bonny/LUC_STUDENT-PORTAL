using LUC.StudentPortal.Data;
using LUC.StudentPortal.Services;
using LUC.StudentPortal.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LUC.StudentPortal.Tests.Services;

public class RegistrationServiceTests : IDisposable
{
    private readonly TestDatabase _db = new();
    private readonly List<ApplicationDbContext> _contexts = new();

    public void Dispose()
    {
        foreach (var context in _contexts)
            context.Dispose();
        _db.Dispose();
    }

    // ---------- Helpers ----------

    private RegistrationService CreateService(IRegistrationLookups? lookups = null, string academicYear = "2026/2027")
    {
        var context = _db.CreateContext();
        _contexts.Add(context);

        return new RegistrationService(
            context,
            lookups ?? new StaticRegistrationLookups(),
            Options.Create(new RegistrationOptions { AcademicYear = academicYear }),
            NullLogger<RegistrationService>.Instance);
    }

    private async Task SeedUsersAsync(params string[] ids)
    {
        await using var db = _db.CreateContext();
        foreach (var id in ids)
            db.Users.Add(new ApplicationUser { Id = id, UserName = $"{id}@example.com", Email = $"{id}@example.com" });
        await db.SaveChangesAsync();
    }

    private async Task<RegistrationSubmission> SingleSavedAsync()
    {
        await using var db = _db.CreateContext();
        return await db.RegistrationSubmissions.AsNoTracking().SingleAsync();
    }

    private async Task<int> CountSavedAsync()
    {
        await using var db = _db.CreateContext();
        return await db.RegistrationSubmissions.CountAsync();
    }

    // ---------- A successful registration ----------

    [Fact]
    public async Task Submit_ValidForm_SavesTheSubmission()
    {
        await SeedUsersAsync("user-1");
        var before = DateTime.UtcNow.AddSeconds(-1);

        var result = await CreateService().SubmitAsync("user-1", "student@example.com", TestData.ValidForm());

        Assert.True(result.Succeeded);
        var saved = await SingleSavedAsync();
        Assert.Equal(result.SubmissionId!.Value, saved.Id);
        Assert.Equal("user-1", saved.UserId);
        Assert.Equal(SubmissionStatus.Submitted, saved.Status);
        Assert.Equal(0, saved.AttemptCount);
        Assert.Equal("+254712345678", saved.PhoneNumber);     // normalised from "0712 345 678"
        Assert.Equal("2026/2027", saved.AcademicYear);        // from configuration, not the form
        Assert.Equal("student@example.com", saved.Email);     // from the account, not the form
        Assert.InRange(saved.ConsentGivenAtUtc, before, DateTime.UtcNow.AddSeconds(5));
    }

    [Fact]
    public async Task Submit_TrimsTextAndStoresBlankOptionalFieldsAsNull()
    {
        await SeedUsersAsync("user-1");
        var form = TestData.ValidForm();
        form.FirstName = "  Wanjiru ";
        form.MiddleName = "   ";
        form.PostalAddress = "";
        form.AdmissionReference = null;
        form.Gender = null;

        await CreateService().SubmitAsync("user-1", "student@example.com", form);

        var saved = await SingleSavedAsync();
        Assert.Equal("Wanjiru", saved.FirstName);
        Assert.Null(saved.MiddleName);
        Assert.Null(saved.PostalAddress);
        Assert.Null(saved.AdmissionReference);
        Assert.Equal(Gender.NotSet, saved.Gender);
    }

    [Fact]
    public async Task Submit_PassportNumber_IsTrimmedAndUpperCased()
    {
        await SeedUsersAsync("user-1");
        var form = TestData.ValidForm();
        form.DocumentType = IdDocumentType.Passport;
        form.IdNumber = " ab123456 ";

        await CreateService().SubmitAsync("user-1", "student@example.com", form);

        Assert.Equal("AB123456", (await SingleSavedAsync()).IdNumber);
    }

    // ---------- One submission per account ----------

    [Fact]
    public async Task Submit_SecondTimeFromTheSameAccount_ReturnsAlreadySubmitted()
    {
        await SeedUsersAsync("user-1");
        var service = CreateService();
        await service.SubmitAsync("user-1", "student@example.com", TestData.ValidForm());

        var second = await service.SubmitAsync("user-1", "student@example.com", TestData.ValidForm());

        Assert.True(second.AlreadySubmitted);
        Assert.False(second.Succeeded);
        Assert.Equal(1, await CountSavedAsync());
    }

    [Fact]
    public async Task Submit_WhenAnotherRequestSavesFirst_ReturnsAlreadySubmittedInsteadOfFailing()
    {
        await SeedUsersAsync("user-1");
        var lookups = new HookedLookups();

        // Simulates a double click: a competing request saves this account's submission
        // after our "already submitted?" check and before our own save. The unique
        // index on UserId must stop us, and the service must handle it gracefully.
        lookups.BeforeCountries = async () =>
        {
            await using var other = _db.CreateContext();
            other.RegistrationSubmissions.Add(TestData.Submission("user-1", "99999999"));
            await other.SaveChangesAsync();
        };

        var result = await CreateService(lookups).SubmitAsync(
            "user-1", "user-1@example.com", TestData.ValidForm());

        Assert.True(result.AlreadySubmitted);
        Assert.Equal(1, await CountSavedAsync());
    }

    // ---------- Duplicate identity documents ----------

    [Fact]
    public async Task Submit_SameIdDocumentFromAnotherAccount_IsRejectedOnTheIdField()
    {
        await SeedUsersAsync("user-1", "user-2");
        var service = CreateService();
        await service.SubmitAsync("user-1", "one@example.com", TestData.ValidForm());

        var result = await service.SubmitAsync("user-2", "two@example.com", TestData.ValidForm());

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Field == "IdNumber");
        Assert.Equal(1, await CountSavedAsync());
    }

    [Fact]
    public async Task Submit_SamePassportInDifferentCase_IsStillADuplicate()
    {
        await SeedUsersAsync("user-1", "user-2");
        var service = CreateService();

        var first = TestData.ValidForm();
        first.DocumentType = IdDocumentType.Passport;
        first.IdNumber = "ab123456";
        await service.SubmitAsync("user-1", "one@example.com", first);

        var second = TestData.ValidForm();
        second.DocumentType = IdDocumentType.Passport;
        second.IdNumber = "AB123456";
        var result = await service.SubmitAsync("user-2", "two@example.com", second);

        Assert.Contains(result.Errors, e => e.Field == "IdNumber");
        Assert.Equal(1, await CountSavedAsync());
    }

    [Fact]
    public async Task Submit_SameNumberButDifferentDocumentType_IsNotADuplicate()
    {
        await SeedUsersAsync("user-1", "user-2");
        var service = CreateService();
        await service.SubmitAsync("user-1", "one@example.com", TestData.ValidForm());   // National ID 12345678

        var passport = TestData.ValidForm();
        passport.DocumentType = IdDocumentType.Passport;
        passport.IdNumber = "12345678";
        var result = await service.SubmitAsync("user-2", "two@example.com", passport);

        Assert.True(result.Succeeded);
        Assert.Equal(2, await CountSavedAsync());
    }

    // ---------- Never trust the browser ----------

    [Fact]
    public async Task Submit_UnknownProgramme_IsRejected()
    {
        await SeedUsersAsync("user-1");
        var form = TestData.ValidForm();
        form.ProgrammeCode = "FAKE";

        var result = await CreateService().SubmitAsync("user-1", "student@example.com", form);

        Assert.Contains(result.Errors, e => e.Field == "ProgrammeCode");
        Assert.Equal(0, await CountSavedAsync());
    }

    [Fact]
    public async Task Submit_UnknownNationality_IsRejected()
    {
        await SeedUsersAsync("user-1");
        var form = TestData.ValidForm();
        form.NationalityCode = "XXX";

        var result = await CreateService().SubmitAsync("user-1", "student@example.com", form);

        Assert.Contains(result.Errors, e => e.Field == "NationalityCode");
        Assert.Equal(0, await CountSavedAsync());
    }

    [Fact]
    public async Task Submit_WithoutConsent_IsRefusedEvenIfTheCallerSkippedValidation()
    {
        await SeedUsersAsync("user-1");
        var form = TestData.ValidForm();
        form.ConsentGiven = false;

        var result = await CreateService().SubmitAsync("user-1", "student@example.com", form);

        Assert.False(result.Succeeded);
        Assert.Equal(0, await CountSavedAsync());
    }

    [Fact]
    public async Task Submit_WithoutADateOfBirth_IsRefusedEvenIfTheCallerSkippedValidation()
    {
        await SeedUsersAsync("user-1");
        var form = TestData.ValidForm();
        form.DateOfBirth = null;

        var result = await CreateService().SubmitAsync("user-1", "student@example.com", form);

        Assert.False(result.Succeeded);
        Assert.Equal(0, await CountSavedAsync());
    }

    // ---------- When the system itself is not ready ----------

    [Fact]
    public async Task Submit_WhenNoAcademicYearIsConfigured_RefusesToRegister()
    {
        await SeedUsersAsync("user-1");

        var result = await CreateService(academicYear: "").SubmitAsync(
            "user-1", "student@example.com", TestData.ValidForm());

        Assert.False(result.Succeeded);
        Assert.Equal(0, await CountSavedAsync());
    }

    [Fact]
    public async Task Submit_WhenTheListsAreUnavailable_SaysRegistrationIsTemporarilyUnavailable()
    {
        await SeedUsersAsync("user-1");

        var result = await CreateService(new UnavailableLookups()).SubmitAsync(
            "user-1", "student@example.com", TestData.ValidForm());

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Message.Contains("temporarily", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(0, await CountSavedAsync());
    }

    // ---------- Reading back ----------

    [Fact]
    public async Task GetForUser_ReturnsOnlyThatUsersSubmission()
    {
        await SeedUsersAsync("user-1", "user-2");
        var service = CreateService();
        await service.SubmitAsync("user-1", "one@example.com", TestData.ValidForm());

        Assert.NotNull(await service.GetForUserAsync("user-1"));
        Assert.Null(await service.GetForUserAsync("user-2"));
    }
}