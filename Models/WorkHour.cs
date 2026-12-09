namespace VeterinerKlinikYonetimi.Models;

public sealed class WorkHour
{
    public int Id { get; set; }
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;
    public int? VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly OpensAt { get; set; }
    public TimeOnly ClosesAt { get; set; }
}
