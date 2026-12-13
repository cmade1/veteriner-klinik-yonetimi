using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;
using VeterinerKlinikYonetimi.Services;

namespace VeterinerKlinikYonetimi.Controllers;

[ApiController]
[Route("api")]
[Authorize(Roles = ClinicRoles.Member + "," + ClinicRoles.Veterinarian + "," + ClinicRoles.Admin)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ClinicApiController(ClinicDbContext db, AppointmentRecords records) : ControllerBase
{
    [HttpGet("veterinerler")]
    public async Task<ActionResult<List<VeterinarianDto>>> Veterinarians(
        [FromQuery, Range(1, int.MaxValue)] int? hizmetId, CancellationToken cancellationToken)
    {
        var vets = db.Veterinarians.AsQueryable();
        if (hizmetId is int id)
        {
            if (!await db.Services.AnyAsync(service => service.Id == id, cancellationToken))
            {
                return NotFound();
            }

            vets = vets.Where(vet => vet.Services.Any(service => service.Id == id));
        }

        return await vets.OrderBy(vet => vet.Name).ThenBy(vet => vet.Id)
            .Select(vet => new VeterinarianDto(vet.Id, vet.Name, vet.Specialty))
            .ToListAsync(cancellationToken);
    }

    [HttpGet("hizmetler")]
    public Task<List<ServiceDto>> Services(CancellationToken cancellationToken) =>
        db.Services.OrderBy(service => service.Name)
            .Select(service => new ServiceDto(service.Id, service.Name, service.DurationMinutes,
                service.PriceKurus / 100m))
            .ToListAsync(cancellationToken);

    [HttpGet("randevular")]
    public Task<List<AppointmentDto>> Appointments(CancellationToken cancellationToken) =>
        records.VisibleTo(User).OrderByDescending(row => row.StartsAtUtc).ThenBy(row => row.Id)
            .Select(row => new AppointmentDto(row.Id, row.Pet.Name, row.Service.Name, row.Veterinarian.Name,
                DateTime.SpecifyKind(row.StartsAtUtc, DateTimeKind.Utc), row.DurationMinutes,
                row.PriceKurus / 100m, row.Status))
            .ToListAsync(cancellationToken);

    [Authorize(Roles = ClinicRoles.Admin)]
    [HttpGet("raporlar/hizmetler")]
    public Task<List<ServiceReportDto>> ServiceReport(CancellationToken cancellationToken)
    {
        var totals = db.Appointments.GroupBy(row => row.ServiceId)
            .Select(group => new
            {
                ServiceId = group.Key,
                Total = group.Count(),
                Completed = group.Count(row => row.Status == AppointmentStatus.Completed),
                RevenueKurus = group.Sum(row => row.Status == AppointmentStatus.Completed ? (long)row.PriceKurus : 0L)
            });

        // Keep services without bookings in the report and convert to lira only after summing.
        var report = from service in db.Services
                     join total in totals on service.Id equals total.ServiceId into matches
                     from total in matches.DefaultIfEmpty()
                     orderby service.Name
                     select new ServiceReportDto(service.Id, service.Name, (int?)total.Total ?? 0,
                         (int?)total.Completed ?? 0, ((long?)total.RevenueKurus ?? 0L) / 100m);

        return report.ToListAsync(cancellationToken);
    }
}
