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

    public RegistrationController(
        IRegistrationService service,
        IRegistrationLookups lookups,
        UserManager<ApplicationUser> userManager,
        IOptions<RegistrationOptions> options)
    {
        _service = service;
        _lookups = lookups;
        _userManager = userManager;
        _options = options.Value;
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User)!;
        if (await _service.GetForUserAsync(userId, cancellationToken) is not null)
            return RedirectToAction(nameof(Status));

        var model = new RegistrationFormViewModel { NationalityCode = "KEN" };
        await PopulateAsync(model, cancellationToken);
        return View(model);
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
                TempData["Success"] = "Your registration has been received.";
                return RedirectToAction(nameof(Status));
            }

            if (result.AlreadySubmitted)
                return RedirectToAction(nameof(Status));

            foreach (var error in result.Errors)
                ModelState.AddModelError(error.Field ?? string.Empty, error.Message);
        }

        await PopulateAsync(model, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Status(CancellationToken cancellationToken)
    {
        var userId = _userManager.GetUserId(User)!;
        var s = await _service.GetForUserAsync(userId, cancellationToken);
        if (s is null)
            return RedirectToAction(nameof(Create));

        var model = new RegistrationStatusViewModel(
            $"{NameFormatting.ToTitleCase(s.FirstName)} {NameFormatting.ToTitleCase(s.LastName)}",
            s.ProgrammeCode, s.Intake,
            s.AcademicYear, s.Status, s.StudentNumber, s.CreatedAtUtc, s.UpdatedAtUtc);

        return View(model);
    }

    private async Task PopulateAsync(RegistrationFormViewModel model, CancellationToken cancellationToken)
    {
        var programmes = await _lookups.GetProgrammesAsync(cancellationToken);
        var countries = await _lookups.GetCountriesAsync(cancellationToken);

        model.Programmes = programmes.Select(p => new SelectListItem($"{p.Name} ({p.Code})", p.Code)).ToList();
        model.Countries = countries.Select(c => new SelectListItem(c.Name, c.Code)).ToList();
        model.Genders = EnumOptions.For<Gender>();
        model.DocumentTypes = EnumOptions.For<IdDocumentType>();
        model.Intakes = EnumOptions.For<Intake>();
        model.StudyModes = EnumOptions.For<StudyMode>();
        model.AcademicYear = _options.AcademicYear;
        model.Email = User.Identity?.Name ?? string.Empty;
    }
}