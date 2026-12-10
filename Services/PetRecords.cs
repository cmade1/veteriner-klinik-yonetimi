using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;

namespace VeterinerKlinikYonetimi.Services;

public sealed class PetRecords(ClinicDbContext db)
{
    public IQueryable<Pet> OwnedBy(ClaimsPrincipal user)
    {
        var ownerId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return db.Pets.Where(pet => pet.OwnerId == ownerId);
    }

    public IQueryable<Pet> VisibleTo(ClaimsPrincipal user)
    {
        if (user.IsInRole(ClinicRoles.Admin))
        {
            return db.Pets;
        }

        return user.IsInRole(ClinicRoles.Member) ? OwnedBy(user) : db.Pets.Where(_ => false);
    }

    public async Task<PetDetails?> FindDetailsAsync(ClaimsPrincipal user, int id)
    {
        var pet = await VisibleTo(user).AsNoTracking().Include(row => row.Vaccinations)
            .SingleOrDefaultAsync(row => row.Id == id);
        if (pet is null)
        {
            return null;
        }

        var today = ClinicClock.Today;
        var vaccineNames = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);
        var history = pet.Vaccinations.OrderByDescending(vaccine => vaccine.AppliedOn)
            .ThenByDescending(vaccine => vaccine.Id).ToList();
        var upcoming = history.GroupBy(vaccine => vaccine.Name, vaccineNames)
            .Select(group => group.First()).Where(vaccine => vaccine.NextDoseOn >= today)
            .OrderBy(vaccine => vaccine.NextDoseOn).ToList();

        return new PetDetails(pet, history, upcoming);
    }
}
