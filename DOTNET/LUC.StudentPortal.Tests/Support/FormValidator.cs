using System.ComponentModel.DataAnnotations;
using LUC.StudentPortal.Models;

namespace LUC.StudentPortal.Tests.Support;

public static class FormValidator
{
    // Runs the attribute rules, then IValidatableObject.Validate, the same way MVC does.
    // Like MVC, the cross-field Validate() runs only when the attribute rules all pass.
    public static List<ValidationResult> Validate(RegistrationFormViewModel model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    public static bool HasErrorFor(IEnumerable<ValidationResult> results, string member) =>
        results.Any(r => r.MemberNames.Contains(member));
}