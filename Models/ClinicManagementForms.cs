using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinerKlinikYonetimi.Models;

public sealed class ServiceInput
{
    public const string PricePattern = @"[0-9]{1,7}([,.][0-9]{1,2})?";

    [BindNever]
    public int? Id { get; set; }

    [Display(Name = "Hizmet adı")]
    [Required(ErrorMessage = "Hizmet adını girin.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Süre (dakika)")]
    [Required(ErrorMessage = "Süreyi girin.")]
    [Range(1, 720, ErrorMessage = "Süre 1 ile 720 dakika arasında olmalı.")]
    public int? DurationMinutes { get; set; }

    [Display(Name = "Ücret (TL)")]
    [Required(ErrorMessage = "Ücreti girin.")]
    [RegularExpression(PricePattern, ErrorMessage = "120,50 gibi, en fazla iki ondalıklı bir tutar girin.")]
    public string Price { get; set; } = string.Empty;

    internal int ReadPriceKurus() =>
        decimal.ToInt32(decimal.Parse(Price.Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture) * 100);
}

public sealed class VeterinarianInput
{
    [BindNever]
    public int? Id { get; set; }

    [Display(Name = "Adı soyadı")]
    [Required(ErrorMessage = "Hekimin adını soyadını girin.")]
    [StringLength(120, ErrorMessage = "Ad soyad en fazla 120 karakter olabilir.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Uzmanlık")]
    [Required(ErrorMessage = "Uzmanlık alanını girin.")]
    [StringLength(200, ErrorMessage = "Uzmanlık en fazla 200 karakter olabilir.")]
    public string Specialty { get; set; } = string.Empty;

    [Display(Name = "Giriş e-postası")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(256, ErrorMessage = "E-posta adresi en fazla 256 karakter olabilir.")]
    public string? Email { get; set; }

    [Display(Name = "İlk parola")]
    [DataType(DataType.Password)]
    [StringLength(RegisterInput.MaximumPasswordLength, MinimumLength = RegisterInput.MinimumPasswordLength,
        ErrorMessage = "Parola {2} ile {1} karakter arasında olmalı.")]
    public string? Password { get; set; }

    [Display(Name = "Verebildiği hizmetler")]
    public int[] ServiceIds { get; set; } = [];

    [BindNever]
    public IReadOnlyList<ServiceOption> ServiceOptions { get; set; } = [];
}

public sealed record ServiceOption(int Id, string Name);

public sealed class WorkHoursInput
{
    [BindNever]
    public int? Id { get; set; }

    [BindNever]
    public int? VeterinarianId { get; set; }

    [BindNever]
    public string ScheduleName { get; set; } = string.Empty;

    [Display(Name = "Gün")]
    [Required(ErrorMessage = "Gün seçin.")]
    [EnumDataType(typeof(DayOfWeek), ErrorMessage = "Geçerli bir gün seçin.")]
    public DayOfWeek? Day { get; set; }

    [Display(Name = "Başlangıç")]
    [Required(ErrorMessage = "Başlangıç saatini girin.")]
    public TimeOnly? OpensAt { get; set; }

    [Display(Name = "Bitiş")]
    [Required(ErrorMessage = "Bitiş saatini girin.")]
    public TimeOnly? ClosesAt { get; set; }
}

public sealed record WorkHoursPage(string Title, int? VeterinarianId, IReadOnlyList<WorkHour> Hours);
