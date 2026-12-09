using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;

namespace VeterinerKlinikYonetimi.Controllers;

public sealed class HomeController(ClinicDbContext db) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var clinic = await db.Clinics.AsSplitQuery()
            .Select(clinic => new ClinicOverview(
                clinic.Name,
                clinic.Services.OrderBy(service => service.Name)
                    .Select(service => new ServiceSummary(service.Name, service.DurationMinutes, service.PriceKurus))
                    .ToList(),
                clinic.WorkHours.Where(hour => hour.VeterinarianId == null)
                    .OrderBy(hour => ((int)hour.Day + 6) % 7)
                    .Select(hour => new HoursSummary(hour.Day, hour.OpensAt, hour.ClosesAt))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);

        return clinic is null ? NotFound() : View(clinic);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();
}
