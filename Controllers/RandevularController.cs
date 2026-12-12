using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;
using VeterinerKlinikYonetimi.Services;

namespace VeterinerKlinikYonetimi.Controllers;

[Authorize(Roles = ClinicRoles.Member + "," + ClinicRoles.Admin + "," + ClinicRoles.Veterinarian)]
public sealed class RandevularController(ClinicDbContext db, PetRecords pets, AppointmentBooking booking,
    AppointmentRecords records) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await records.ListAsync(User));

    [HttpGet]
    public async Task<IActionResult> Detay(int id)
    {
        var appointment = await records.DetailAsync(User, id);
        return appointment is null ? NotFound() : View(appointment);
    }

    [Authorize(Roles = ClinicRoles.Member)]
    [HttpGet]
    public Task<IActionResult> Yeni(int? petId, int? serviceId, DateOnly? date)
    {
        var search = petId.HasValue || serviceId.HasValue || date.HasValue || !ModelState.IsValid;
        return ShowFormAsync(petId, serviceId, date, search);
    }

    [Authorize(Roles = ClinicRoles.Member)]
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id, int? petId, int? serviceId, DateOnly? date)
    {
        var editing = await records.DetailAsync(User, id);
        if (editing is null)
        {
            return NotFound();
        }

        if (editing.Status != AppointmentStatus.Pending)
        {
            return await ShowFailureAsync(id, BookingFailure.Changed);
        }

        var originalDate = DateOnly.FromDateTime(ClinicClock.ToLocal(editing.StartsAtUtc));
        return await ShowFormAsync(petId ?? editing.PetId, serviceId ?? editing.ServiceId,
            date ?? originalDate, search: true, editing);
    }

    [Authorize(Roles = ClinicRoles.Member)]
    [HttpPost]
    public Task<IActionResult> Olustur(AppointmentInput input) => SaveAsync(input, null);

    [Authorize(Roles = ClinicRoles.Member)]
    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, int? revision, AppointmentInput input)
    {
        var editing = await records.DetailAsync(User, id);
        if (editing is null)
        {
            return NotFound();
        }

        if (editing.Status != AppointmentStatus.Pending || editing.Revision != revision)
        {
            return await ShowFailureAsync(id, BookingFailure.Changed);
        }

        return await SaveAsync(input, editing);
    }

    private async Task<IActionResult> SaveAsync(AppointmentInput input, AppointmentDetails? editing)
    {
        if (!ModelState.IsValid)
        {
            Response.StatusCode = StatusCodes.Status400BadRequest;
            ModelState.AddModelError(string.Empty, "Hayvanı, hizmeti, tarihi ve uygun saati tekrar seçin.");
            return await ShowFormAsync(input.PetId, input.ServiceId, input.Date, search: false, editing);
        }

        var result = await booking.BookAsync(User, input.PetId, input.ServiceId, input.VeterinarianId,
            input.Date!.Value, input.StartTime!.Value, input.QuotedDurationMinutes!.Value, input.QuotedPriceKurus!.Value,
            editing?.Id, editing?.Revision);
        if (result.AppointmentId is int id)
        {
            return RedirectToAction(nameof(Detay), new { id });
        }

        if (result.Failure == BookingFailure.Missing)
        {
            return NotFound();
        }

        if (result.Failure == BookingFailure.Changed)
        {
            return await ShowFailureAsync(editing!.Id, BookingFailure.Changed);
        }

        var conflict = result.Failure is BookingFailure.Unavailable or BookingFailure.TermsChanged;
        Response.StatusCode = conflict ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
        ModelState.AddModelError(string.Empty, result.Failure switch
        {
            BookingFailure.TermsChanged => "Hizmetin süresi veya ücreti güncellendi. Yeni bilgileri kontrol edip saat seçin.",
            BookingFailure.Unavailable => "Seçilen saat uygun değil. Güncellenen listeden başka bir saat seçin.",
            _ => "Bugün veya ileri bir tarih seçin."
        });
        return await ShowFormAsync(input.PetId, input.ServiceId, input.Date, search: conflict, editing);
    }

    [Authorize(Roles = ClinicRoles.Member)]
    [HttpPost]
    public Task<IActionResult> Sil(int id, int? revision) => ApplyAsync(id, revision, AppointmentAction.Delete);

    [Authorize(Roles = ClinicRoles.Admin + "," + ClinicRoles.Veterinarian)]
    [HttpPost]
    public Task<IActionResult> Onayla(int id, int? revision) => ApplyAsync(id, revision, AppointmentAction.Approve);

    [Authorize(Roles = ClinicRoles.Admin + "," + ClinicRoles.Veterinarian)]
    [HttpPost]
    public Task<IActionResult> Reddet(int id, int? revision) => ApplyAsync(id, revision, AppointmentAction.Reject);

    [Authorize(Roles = ClinicRoles.Veterinarian)]
    [HttpPost]
    public Task<IActionResult> Tamamla(int id, int? revision, string? examinationNote) =>
        ApplyAsync(id, revision, AppointmentAction.Complete, examinationNote);

    private async Task<IActionResult> ApplyAsync(int id, int? revision, AppointmentAction action, string? note = null)
    {
        if (revision is null || !ModelState.IsValid)
        {
            return BadRequest();
        }

        var failure = await records.ApplyAsync(User, id, revision.Value, action, note);
        if (failure.HasValue)
        {
            return await ShowFailureAsync(id, failure.Value);
        }

        return action == AppointmentAction.Delete
            ? RedirectToAction(nameof(Index))
            : RedirectToAction(nameof(Detay), new { id });
    }

    private async Task<IActionResult> ShowFailureAsync(int id, BookingFailure failure)
    {
        if (failure == BookingFailure.Missing)
        {
            return NotFound();
        }

        var appointment = await records.DetailAsync(User, id);
        if (appointment is null)
        {
            return NotFound();
        }

        Response.StatusCode = failure == BookingFailure.InvalidNote ? StatusCodes.Status400BadRequest : StatusCodes.Status409Conflict;
        ModelState.AddModelError(string.Empty, failure switch
        {
            BookingFailure.InvalidNote => $"1 ile {AppointmentRecords.MaxNoteLength} karakter arasında bir muayene notu yazın.",
            BookingFailure.TooEarly => "Randevu başlamadan muayeneyi tamamlayamazsınız.",
            _ => "Randevu değişti veya bu işlem için uygun durumda değil. Güncel bilgileri kontrol edin."
        });
        return View(nameof(Detay), appointment);
    }

    private async Task<IActionResult> ShowFormAsync(int? petId, int? serviceId, DateOnly? date, bool search,
        AppointmentDetails? editing = null)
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
                availability = await booking.SearchAsync(User, petId.Value, serviceId.Value, date.Value, editing?.Id);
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
            availability is { Failure: null }, availability?.Service, availability?.Slots ?? [], editing);
        return View(nameof(Yeni), page);
    }
}
