using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;
using IdentitySignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace VeterinerKlinikYonetimi.Controllers;

public sealed class HesapController(
    UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signIn,
    ClinicDbContext db,
    IWebHostEnvironment environment) : Controller
{
    [HttpGet]
    public IActionResult Kayit() => View(new RegisterInput());

    [HttpPost]
    public async Task<IActionResult> Kayit(RegisterInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var email = input.Email.Trim();
        var account = new IdentityUser { UserName = email, Email = email };

        // Commit the account and its member role together before issuing a sign-in cookie.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var created = await users.CreateAsync(account, input.Password);
        if (!created.Succeeded)
        {
            ModelState.AddModelError(nameof(input.Email), "Bu e-posta adresiyle hesap oluşturulamadı.");
            return View(input);
        }

        var assigned = await users.AddToRoleAsync(account, ClinicRoles.Member);
        if (!assigned.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Üye hesabı oluşturulamadı.");
            return View(input);
        }

        await transaction.CommitAsync();
        await signIn.SignInAsync(account, isPersistent: false);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl) => View(new LoginInput { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Giris(LoginInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var account = await users.FindByNameAsync(input.Email.Trim());
        var result = IdentitySignInResult.Failed;
        if (account is not null && (environment.IsDevelopment() ||
            !(await users.GetClaimsAsync(account)).Any(claim => claim.Type == IdentitySeed.DemoAdminClaim)))
        {
            result = await signIn.PasswordSignInAsync(account, input.Password,
                isPersistent: false, lockoutOnFailure: true);
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.IsLockedOut
                ? "Çok fazla giriş denemesi yapıldı. Bir süre sonra tekrar deneyin."
                : "E-posta veya parola hatalı.");
            return View(input);
        }

        return Url.IsLocalUrl(input.ReturnUrl)
            ? LocalRedirect(input.ReturnUrl!)
            : RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Cikis()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult ErisimYok()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
