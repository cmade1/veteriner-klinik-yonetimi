using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;
using VeterinerKlinikYonetimi.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Clinic");
if (string.IsNullOrWhiteSpace(connectionString))
{
    var dataDirectory = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
    Directory.CreateDirectory(dataDirectory);
    connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = Path.Combine(dataDirectory, "clinic.db")
    }.ToString();
}

builder.Services.AddDbContext<ClinicDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.User.AllowedUserNameCharacters = string.Empty;
    options.Password.RequiredLength = RegisterInput.MinimumPasswordLength;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
}).AddEntityFrameworkStores<ClinicDbContext>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimYok";

    var isDevelopment = builder.Environment.IsDevelopment();
    var validateSecurityStamp = options.Events.OnValidatePrincipal;
    options.Events.OnValidatePrincipal = async context =>
    {
        await validateSecurityStamp(context);
        if (context.Principal is not { } principal)
        {
            return;
        }

        var demoAdminOutsideDevelopment = !isDevelopment && principal.HasClaim(IdentitySeed.DemoAdminClaim, "true");
        // Recheck veterinarian accounts immediately because an administrator can remove them.
        var invalidVeterinarian = principal.IsInRole(ClinicRoles.Veterinarian) &&
            await context.HttpContext.RequestServices.GetRequiredService<SignInManager<IdentityUser>>()
                .ValidateSecurityStampAsync(principal) is null;

        if (demoAdminOutsideDevelopment || invalidVeterinarian)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };
});

builder.Services.AddAuthentication().AddBearerToken(ClinicTools.Scheme);
builder.Services.AddAuthorizationBuilder().AddPolicy(ClinicTools.Scheme, policy =>
    policy.AddAuthenticationSchemes(ClinicTools.Scheme).RequireAuthenticatedUser().RequireRole(ClinicRoles.Member));
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.SessionMode = ModelContextProtocol.AspNetCore.HttpServerSessionMode.Stateless)
    .WithTools<ClinicTools>();

builder.Services.AddScoped<PetRecords>();
builder.Services.AddScoped<AppointmentBooking>();
builder.Services.AddScoped<AppointmentRecords>();
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
    await db.Database.MigrateAsync();
    var demoAdmin = app.Environment.IsDevelopment() ? app.Configuration.GetSection("ClinicAdmin") : null;
    await IdentitySeed.InitializeAsync(scope.ServiceProvider, demoAdmin);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapMcp("/mcp").RequireAuthorization(ClinicTools.Scheme);
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
