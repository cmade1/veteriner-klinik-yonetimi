using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;
using VeterinerKlinikYonetimi.Services;

namespace VeterinerKlinikYonetimi.Controllers;

[Authorize(Roles = ClinicRoles.Admin)]
public sealed class AsilarController(ClinicDbContext db, PetRecords records) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Duzenle(int hayvanId, int? id)
    {
        var pet = await FindPetAsync(hayvanId);
        if (pet is null)
        {
            return NotFound();
        }

        var input = new VaccinationInput
        {
            PetId = hayvanId, PetName = pet.Name, PetBirthDate = pet.BirthDate, AppliedOn = ClinicClock.Today
        };
        if (id is not null)
        {
            var vaccine = await db.Vaccinations.AsNoTracking()
                .SingleOrDefaultAsync(row => row.PetId == hayvanId && row.Id == id);
            if (vaccine is null)
            {
                return NotFound();
            }

            input.Id = vaccine.Id;
            input.Name = vaccine.Name;
            input.AppliedOn = vaccine.AppliedOn;
            input.NextDoseOn = vaccine.NextDoseOn;
        }

        return View(input);
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int hayvanId, int? id, VaccinationInput input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var pet = await FindPetAsync(hayvanId);
        if (pet is null)
        {
            return NotFound();
        }

        var vaccine = id is null ? new Vaccination { PetId = hayvanId }
            : await db.Vaccinations.SingleOrDefaultAsync(row => row.PetId == hayvanId && row.Id == id);
        if (vaccine is null)
        {
            return NotFound();
        }

        input.Id = id;
        input.PetId = hayvanId;
        input.PetName = pet.Name;
        input.PetBirthDate = pet.BirthDate;
        if (input.AppliedOn > ClinicClock.Today)
        {
            ModelState.AddModelError(nameof(input.AppliedOn), "Uygulama tarihi gelecekte olamaz.");
        }
        else if (input.AppliedOn < pet.BirthDate)
        {
            ModelState.AddModelError(nameof(input.AppliedOn), "Uygulama tarihi hayvanın doğumundan önce olamaz.");
        }

        if (input.NextDoseOn <= input.AppliedOn)
        {
            ModelState.AddModelError(nameof(input.NextDoseOn), "Sonraki doz tarihi uygulama tarihinden sonra olmalı.");
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        vaccine.Name = input.Name.Trim();
        vaccine.AppliedOn = input.AppliedOn!.Value;
        vaccine.NextDoseOn = input.NextDoseOn!.Value;
        if (id is null)
        {
            db.Vaccinations.Add(vaccine);
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(HayvanlarController.Detay), "Hayvanlar", new { id = hayvanId });
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int hayvanId, int id)
    {
        var visiblePets = records.VisibleTo(User);
        var deleted = await db.Vaccinations.Where(vaccine => vaccine.Id == id && vaccine.PetId == hayvanId &&
            visiblePets.Any(pet => pet.Id == vaccine.PetId)).ExecuteDeleteAsync();
        return deleted == 0 ? NotFound()
            : RedirectToAction(nameof(HayvanlarController.Detay), "Hayvanlar", new { id = hayvanId });
    }

    private Task<PetForVaccination?> FindPetAsync(int id) => records.VisibleTo(User)
        .Where(pet => pet.Id == id)
        .Select(pet => new PetForVaccination(pet.Name, pet.BirthDate)).SingleOrDefaultAsync();

    private sealed record PetForVaccination(string Name, DateOnly BirthDate);
}
