using System.ComponentModel.DataAnnotations;
using EtkinlikApi.Validation;

namespace EtkinlikApi.Models;

public enum EtkinlikKategorisi
{
    Konferans,
    Atolye,
    Seminer,
    Hackathon,
    Konser
}

public sealed class Etkinlik
{
    public int Id { get; set; }
    public required string Ad { get; set; }
    public string? Aciklama { get; set; }
    public EtkinlikKategorisi Kategori { get; set; }
    public DateTime BaslangicTarihi { get; set; }
    public DateTime BitisTarihi { get; set; }
    public int Kontenjan { get; set; }
    public decimal Ucret { get; set; }
    public string? WebSitesi { get; set; }
    public List<string> Etiketler { get; set; } = [];
    public required Mekan Mekan { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public List<Katilimci> Katilimcilar { get; } = [];
    public int KayitliKisi => Katilimcilar.Count;
    public int KalanKontenjan => Math.Max(0, Kontenjan - Katilimcilar.Count);
}

public sealed class Mekan
{
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "{0} {2}-{1} karakter arasında olmalıdır.")]
    [Display(Name = "Mekan adı")]
    public string? Ad { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Display(Name = "Şehir")]
    public string? Sehir { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(200, MinimumLength = 10, ErrorMessage = "{0} {2}-{1} karakter arasında olmalıdır.")]
    [Display(Name = "Açık adres")]
    public string? Adres { get; set; }

    [RegularExpression(@"^\d{5}$", ErrorMessage = "{0} 5 haneli bir sayı olmalıdır.")]
    [Display(Name = "Posta kodu")]
    public string? PostaKodu { get; set; }
}

public sealed class EtkinlikIstegi : IValidatableObject
{
    [Required(ErrorMessage = "{0} zorunludur.")]
    [StringLength(100, MinimumLength = 5, ErrorMessage = "{0} {2}-{1} karakter arasında olmalıdır.")]
    [Display(Name = "Etkinlik adı")]
    public string? Ad { get; set; }

    [MaxLength(1000, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Required(ErrorMessage = "{0} seçilmelidir.")]
    [EnumDataType(typeof(EtkinlikKategorisi), ErrorMessage = "{0} geçerli bir değer değil.")]
    [Display(Name = "Kategori")]
    public EtkinlikKategorisi? Kategori { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [GelecekTarih(enAzGunSonra: 1)]
    [Display(Name = "Başlangıç tarihi")]
    public DateTime? BaslangicTarihi { get; set; }

    [Required(ErrorMessage = "{0} zorunludur.")]
    [Display(Name = "Bitiş tarihi")]
    public DateTime? BitisTarihi { get; set; }

    [Range(1, 5000, ErrorMessage = "{0} {1} ile {2} arasında olmalıdır.")]
    [Display(Name = "Kontenjan")]
    public int Kontenjan { get; set; }

    [Range(typeof(decimal), "0", "10000", ErrorMessage = "{0} {1} ile {2} TL arasında olmalıdır.")]
    [Display(Name = "Ücret")]
    public decimal Ucret { get; set; }

    [Url(ErrorMessage = "{0} geçerli bir URL olmalıdır (http/https).")]
    [Display(Name = "Web sitesi")]
    public string? WebSitesi { get; set; }

    [MaxLength(5, ErrorMessage = "En fazla {1} etiket eklenebilir.")]
    [Display(Name = "Etiketler")]
    public List<string> Etiketler { get; set; } = [];

    [Required(ErrorMessage = "{0} bilgisi zorunludur.")]
    [Display(Name = "Mekan")]
    public Mekan? Mekan { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BaslangicTarihi is { } bas && BitisTarihi is { } bit)
        {
            if (bit <= bas)
                yield return new ValidationResult(
                    "Bitiş tarihi, başlangıç tarihinden sonra olmalıdır.",
                    [nameof(BitisTarihi)]);
            else if ((bit - bas).TotalDays > 7)
                yield return new ValidationResult(
                    "Bir etkinlik en fazla 7 gün sürebilir.",
                    [nameof(BitisTarihi)]);
        }

        if (Kategori == EtkinlikKategorisi.Hackathon && Kontenjan < 10)
            yield return new ValidationResult(
                "Hackathon etkinliklerinin kontenjanı en az 10 olmalıdır.",
                [nameof(Kontenjan)]);

        if (Etiketler.Any(string.IsNullOrWhiteSpace))
            yield return new ValidationResult("Etiketler boş olamaz.", [nameof(Etiketler)]);
    }
}
