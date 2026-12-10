using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinikYonetimi.Models;

public sealed class PetInput
{
    public const string WeightPattern = @"(?=[0-9,.]*[1-9])[0-9]{1,3}([,.][0-9]{1,3})?";

    [BindNever]
    public int? Id { get; set; }

    [Display(Name = "Hayvanın adı")]
    [Required(ErrorMessage = "Hayvanın adını girin.")]
    [StringLength(80, ErrorMessage = "Ad en fazla 80 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Tür")]
    [Required(ErrorMessage = "Türü girin.")]
    [StringLength(60, ErrorMessage = "Tür en fazla 60 karakter olabilir.")]
    public string Species { get; set; } = string.Empty;

    [Display(Name = "Irk")]
    [Required(ErrorMessage = "Irkı girin.")]
    [StringLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    public string Breed { get; set; } = string.Empty;

    [Display(Name = "Doğum tarihi")]
    [Required(ErrorMessage = "Doğum tarihini girin.")]
    public DateOnly? BirthDate { get; set; }

    [Display(Name = "Kilo (kg)")]
    [Required(ErrorMessage = "Kiloyu girin.")]
    [RegularExpression(WeightPattern, ErrorMessage = "4,5 gibi, sıfırdan büyük ve en fazla üç ondalıklı bir kilo girin.")]
    public string WeightKg { get; set; } = string.Empty;

    internal int ReadWeightGrams() =>
        decimal.ToInt32(decimal.Parse(WeightKg.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture) * 1000);

    public static string FormatWeight(int grams) =>
        (grams / 1000m).ToString("0.###", CultureInfo.GetCultureInfo("tr-TR"));
}

public sealed class VaccinationInput
{
    [BindNever]
    public int? Id { get; set; }

    [BindNever]
    public int PetId { get; set; }

    [BindNever]
    public string PetName { get; set; } = string.Empty;

    [BindNever]
    public DateOnly PetBirthDate { get; set; }

    [Display(Name = "Aşı adı")]
    [Required(ErrorMessage = "Aşı adını girin.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Uygulama tarihi")]
    [Required(ErrorMessage = "Uygulama tarihini girin.")]
    public DateOnly? AppliedOn { get; set; }

    [Display(Name = "Sonraki doz tarihi")]
    [Required(ErrorMessage = "Sonraki doz tarihini girin.")]
    public DateOnly? NextDoseOn { get; set; }
}

public sealed record PetDetails(Pet Pet, IReadOnlyList<Vaccination> History, IReadOnlyList<Vaccination> Upcoming);
