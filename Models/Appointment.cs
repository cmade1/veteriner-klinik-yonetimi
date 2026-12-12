namespace VeterinerKlinikYonetimi.Models;

public sealed class Appointment
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;
    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    public int VeterinarianId { get; set; }
    public Veterinarian Veterinarian { get; set; } = null!;
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public int DurationMinutes { get; set; }
    public int PriceKurus { get; set; }
    public AppointmentStatus Status { get; set; }
    public int Revision { get; set; }
    public string? ExaminationNote { get; set; }
}

public enum AppointmentStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
    Completed = 3
}
