using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinikYonetimi.Models;

public sealed class Veterinarian
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public IdentityUser User { get; set; } = null!;
    public ICollection<Service> Services { get; set; } = new List<Service>();
}
