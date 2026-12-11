using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;
using VeterinerKlinikYonetimi.Services;

namespace VeterinerKlinikYonetimi.Controllers;

[Authorize(Roles = ClinicRoles.Member)]
public sealed class RandevularController(ClinicDbContext db, PetRecords pets, AppointmentBooking booking) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await booking.MemberListAsync(User));

    [HttpGet]
    public async Task<IActionResult> Detay(int id)
    {
        var appointment = await booking.MemberDetailAsync(User, id);
        return appointment is null ? NotFound() : View(appointment);
    }

    [HttpGet]
    public Task<IActionResult> Yeni(int? petId, int? serviceId, DateOnly? date)
    {
        var search = petId.HasValue || serviceId.HasValue || date.HasValue || !ModelState.IsValid;
        return ShowFormAsync(petId, serviceId, date, search);
    }

    [HttpPost]
    public async Task<IActionResult> Olustur(AppointmentInput input)
    {
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            ModelState.AddModelError(string.Empty, "Hayvanı, hizmeti, tarihi ve uygun saati tekrar seçin.");
            return await ShowFormAsync(input.PetId, input.ServiceId, input.Date, search: false);
        }

        var result = await booking.BookAsync(User, input.PetId, input.ServiceId, input.VeterinarianId,
            input.Date!.Value, input.StartTime!.Value, input.QuotedDurationMinutes!.Value, input.QuotedPriceKurus!.Value);
        if (result.AppointmentId is int id)
        {
            return RedirectToAction(nameof(Detay), new { id });
        }

        if (result.Failure == BookingFailure.Missing)
        {
            return NotFound();
        }

        var conflict = result.Failure is BookingFailure.Unavailable or BookingFailure.TermsChanged;
        Response.StatusCode = conflict ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
        ModelState.AddModelError(string.Empty, result.Failure switch
        {
            BookingFailure.TermsChanged => "Hizmetin süresi veya ücreti güncellendi. Yeni bilgileri kontrol edip saat seçin.",
            BookingFailure.Unavailable => "Seçilen saat uygun değil. Güncellenen listeden başka bir saat seçin.",
            _ => "Bugün veya ileri bir tarih seçin."
        });
        return await ShowFormAsync(input.PetId, input.ServiceId, input.Date, search: conflict);
    }

    private async Task<IActionResult> ShowFormAsync(int? petId, int? serviceId, DateOnly? date, bool search)
    {
        AppointmentAvailability? availability = null;
        if (search)
        {
            if (petId is null || serviceId is null || date is null)
            {
                ModelState.AddModelError(string.Empty, "Hayvanı, hizmeti ve tarihi seçin.");
            }
            else
            {
                availability = await booking.SearchAsync(User, petId.Value, serviceId.Value, date.Value);
                if (availability.Failure == BookingFailure.Missing)
                {
                    return NotFound();
                }

                if (availability.Failure == BookingFailure.InvalidDate)
                {
                    ModelState.AddModelError(string.Empty, "Bugün veya ileri bir tarih seçin.");
                }
            }
        }

        var ownedPets = await pets.OwnedBy(User).OrderBy(pet => pet.Name)
            .Select(pet => new { pet.Id, pet.Name }).ToListAsync();
        var services = await db.Services.OrderBy(service => service.Name)
            .Select(service => new { service.Id, service.Name }).ToListAsync();
        var page = new AppointmentSearchPage(petId, serviceId, date ?? ClinicClock.Today,
            new SelectList(ownedPets, "Id", "Name", petId), new SelectList(services, "Id", "Name", serviceId),
            availability is { Failure: null }, availability?.Service, availability?.Slots ?? []);
        return View(nameof(Yeni), page);
    }
}
