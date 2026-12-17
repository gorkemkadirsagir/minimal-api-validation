using System.ComponentModel.DataAnnotations;
using EtkinlikApi.Validation;

namespace EtkinlikApi.Models;

public sealed class Katilimci
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string AdSoyad { get; set; }
    public required string Eposta { get; set; }
    public string? Telefon { get; set; }
    public int Yas { get; set; }
    public DateTime KayitTarihi { get; set; } = DateTime.Now;
}

public sealed class KatilimciKayitIstegi
{
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(60, MinimumLength = 3, ErrorMessage = "{0} {2}-{1} karakter arasında olmalıdır.")]
    [RegularExpression(@"^[a-zA-ZçÇğĞıİöÖşŞüÜ\s\.]+$", ErrorMessage = "{0} yalnızca harf içerebilir.")]
    [Display(Name = "Ad soyad")]
    public string? AdSoyad { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [EmailAddress(ErrorMessage = "{0} geçerli bir e-posta adresi olmalıdır.")]
    [Display(Name = "E-posta")]
    public string? Eposta { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Compare(nameof(Eposta), ErrorMessage = "E-posta adresleri eşleşmiyor.")]
    [Display(Name = "E-posta (tekrar)")]
    public string? EpostaTekrar { get; set; }

    [Phone(ErrorMessage = "{0} geçerli bir telefon numarası olmalıdır.")]
    [RegularExpression(@"^05\d{9}$", ErrorMessage = "{0} 05XXXXXXXXX biçiminde olmalıdır.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [TcKimlikNo]
    [Display(Name = "T.C. Kimlik No")]
    public string? TcKimlikNo { get; set; }

    [Range(16, 99, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [Display(Name = "Yaş")]
    public int Yas { get; set; }

    [Range(typeof(bool), "true", "true", ErrorMessage = "KVKK aydınlatma metni onaylanmalıdır.")]
    [Display(Name = "KVKK onayı")]
    public bool KvkkOnay { get; set; }
}
