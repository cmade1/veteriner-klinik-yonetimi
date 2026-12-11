using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;
using VeterinerKlinikYonetimi.Services;

namespace VeterinerKlinikYonetimi.Controllers;

[Authorize(Roles = ClinicRoles.Admin + "," + ClinicRoles.Member)]
public sealed class HayvanlarController(ClinicDbContext db, PetRecords records) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() =>
        View(await records.VisibleTo(User).AsNoTracking().Include(pet => pet.Owner)
            .OrderBy(pet => pet.Name).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Detay(int id)
    {
        var details = await records.FindDetailsAsync(User, id);
        return details is null ? NotFound() : View(details);
    }

    [HttpGet, Authorize(Roles = ClinicRoles.Member)]
    public async Task<IActionResult> Duzenle(int? id)
    {
        if (id is null)
        {
            return View(new PetInput());
        }

        var pet = await records.OwnedBy(User).AsNoTracking().SingleOrDefaultAsync(row => row.Id == id);
        if (pet is null)
        {
            return NotFound();
        }

        return View(new PetInput
        {
            Id = pet.Id,
            Name = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            BirthDate = pet.BirthDate,
            WeightKg = PetInput.FormatWeight(pet.WeightGrams)
        });
    }

    [HttpPost, Authorize(Roles = ClinicRoles.Member)]
    public async Task<IActionResult> Duzenle(int? id, PetInput input)
    {
        var ownerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (ownerId is null)
        {
            return Forbid();
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var pet = id is null ? new Pet { OwnerId = ownerId }
            : await records.OwnedBy(User).SingleOrDefaultAsync(row => row.Id == id);
        if (pet is null)
        {
            return NotFound();
        }

        input.Id = id;
        if (input.BirthDate > ClinicClock.Today)
        {
            ModelState.AddModelError(nameof(input.BirthDate), "Doğum tarihi gelecekte olamaz.");
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var birthDate = input.BirthDate!.Value;
        if (id is not null && pet.BirthDate != birthDate && await db.Vaccinations.AnyAsync(
            vaccine => vaccine.PetId == pet.Id && vaccine.AppliedOn < birthDate))
        {
            ModelState.AddModelError(nameof(input.BirthDate), "Doğum tarihi mevcut aşıların uygulama tarihinden sonra olamaz.");
            return View(input);
        }

        pet.Name = input.Name.Trim();
        pet.Species = input.Species.Trim();
        pet.Breed = input.Breed.Trim();
        pet.BirthDate = birthDate;
        pet.WeightGrams = input.ReadWeightGrams();
        if (id is null)
        {
            db.Pets.Add(pet);
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Detay), new { id = pet.Id });
    }

    [HttpPost, Authorize(Roles = ClinicRoles.Member)]
    public async Task<IActionResult> Sil(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var pet = records.OwnedBy(User).Where(row => row.Id == id);
        if (!await pet.AnyAsync())
        {
            return NotFound();
        }

        if (await db.Appointments.AnyAsync(row => row.PetId == id))
        {
            TempData["PetError"] = "Randevuyla bağlantılı hayvan silinemez.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        await pet.ExecuteDeleteAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Index));
    }
}
