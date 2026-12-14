using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using VeterinerKlinikYonetimi.Data;
using VeterinerKlinikYonetimi.Models;

namespace VeterinerKlinikYonetimi.Services;

[McpServerToolType]
public sealed class ClinicTools(IHttpContextAccessor context, PetRecords pets, AppointmentBooking booking, ClinicDbContext db)
{
    public const string Scheme = "ClinicMcp";
    private ClaimsPrincipal User => context.HttpContext!.User;

    [McpServerTool(Name = "randevu_secenekleri", ReadOnly = true, OpenWorld = false)]
    [Description("Üyenin hayvanlarını ve klinik hizmetlerini seçim için kimlikleriyle listeler.")]
    public async Task<object> Options() => new
    {
        hayvanlar = await pets.OwnedBy(User).OrderBy(p => p.Name)
            .Select(p => new { hayvanId = p.Id, ad = p.Name, tur = p.Species }).ToListAsync(),
        hizmetler = await db.Services.OrderBy(s => s.Name)
            .Select(s => new { hizmetId = s.Id, ad = s.Name }).ToListAsync()
    };

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true, OpenWorld = false)]
    [Description("Seçilen hayvanın aşı geçmişini ve yaklaşan dozlarını gösterir.")]
    public async Task<object> Vaccinations(int hayvanId)
    {
        var details = await pets.FindDetailsAsync(User, hayvanId)
            ?? throw new McpException("Hayvan bulunamadı.");
        return new
        {
            hayvan = details.Pet.Name,
            gecmis = details.History.Select(v => new { asi = v.Name, uygulama = v.AppliedOn }),
            yaklasan = details.Upcoming.Select(v => new { asi = v.Name, sonrakiDoz = v.NextDoseOn })
        };
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true, OpenWorld = false)]
    [Description("Hayvan ve hizmet için İstanbul saatine göre uygun hekimleri, süreyi ve ücreti getirir. Tarih YYYY-MM-DD biçimindedir.")]
    public async Task<object> Slots(int hayvanId, int hizmetId, string tarih)
    {
        var result = await booking.SearchAsync(User, hayvanId, hizmetId, ParseDate(tarih));
        if (result.Failure is { } failure)
        {
            throw Error(failure);
        }

        return new
        {
            tarih, hayvanId, hizmetId,
            sureDakika = result.Service!.DurationMinutes,
            ucretKurus = result.Service.PriceKurus,
            hekimler = result.Slots.GroupBy(s => new { s.VeterinarianId, s.VeterinarianName })
                .Select(g => new
                {
                    hekimId = g.Key.VeterinarianId,
                    ad = g.Key.VeterinarianName,
                    saatler = g.Select(s => s.StartTime.ToString("HH:mm", CultureInfo.InvariantCulture))
                })
        };
    }

    [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false, OpenWorld = false)]
    [Description("Üye seçimi ve ücreti doğruladıktan sonra uygun_saatler sonucundaki süre ve kuruş tutarıyla bekleyen randevu oluşturur. Tarih YYYY-MM-DD, saat HH:mm (İstanbul).")]
    public async Task<object> Book(int hayvanId, int hizmetId, int hekimId, string tarih, string saat,
        int sureDakika, int ucretKurus)
    {
        if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            throw new McpException("Saati HH:mm biçiminde girin.");
        }

        var result = await booking.BookAsync(User, hayvanId, hizmetId, hekimId, ParseDate(tarih), time,
            sureDakika, ucretKurus);
        if (result.Failure is { } failure)
        {
            throw Error(failure);
        }

        return new { randevuId = result.AppointmentId, durum = "Bekliyor", tarih, saat };
    }

    private static DateOnly ParseDate(string date) =>
        DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var value)
            ? value : throw new McpException("Tarihi YYYY-MM-DD biçiminde girin.");

    private static McpException Error(BookingFailure failure) => new(failure switch
    {
        BookingFailure.Missing => "Hayvan veya hizmet bulunamadı.",
        BookingFailure.InvalidDate => "Bugün veya ileri bir tarih seçin.",
        BookingFailure.TermsChanged => "Ücret veya süre değişti. Uygun saatleri yeniden sorgulayın.",
        _ => "Hekim veya hayvan bu saatte müsait değil. Uygun saatleri yeniden sorgulayın."
    });
}
