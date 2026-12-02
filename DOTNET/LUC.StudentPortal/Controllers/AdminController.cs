using LUC.StudentPortal.Data;
using LUC.StudentPortal.Integration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LUC.StudentPortal.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class AdminController : Controller
{
    private readonly IBusinessCentralClient _businessCentral;

    public AdminController(IBusinessCentralClient businessCentral)
    {
        _businessCentral = businessCentral;
    }

    public IActionResult Index() => View();

    public async Task<IActionResult> Integration(CancellationToken cancellationToken) =>
        View(await _businessCentral.CheckConnectionAsync(cancellationToken));
}