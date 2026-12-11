using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;

namespace VeterinerKlinikYonetimi.Controllers;

[Authorize(Roles = ClinicRoles.Admin)]
public sealed class VeterinerlerController(ClinicDbContext db, UserManager<IdentityUser> users) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() =>
        View(await db.Veterinarians.AsNoTracking().Include(vet => vet.User).Include(vet => vet.Services)
            .OrderBy(vet => vet.Name).ToListAsync());

    [HttpGet]
    public async Task<IActionResult> Duzenle(int? id)
    {
        var input = new VeterinarianInput();
        if (id is int veterinarianId)
        {
            var vet = await db.Veterinarians.AsNoTracking().Include(v => v.User).Include(v => v.Services)
                .SingleOrDefaultAsync(v => v.Id == veterinarianId);
            if (vet is null)
            {
                return NotFound();
            }

            input.Id = vet.Id;
            input.Name = vet.Name;
            input.Specialty = vet.Specialty;
            input.Email = vet.User.Email;
            input.ServiceIds = vet.Services.Select(service => service.Id).ToArray();
        }

        return await ShowForm(input);
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int? id, VeterinarianInput input)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var vet = id is null ? new Veterinarian() : await db.Veterinarians.Include(v => v.User)
            .Include(v => v.Services).SingleOrDefaultAsync(v => v.Id == id);
        if (vet is null)
        {
            return NotFound();
        }

        input.Id = id;
        if (id is null)
        {
            if (string.IsNullOrWhiteSpace(input.Email))
            {
                ModelState.AddModelError(nameof(input.Email), "Hekimin e-posta adresini girin.");
            }

            if (string.IsNullOrWhiteSpace(input.Password))
            {
                ModelState.AddModelError(nameof(input.Password), "Hekimin ilk parolasını girin.");
            }
        }
        else
        {
            input.Email = vet.User.Email;
        }

        var ids = input.ServiceIds.Distinct().ToArray();
        var services = await db.Services.Where(service => ids.Contains(service.Id)).ToListAsync();
        if (services.Count != ids.Length)
        {
            ModelState.AddModelError(nameof(input.ServiceIds), "Listeden geçerli hizmetler seçin.");
        }

        if (!ModelState.IsValid)
        {
            return await ShowForm(input);
        }

        if (id is null)
        {
            var email = input.Email!.Trim();
            var user = new IdentityUser { UserName = email, Email = email };
            var created = await users.CreateAsync(user, input.Password!);
            if (!created.Succeeded)
            {
                ModelState.AddModelError(nameof(input.Email), "Bu e-posta adresiyle hekim hesabı oluşturulamadı.");
                return await ShowForm(input);
            }

            var assigned = await users.AddToRoleAsync(user, ClinicRoles.Veterinarian);
            if (!assigned.Succeeded)
            {
                ModelState.AddModelError(string.Empty, "Veteriner rolü atanamadı.");
                return await ShowForm(input);
            }

            vet.UserId = user.Id;
            db.Veterinarians.Add(vet);
        }

        vet.Name = input.Name.Trim();
        vet.Specialty = input.Specialty.Trim();
        vet.Services.Clear();
        foreach (var service in services)
        {
            vet.Services.Add(service);
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var vet = await db.Veterinarians.Include(v => v.User).SingleOrDefaultAsync(v => v.Id == id);
        if (vet is null)
        {
            return NotFound();
        }

        if (await db.Appointments.AnyAsync(row => row.VeterinarianId == id))
        {
            TempData["ManagementError"] = "Randevuyla bağlantılı hekim silinemez.";
            return RedirectToAction(nameof(Index));
        }

        db.Veterinarians.Remove(vet);
        await db.SaveChangesAsync();
        var deleted = await users.DeleteAsync(vet.User);
        if (!deleted.Succeeded)
        {
            TempData["ManagementError"] = "Hekim hesabı silinemedi.";
            return RedirectToAction(nameof(Index));
        }

        await transaction.CommitAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> ShowForm(VeterinarianInput input)
    {
        input.ServiceOptions = await db.Services.AsNoTracking().OrderBy(service => service.Name)
            .Select(service => new ServiceOption(service.Id, service.Name)).ToListAsync();
        return View(nameof(Duzenle), input);
    }
}
