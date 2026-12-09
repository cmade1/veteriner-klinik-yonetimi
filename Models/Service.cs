namespace VeterinerKlinikYonetimi.Models;

public sealed class Service
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public int PriceKurus { get; set; }
    public int ClinicId { get; set; }
    public Clinic Clinic { get; set; } = null!;
    public ICollection<Veterinarian> Veterinarians { get; set; } = new List<Veterinarian>();
}
