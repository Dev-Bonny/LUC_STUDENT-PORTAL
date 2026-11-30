using LUC.StudentPortal.Data;
using LUC.StudentPortal.Models;

namespace LUC.StudentPortal.Services;

public interface IRegistrationService
{
    Task<RegistrationResult> SubmitAsync(
        string userId, string email, RegistrationFormViewModel form,
        CancellationToken cancellationToken = default);

    Task<RegistrationSubmission?> GetForUserAsync(
        string userId, CancellationToken cancellationToken = default);
}