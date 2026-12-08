using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinikYonetimi.Models;

public sealed class RegisterInput
{
    public const int MinimumPasswordLength = 12;
    public const int MaximumPasswordLength = 128;

    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "E-posta adresini girin.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(256, ErrorMessage = "E-posta adresi en fazla 256 karakter olabilir.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Parola")]
    [Required(ErrorMessage = "Parolanızı girin.")]
    [DataType(DataType.Password)]
    [StringLength(MaximumPasswordLength, MinimumLength = MinimumPasswordLength,
        ErrorMessage = "Parola {2} ile {1} karakter arasında olmalı.")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Parolayı onayla")]
    [Required(ErrorMessage = "Parolanızı tekrar girin.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Parolalar eşleşmiyor.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class LoginInput
{
    [Display(Name = "E-posta")]
    [Required(ErrorMessage = "E-posta adresini girin.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(256, ErrorMessage = "E-posta adresi en fazla 256 karakter olabilir.")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Parola")]
    [Required(ErrorMessage = "Parolanızı girin.")]
    [DataType(DataType.Password)]
    [StringLength(RegisterInput.MaximumPasswordLength, ErrorMessage = "Parola en fazla 128 karakter olabilir.")]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
