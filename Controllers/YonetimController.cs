using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinikYonetimi.Models;

namespace VeterinerKlinikYonetimi.Controllers;

[Authorize(Roles = ClinicRoles.Admin)]
public sealed class YonetimController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();
}
