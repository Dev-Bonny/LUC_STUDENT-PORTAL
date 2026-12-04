using LUC.StudentPortal.Data;
using LUC.StudentPortal.Models;
using LUC.StudentPortal.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;

namespace LUC.StudentPortal.Controllers;

[Authorize(Roles = AppRoles.Student)]
public class RegistrationController : Controller
{
    private readonly IRegistrationService _service;
    private readonly IRegistrationLookups _lookups;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RegistrationOptions _options;
    
    private readonly ISubmissionSyncService _sync;
    public RegistrationController(
        IRegistrationService service,
        IRegistrationLookups lookups,
        ISubmissionSyncService sync,
        UserManager<ApplicationUser> userManager,
        IOptions<RegistrationOptions> options)
    {
        _service = service;
        _lookups = lookups;
        _userManager = userManager;
        _options = options.Value;
         _sync = sync;
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User)!;
        if (await _service.GetForUserAsync(userId, cancellationToken) is not null)
            return RedirectToAction(nameof(Status));

        var model = new RegistrationFormViewModel { NationalityCode = "KEN" };
        return await TryPopulateAsync(model, cancellationToken) ? View(model) : Unavailable();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        RegistrationFormViewModel model, CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        if (ModelState.IsValid)
        {
            var result = await _service.SubmitAsync(user.Id, user.Email!, model, cancellationToken);

            if (result.Succeeded)
                {
                    // A quick first attempt, so the student usually sees the outcome straight away.
                    await _sync.TrySyncQuicklyAsync(result.SubmissionId!.Value, cancellationToken);
                    TempData["Success"] = "Your registration has been received.";
                    return RedirectToAction(nameof(Status));
                }

            if (result.AlreadySubmitted)
                return RedirectToAction(nameof(Status));

            foreach (var error in result.Errors)
                ModelState.AddModelError(error.Field ?? string.Empty, error.Message);
        }

        return await TryPopulateAsync(model, cancellationToken) ? View(model) : Unavailable();
    }

    [HttpGet]
    public async Task<IActionResult> Status(CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User)!;
        var s = await _service.GetForUserAsync(userId, cancellationToken);
        if (s is null)
            return RedirectToAction(nameof(Create));

        var model = new RegistrationStatusViewModel(
            $"{s.FirstName} {s.LastName}", s.ProgrammeCode, s.Intake,
            s.AcademicYear, s.Status, s.StudentNumber, s.CreatedAtUtc, s.UpdatedAtUtc);

        return View(model);
    }

    private IActionResult Unavailable()
    {
        Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return View("Unavailable");
    }

    private async Task<bool> TryPopulateAsync(RegistrationFormViewModel model, CancellationToken cancellationToken)
    {
        try
        {
            var programmes = await _lookups.GetProgrammesAsync(cancellationToken);
            var countries = await _lookups.GetCountriesAsync(cancellationToken);

            model.Programmes = programmes.Select(p => new SelectListItem($"{p.Name} ({p.Code})", p.Code)).ToList();
            model.Countries = countries.Select(c => new SelectListItem(c.Name, c.Code)).ToList();
        }
        catch (LookupUnavailableException)
        {
            return false;
        }

        model.Genders = EnumOptions.For<Gender>();
        model.DocumentTypes = EnumOptions.For<IdDocumentType>();
        model.Intakes = EnumOptions.For<Intake>();
        model.StudyModes = EnumOptions.For<StudyMode>();
        model.AcademicYear = _options.AcademicYear;
        model.Email = User.Identity?.Name ?? string.Empty;
        return true;
    }
}