namespace VeterinerKlinikYonetimi.Models;

public sealed class Vaccination
{
    public int Id { get; set; }
    public int PetId { get; set; }
    public Pet Pet { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public DateOnly AppliedOn { get; set; }
    public DateOnly NextDoseOn { get; set; }
}
