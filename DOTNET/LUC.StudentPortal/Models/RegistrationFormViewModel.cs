using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using LUC.StudentPortal.Data;
using LUC.StudentPortal.Services;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LUC.StudentPortal.Models;

public class RegistrationFormViewModel : IValidatableObject
{
    private const string NamePattern = @"^\p{L}[\p{L}\p{M} '’\-]*$";
    private const string NameMessage = "Use letters, spaces, hyphens and apostrophes only.";

    [Required(ErrorMessage = "Enter your first name.")]
    [StringLength(50)]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [StringLength(50)]
    [Display(Name = "Middle name (optional)")]
    public string? MiddleName { get; set; }

    [Required(ErrorMessage = "Enter your last name.")]
    [StringLength(50)]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your date of birth.")]
    [DataType(DataType.Date)]
    [Display(Name = "Date of birth")]
    public DateOnly? DateOfBirth { get; set; }

    [Display(Name = "Gender (optional)")]
    public Gender? Gender { get; set; }

    [Required(ErrorMessage = "Select your nationality.")]
    [StringLength(10)]
    [Display(Name = "Nationality")]
    public string NationalityCode { get; set; } = string.Empty;

    [Display(Name = "ID document type")]
    public IdDocumentType? DocumentType { get; set; }

    [Required(ErrorMessage = "Enter your ID or passport number.")]
    [StringLength(30)]
    [Display(Name = "ID / passport number")]
    public string IdNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter your phone number.")]
    [StringLength(30)]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "Postal address (optional)")]
    public string? PostalAddress { get; set; }

    [Required(ErrorMessage = "Select a programme.")]
    [StringLength(20)]
    [Display(Name = "Programme")]
    public string ProgrammeCode { get; set; } = string.Empty;

    [Display(Name = "Intake")]
    public Intake? Intake { get; set; }

    [Display(Name = "Study mode")]
    public StudyMode? StudyMode { get; set; }

    [StringLength(30)]
    [RegularExpression(@"^[A-Za-z0-9/\-\.]*$",
        ErrorMessage = "Use letters, digits, slashes, hyphens and full stops only.")]
    [Display(Name = "Admission reference (optional)")]
    public string? AdmissionReference { get; set; }

    [Display(Name = "I confirm the details above are correct and I agree to LUC processing them for my registration.")]
    public bool ConsentGiven { get; set; }

        // Display-only: filled by the controller, never accepted from the browser.
    [BindNever, ValidateNever]
    public string Email { get; set; } = string.Empty;

    [BindNever, ValidateNever]
    public string AcademicYear { get; set; } = string.Empty;

    [BindNever, ValidateNever]
    public List<SelectListItem> Programmes { get; set; } = new();

    [BindNever, ValidateNever]
    public List<SelectListItem> Countries { get; set; } = new();

    [BindNever, ValidateNever]
    public List<SelectListItem> Genders { get; set; } = new();

    [BindNever, ValidateNever]
    public List<SelectListItem> DocumentTypes { get; set; } = new();

    [BindNever, ValidateNever]
    public List<SelectListItem> Intakes { get; set; } = new();

    [BindNever, ValidateNever]
    public List<SelectListItem> StudyModes { get; set; } = new();
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (HasInvalidName(FirstName))
            yield return new ValidationResult(NameMessage, new[] { nameof(FirstName) });

        if (HasInvalidName(MiddleName))
            yield return new ValidationResult(NameMessage, new[] { nameof(MiddleName) });

        if (HasInvalidName(LastName))
            yield return new ValidationResult(NameMessage, new[] { nameof(LastName) });

        if (DateOfBirth is { } dob)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var earliest = today.AddYears(-80);
            var latest = today.AddYears(-16);
            if (dob < earliest || dob > latest)
                yield return new ValidationResult(
                    $"Date of birth must be between {earliest:dd MMM yyyy} and {latest:dd MMM yyyy}.",
                    new[] { nameof(DateOfBirth) });
        }

        if (!IsChosen(DocumentType))
        {
            yield return new ValidationResult("Select your ID document type.",
                new[] { nameof(DocumentType) });
        }
        else if (!string.IsNullOrWhiteSpace(IdNumber))
        {
            var number = IdNumber.Trim();
            if (DocumentType == IdDocumentType.NationalID && !Regex.IsMatch(number, @"^\d{7,8}$"))
                yield return new ValidationResult("A national ID number has 7 or 8 digits.",
                    new[] { nameof(IdNumber) });
            else if (DocumentType == IdDocumentType.Passport && !Regex.IsMatch(number, @"^[A-Za-z0-9]{6,15}$"))
                yield return new ValidationResult("A passport number has 6 to 15 letters and digits.",
                    new[] { nameof(IdNumber) });
        }

        if (!string.IsNullOrWhiteSpace(PhoneNumber) && !PhoneNumbers.TryNormalize(PhoneNumber, out _))
            yield return new ValidationResult(
                "Enter a valid phone number, for example 0712 345 678 or +254 712 345 678.",
                new[] { nameof(PhoneNumber) });

        if (!IsChosen(Intake))
            yield return new ValidationResult("Select an intake.", new[] { nameof(Intake) });

        if (!IsChosen(StudyMode))
            yield return new ValidationResult("Select a study mode.", new[] { nameof(StudyMode) });

        if (Gender is { } gender && !Enum.IsDefined(gender))
            yield return new ValidationResult("Select a valid option.", new[] { nameof(Gender) });

        if (!ConsentGiven)
            yield return new ValidationResult("You must confirm before submitting.",
                new[] { nameof(ConsentGiven) });
    }

    // True only for a real enum value other than the NotSet placeholder (0).
    private static bool IsChosen<T>(T? value) where T : struct, Enum =>
        value is { } v && Enum.IsDefined(v) && Convert.ToInt32(v) != 0;

    private static bool HasInvalidName(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && !Regex.IsMatch(value.Trim(), NamePattern);
}
