using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;

namespace VeterinerKlinikYonetimi.Controllers;

[Authorize(Roles = ClinicRoles.Admin)]
public sealed class CalismaSaatleriController(ClinicDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? hekimId)
    {
        var schedule = await FindSchedule(hekimId);
        if (schedule is null)
        {
            return NotFound();
        }

        var hours = await Hours(schedule).AsNoTracking().OrderBy(row => ((int)row.Day + 6) % 7).ToListAsync();
        return View(new WorkHoursPage(schedule.Title, hekimId, hours));
    }

    [HttpGet]
    public async Task<IActionResult> Duzenle(int? id, int? hekimId)
    {
        var schedule = await FindSchedule(hekimId);
        if (schedule is null)
        {
            return NotFound();
        }

        var input = new WorkHoursInput { VeterinarianId = hekimId, ScheduleName = schedule.Title, Day = DayOfWeek.Monday };
        if (id is not null)
        {
            var row = await Hours(schedule).AsNoTracking().SingleOrDefaultAsync(hour => hour.Id == id);
            if (row is null)
            {
                return NotFound();
            }

            input.Id = row.Id;
            input.Day = row.Day;
            input.OpensAt = row.OpensAt;
            input.ClosesAt = row.ClosesAt;
        }

        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int? id, int? hekimId, WorkHoursInput input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var schedule = await FindSchedule(hekimId);
        if (schedule is null)
        {
            return NotFound();
        }

        var rows = Hours(schedule);
        var row = id is null
            ? new WorkHour { ClinicId = schedule.ClinicId, VeterinarianId = hekimId }
            : await rows.SingleOrDefaultAsync(hour => hour.Id == id);
        if (row is null)
        {
            return NotFound();
        }

        input.Id = id;
        input.VeterinarianId = hekimId;
        input.ScheduleName = schedule.Title;

        if (input.OpensAt >= input.ClosesAt)
        {
            ModelState.AddModelError(nameof(input.ClosesAt), "Bitiş saati başlangıç saatinden sonra olmalı.");
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        if (await rows.AnyAsync(hour => hour.Day == input.Day && hour.Id != id))
        {
            ModelState.AddModelError(nameof(input.Day), "Bu gün için zaten bir aralık var. Mevcut kaydı düzenleyin.");
            return View(input);
        }

        row.Day = input.Day!.Value;
        row.OpensAt = input.OpensAt!.Value;
        row.ClosesAt = input.ClosesAt!.Value;
        if (id is null)
        {
            db.WorkHours.Add(row);
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Index), new { hekimId });
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id, int? hekimId)
    {
        var schedule = await FindSchedule(hekimId);
        if (schedule is null)
        {
            return NotFound();
        }

        var deleted = await Hours(schedule).Where(hour => hour.Id == id).ExecuteDeleteAsync();
        return deleted == 0 ? NotFound() : RedirectToAction(nameof(Index), new { hekimId });
    }

    private IQueryable<WorkHour> Hours(Schedule schedule) => db.WorkHours.Where(hour =>
        hour.ClinicId == schedule.ClinicId && hour.VeterinarianId == schedule.VeterinarianId);

    private async Task<Schedule?> FindSchedule(int? hekimId)
    {
        var clinicId = await db.Clinics.Select(clinic => clinic.Id).SingleAsync();
        if (hekimId is null)
        {
            return new Schedule(clinicId, null, "Klinik çalışma saatleri");
        }

        var name = await db.Veterinarians.Where(vet => vet.Id == hekimId).Select(vet => vet.Name).SingleOrDefaultAsync();
        return name is null ? null : new Schedule(clinicId, hekimId, name + " · Müsaitlik");
    }

    private sealed record Schedule(int ClinicId, int? VeterinarianId, string Title);
}
