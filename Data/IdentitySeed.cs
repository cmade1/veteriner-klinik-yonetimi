using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Models;

namespace VeterinerKlinikYonetimi.Data;

public static class IdentitySeed
{
    public const string DemoAdminClaim = "clinic:development-admin";

    public static async Task InitializeAsync(IServiceProvider services, IConfigurationSection? demoAdmin)
    {
        var db = services.GetRequiredService<ClinicDbContext>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();

        await using var transaction = await db.Database.BeginTransactionAsync();

        foreach (var role in new[] { ClinicRoles.Admin, ClinicRoles.Veterinarian, ClinicRoles.Member })
        {
            if (!await roles.RoleExistsAsync(role))
            {
                RequireSuccess(await roles.CreateAsync(new IdentityRole(role)), "Rol oluşturulamadı.");
            }
        }

        var email = demoAdmin?["Email"]?.Trim();
        var password = demoAdmin?["Password"];
        if (!string.IsNullOrWhiteSpace(email) || !string.IsNullOrEmpty(password))
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            {
                throw new InvalidOperationException("Demo yönetici için e-posta ve parola birlikte ayarlanmalı.");
            }

            var users = services.GetRequiredService<UserManager<IdentityUser>>();
            var admin = await users.FindByEmailAsync(email);
            if (admin is null)
            {
                admin = new IdentityUser { UserName = email, Email = email };
                // The course demo can use a short password. Public registration uses the Identity password policy.
                admin.PasswordHash = users.PasswordHasher.HashPassword(admin, password);
                RequireSuccess(await users.CreateAsync(admin), "Demo yönetici hesabı oluşturulamadı.");
                RequireSuccess(await users.AddClaimAsync(admin, new Claim(DemoAdminClaim, "true")),
                    "Demo yönetici hesabı işaretlenemedi.");
                RequireSuccess(await users.AddToRoleAsync(admin, ClinicRoles.Admin), "Demo yönetici rolü atanamadı.");
            }
            else if (!await users.IsInRoleAsync(admin, ClinicRoles.Admin))
            {
                throw new InvalidOperationException("Demo yönetici e-postası, yönetici rolü olmayan bir hesapta kullanılıyor.");
            }
        }

        await transaction.CommitAsync();
    }

    private static void RequireSuccess(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(message);
        }
    }
}
