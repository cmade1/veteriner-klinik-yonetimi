using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VeterinerKlinikYonetimi.Models;

public sealed class AppointmentInput
{
    [Range(1, int.MaxValue)]
    public int PetId { get; set; }

    [Range(1, int.MaxValue)]
    public int ServiceId { get; set; }

    [Range(1, int.MaxValue)]
    public int VeterinarianId { get; set; }

    [Required]
    public DateOnly? Date { get; set; }

    [Required]
    public TimeOnly? StartTime { get; set; }

    [Required, Range(1, int.MaxValue)]
    public int? QuotedDurationMinutes { get; set; }

    [Required, Range(0, int.MaxValue)]
    public int? QuotedPriceKurus { get; set; }
}

public sealed record AppointmentSlot(int VeterinarianId, string VeterinarianName, TimeOnly StartTime);

public sealed record AppointmentSearchPage(
    int? PetId, int? ServiceId, DateOnly Date, SelectList Pets, SelectList Services,
    bool Searched, Service? SelectedService, IReadOnlyList<AppointmentSlot> Slots,
    AppointmentDetails? Editing);

public sealed record AppointmentDetails(
    int Id, string PetName, string ServiceName, string VeterinarianName, DateTime StartsAtUtc,
    DateTime EndsAtUtc, int DurationMinutes, int PriceKurus, AppointmentStatus Status,
    int PetId, int ServiceId, int Revision, string? ExaminationNote)
{
    public string StatusLabel => Status switch
    {
        AppointmentStatus.Pending => "Bekliyor",
        AppointmentStatus.Approved => "Onaylandı",
        AppointmentStatus.Rejected => "Reddedildi",
        AppointmentStatus.Completed => "Tamamlandı",
        _ => throw new InvalidOperationException("Bilinmeyen randevu durumu.")
    };
}
