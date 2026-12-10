using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinikYonetimi.Models;

public sealed class Pet
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public IdentityUser Owner { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public DateOnly BirthDate { get; set; }
    public int WeightGrams { get; set; }
    public ICollection<Vaccination> Vaccinations { get; set; } = new List<Vaccination>();
}
