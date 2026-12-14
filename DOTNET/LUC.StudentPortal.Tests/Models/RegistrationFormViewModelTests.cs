using LUC.StudentPortal.Data;
using LUC.StudentPortal.Models;
using LUC.StudentPortal.Tests.Support;

namespace LUC.StudentPortal.Tests.Models;

public class RegistrationFormViewModelTests
{
    private static bool HasError(RegistrationFormViewModel form, string member) =>
        FormValidator.HasErrorFor(FormValidator.Validate(form), member);

    // ---------- The baseline ----------

    [Fact]
    public void ValidForm_HasNoErrors()
    {
        Assert.Empty(FormValidator.Validate(TestData.ValidForm()));
    }

    // ---------- Required fields ----------

    [Theory]
    [InlineData(nameof(RegistrationFormViewModel.FirstName))]
    [InlineData(nameof(RegistrationFormViewModel.LastName))]
    [InlineData(nameof(RegistrationFormViewModel.NationalityCode))]
    [InlineData(nameof(RegistrationFormViewModel.IdNumber))]
    [InlineData(nameof(RegistrationFormViewModel.PhoneNumber))]
    [InlineData(nameof(RegistrationFormViewModel.ProgrammeCode))]
    public void RequiredText_WhenEmpty_ReportsAnErrorOnThatField(string member)
    {
        var form = TestData.ValidForm();
        typeof(RegistrationFormViewModel).GetProperty(member)!.SetValue(form, "");

        Assert.True(HasError(form, member));
    }

    // ---------- Names ----------

    [Theory]
    [InlineData("Wanjiru")]
    [InlineData("Mary Ann")]
    [InlineData("O'Brien")]
    [InlineData("Müller")]
    [InlineData("Okonkwo-Eze")]
    [InlineData("N’Dour")]
    public void FirstName_ValidNames_AreAccepted(string name)
    {
        var form = TestData.ValidForm();
        form.FirstName = name;

        Assert.False(HasError(form, "FirstName"));
    }

    [Theory]
    [InlineData("Wan3ru")]
    [InlineData("@Bob")]
    [InlineData("Robert; DROP TABLE")]
    [InlineData("<b>x</b>")]
    [InlineData("-Dash")]
    public void FirstName_InvalidCharacters_AreRejected(string name)
    {
        var form = TestData.ValidForm();
        form.FirstName = name;

        Assert.True(HasError(form, "FirstName"));
    }

    [Fact]
    public void FirstName_LongerThanFiftyCharacters_IsRejected()
    {
        var form = TestData.ValidForm();
        form.FirstName = new string('a', 51);

        Assert.True(HasError(form, "FirstName"));
    }

    // ---------- Date of birth (16 to 80 years) ----------

    [Fact]
    public void DateOfBirth_Missing_IsRejected()
    {
        var form = TestData.ValidForm();
        form.DateOfBirth = null;

        Assert.True(HasError(form, "DateOfBirth"));
    }

    [Fact]
    public void DateOfBirth_ExactlySixteenYearsOld_IsAccepted()
    {
        var form = TestData.ValidForm();
        form.DateOfBirth = TestData.Today.AddYears(-16);

        Assert.False(HasError(form, "DateOfBirth"));
    }

    [Fact]
    public void DateOfBirth_OneDayTooYoung_IsRejected()
    {
        var form = TestData.ValidForm();
        form.DateOfBirth = TestData.Today.AddYears(-16).AddDays(1);

        Assert.True(HasError(form, "DateOfBirth"));
    }

    [Fact]
    public void DateOfBirth_ExactlyEightyYearsOld_IsAccepted()
    {
        var form = TestData.ValidForm();
        form.DateOfBirth = TestData.Today.AddYears(-80);

        Assert.False(HasError(form, "DateOfBirth"));
    }

    [Fact]
    public void DateOfBirth_OneDayTooOld_IsRejected()
    {
        var form = TestData.ValidForm();
        form.DateOfBirth = TestData.Today.AddYears(-80).AddDays(-1);

        Assert.True(HasError(form, "DateOfBirth"));
    }

    [Fact]
    public void DateOfBirth_InTheFuture_IsRejected()
    {
        var form = TestData.ValidForm();
        form.DateOfBirth = TestData.Today.AddDays(1);

        Assert.True(HasError(form, "DateOfBirth"));
    }

    // ---------- ID number depends on the document type ----------

    [Theory]
    [InlineData("1234567", true)]
    [InlineData("12345678", true)]
    [InlineData("123456", false)]
    [InlineData("123456789", false)]
    [InlineData("1234567A", false)]
    [InlineData("1234 5678", false)]
    public void NationalId_MustHaveSevenOrEightDigits(string number, bool shouldBeAccepted)
    {
        var form = TestData.ValidForm();
        form.DocumentType = IdDocumentType.NationalID;
        form.IdNumber = number;

        Assert.Equal(shouldBeAccepted, !HasError(form, "IdNumber"));
    }

    [Theory]
    [InlineData("A1234567", true)]
    [InlineData("ab123456", true)]
    [InlineData("AB1234", true)]
    [InlineData("A12345678901234", true)]
    [InlineData("A1234", false)]
    [InlineData("A12345678901234567", false)]
    [InlineData("A123-4567", false)]
    public void Passport_MustHaveSixToFifteenLettersAndDigits(string number, bool shouldBeAccepted)
    {
        var form = TestData.ValidForm();
        form.DocumentType = IdDocumentType.Passport;
        form.IdNumber = number;

        Assert.Equal(shouldBeAccepted, !HasError(form, "IdNumber"));
    }

    [Fact]
    public void DocumentType_Missing_IsRejected()
    {
        var form = TestData.ValidForm();
        form.DocumentType = null;

        Assert.True(HasError(form, "DocumentType"));
    }

    [Fact]
    public void DocumentType_NotSet_IsRejected()
    {
        var form = TestData.ValidForm();
        form.DocumentType = IdDocumentType.NotSet;

        Assert.True(HasError(form, "DocumentType"));
    }

    // ---------- Phone ----------

    [Theory]
    [InlineData("0712345678", true)]
    [InlineData("+254 712 345 678", true)]
    [InlineData("12345", false)]
    [InlineData("+25471234567", false)]
    public void PhoneNumber_ValidatedByTheSharedRule(string phone, bool shouldBeAccepted)
    {
        var form = TestData.ValidForm();
        form.PhoneNumber = phone;

        Assert.Equal(shouldBeAccepted, !HasError(form, "PhoneNumber"));
    }

    // ---------- Choices: a browser can post any value ----------

    [Fact]
    public void Intake_Missing_IsRejected()
    {
        var form = TestData.ValidForm();
        form.Intake = null;

        Assert.True(HasError(form, "Intake"));
    }

    [Fact]
    public void Intake_NotSet_IsRejected()
    {
        var form = TestData.ValidForm();
        form.Intake = Intake.NotSet;

        Assert.True(HasError(form, "Intake"));
    }

    [Fact]
    public void Intake_ValueThatIsNotInTheEnum_IsRejected()
    {
        var form = TestData.ValidForm();
        form.Intake = (Intake)99;

        Assert.True(HasError(form, "Intake"));
    }

    [Fact]
    public void StudyMode_NotSet_IsRejected()
    {
        var form = TestData.ValidForm();
        form.StudyMode = StudyMode.NotSet;

        Assert.True(HasError(form, "StudyMode"));
    }

    [Fact]
    public void StudyMode_ValueThatIsNotInTheEnum_IsRejected()
    {
        var form = TestData.ValidForm();
        form.StudyMode = (StudyMode)99;

        Assert.True(HasError(form, "StudyMode"));
    }

    [Fact]
    public void Gender_IsOptional()
    {
        var form = TestData.ValidForm();
        form.Gender = null;

        Assert.False(HasError(form, "Gender"));
    }

    [Fact]
    public void Gender_ValueThatIsNotInTheEnum_IsRejected()
    {
        var form = TestData.ValidForm();
        form.Gender = (Gender)99;

        Assert.True(HasError(form, "Gender"));
    }

    // ---------- Consent and the admission reference ----------

    [Fact]
    public void Consent_NotGiven_IsRejected()
    {
        var form = TestData.ValidForm();
        form.ConsentGiven = false;

        Assert.True(HasError(form, "ConsentGiven"));
    }

    [Theory]
    [InlineData("ADM/2026/001", true)]
    [InlineData("ref-1.2", true)]
    [InlineData("AB 12!", false)]
    [InlineData("<x>", false)]
    public void AdmissionReference_AllowsOnlyLettersDigitsAndSimplePunctuation(string reference, bool shouldBeAccepted)
    {
        var form = TestData.ValidForm();
        form.AdmissionReference = reference;

        Assert.Equal(shouldBeAccepted, !HasError(form, "AdmissionReference"));
    }

    // ---------- Known behaviour, documented ----------

    [Fact]
    public void CrossFieldRules_OnlyRunAfterTheSimpleRulesPass()
    {
        var form = TestData.ValidForm();
        form.FirstName = "";     // a simple rule fails
        form.IdNumber = "123";   // the cross-field ID rule would also fail

        var errors = FormValidator.Validate(form);

        Assert.True(FormValidator.HasErrorFor(errors, "FirstName"));
        Assert.False(FormValidator.HasErrorFor(errors, "IdNumber"));
    }
}