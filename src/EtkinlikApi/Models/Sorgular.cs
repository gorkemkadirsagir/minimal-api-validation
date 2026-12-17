using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace EtkinlikApi.Models;

public sealed class EtkinlikSorgusu
{
    [FromQuery(Name = "sayfa")]
    [Range(1, 1000, ErrorMessage = "Sayfa {1} ile {2} arasında olmalıdır.")]
    public int? Sayfa { get; set; }

    [FromQuery(Name = "boyut")]
    [Range(1, 50, ErrorMessage = "Sayfa boyutu {1} ile {2} arasında olmalıdır.")]
    public int? Boyut { get; set; }

    public int GecerliSayfa => Sayfa ?? 1;
    public int GecerliBoyut => Boyut ?? 10;

    [FromQuery(Name = "arama")]
    [StringLength(50, ErrorMessage = "Arama metni en fazla {1} karakter olabilir.")]
    public string? Arama { get; set; }

    [FromQuery(Name = "sehir")]
    public string? Sehir { get; set; }
}

public sealed record SayfaliSonuc<T>(IReadOnlyList<T> Veriler, int Sayfa, int Boyut, int ToplamKayit)
{
    public int ToplamSayfa => (int)Math.Ceiling(ToplamKayit / (double)Boyut);
}
