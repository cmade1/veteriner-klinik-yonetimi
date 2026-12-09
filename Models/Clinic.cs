namespace VeterinerKlinikYonetimi.Models;

public sealed class Clinic
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public ICollection<Service> Services { get; set; } = new List<Service>();
    public ICollection<WorkHour> WorkHours { get; set; } = new List<WorkHour>();
}
