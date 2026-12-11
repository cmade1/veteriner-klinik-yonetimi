using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;

namespace VeterinerKlinikYonetimi.Controllers;

[Authorize(Roles = ClinicRoles.Admin)]
public sealed class HizmetlerController(ClinicDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() =>
        View(await db.Services.AsNoTracking().OrderBy(service => service.Name).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Duzenle(int? id)
    {
        if (id is null)
        {
            return View(new ServiceInput());
        }

        var service = await db.Services.FindAsync(id.Value);
        if (service is null)
        {
            return NotFound();
        }

        return View(new ServiceInput
        {
            Id = service.Id,
            Name = service.Name,
            DurationMinutes = service.DurationMinutes,
            Price = (service.PriceKurus / 100m).ToString("0.00", CultureInfo.GetCultureInfo("tr-TR"))
        });
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int? id, ServiceInput input)
    {
        var service = id is null ? new Service() : await db.Services.FindAsync(id.Value);
        if (service is null)
        {
            return NotFound();
        }

        input.Id = id;
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        service.Name = input.Name.Trim();
        service.DurationMinutes = input.DurationMinutes!.Value;
        service.PriceKurus = input.ReadPriceKurus();

        if (id is null)
        {
            service.ClinicId = await db.Clinics.Select(clinic => clinic.Id).SingleAsync();
            db.Services.Add(service);
        }

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var service = await db.Services.FindAsync(id);
        if (service is null)
        {
            return NotFound();
        }

        if (await db.Appointments.AnyAsync(row => row.ServiceId == id))
        {
            TempData["ManagementError"] = "Randevuyla bağlantılı hizmet silinemez.";
            return RedirectToAction(nameof(Index));
        }

        db.Services.Remove(service);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Index));
    }
}
