using EtkinlikApi.Models;

namespace EtkinlikApi.Data;

public interface IEtkinlikDeposu
{
    IReadOnlyList<Etkinlik> Tumu();
    Etkinlik? Bul(int id);
    Etkinlik Ekle(EtkinlikIstegi istek);
    Etkinlik? Guncelle(int id, EtkinlikIstegi istek);
    bool Sil(int id);
    (KayitSonucu Sonuc, Katilimci? Katilimci) KatilimciEkle(int etkinlikId, KatilimciKayitIstegi istek);
    IReadOnlyList<Katilimci>? Katilimcilar(int etkinlikId);
}

public enum KayitSonucu { Basarili, EtkinlikYok, KontenjanDolu, ZatenKayitli }

public sealed class BellekEtkinlikDeposu : IEtkinlikDeposu
{
    private readonly Dictionary<int, Etkinlik> _kayitlar = [];
    private readonly Lock _kilit = new();
    private int _sonId;

    public BellekEtkinlikDeposu()
    {
        var bugun = DateTime.Today;
        Ekle(new EtkinlikIstegi
        {
            Ad = ".NET 10 Minimal API Zirvesi",
            Aciklama = "Minimal API, doğrulama ve OpenAPI üzerine bir günlük konferans.",
            Kategori = EtkinlikKategorisi.Konferans,
            BaslangicTarihi = bugun.AddDays(14).AddHours(9),
            BitisTarihi = bugun.AddDays(14).AddHours(18),
            Kontenjan = 250,
            Ucret = 0,
            WebSitesi = "https://dotnet.microsoft.com",
            Etiketler = ["dotnet", "aspnetcore", "api"],
            Mekan = new Mekan { Ad = "Kongre Merkezi", Sehir = "İstanbul", Adres = "Harbiye Mah. Taşkışla Cad. No:1 Şişli", PostaKodu = "34367" }
        });
        Ekle(new EtkinlikIstegi
        {
            Ad = "Görsel Programlama Atölyesi",
            Aciklama = "Uygulamalı form doğrulama ve kullanıcı arayüzü tasarımı.",
            Kategori = EtkinlikKategorisi.Atolye,
            BaslangicTarihi = bugun.AddDays(21).AddHours(13),
            BitisTarihi = bugun.AddDays(21).AddHours(17),
            Kontenjan = 3,
            Ucret = 150,
            Etiketler = ["egitim", "ui"],
            Mekan = new Mekan { Ad = "Mühendislik Fakültesi", Sehir = "Ankara", Adres = "Üniversiteler Mah. Dumlupınar Blv. No:1 Çankaya", PostaKodu = "06800" }
        });
        Ekle(new EtkinlikIstegi
        {
            Ad = "48 Saat Hackathon",
            Kategori = EtkinlikKategorisi.Hackathon,
            BaslangicTarihi = bugun.AddDays(30).AddHours(10),
            BitisTarihi = bugun.AddDays(32).AddHours(10),
            Kontenjan = 120,
            Ucret = 50,
            Etiketler = ["yarisma", "takim"],
            Mekan = new Mekan { Ad = "Teknopark", Sehir = "İzmir", Adres = "Gülbahçe Mah. Teknopark Cad. No:3 Urla", PostaKodu = "35430" }
        });
    }

    public IReadOnlyList<Etkinlik> Tumu()
    {
        lock (_kilit) return _kayitlar.Values.OrderBy(e => e.BaslangicTarihi).ToList();
    }

    public Etkinlik? Bul(int id)
    {
        lock (_kilit) return _kayitlar.GetValueOrDefault(id);
    }

    public Etkinlik Ekle(EtkinlikIstegi istek)
    {
        lock (_kilit)
        {
            var etkinlik = Esle(++_sonId, istek);
            _kayitlar[etkinlik.Id] = etkinlik;
            return etkinlik;
        }
    }

    public Etkinlik? Guncelle(int id, EtkinlikIstegi istek)
    {
        lock (_kilit)
        {
            if (!_kayitlar.TryGetValue(id, out var mevcut)) return null;
            var yeni = Esle(id, istek);
            yeni.Katilimcilar.AddRange(mevcut.Katilimcilar);
            _kayitlar[id] = yeni;
            return yeni;
        }
    }

    public bool Sil(int id)
    {
        lock (_kilit) return _kayitlar.Remove(id);
    }

    public (KayitSonucu Sonuc, Katilimci? Katilimci) KatilimciEkle(int etkinlikId, KatilimciKayitIstegi istek)
    {
        lock (_kilit)
        {
            if (!_kayitlar.TryGetValue(etkinlikId, out var etkinlik)) return (KayitSonucu.EtkinlikYok, null);
            if (etkinlik.KalanKontenjan == 0) return (KayitSonucu.KontenjanDolu, null);
            if (etkinlik.Katilimcilar.Any(k => k.Eposta.Equals(istek.Eposta, StringComparison.OrdinalIgnoreCase)))
                return (KayitSonucu.ZatenKayitli, null);

            var katilimci = new Katilimci
            {
                AdSoyad = istek.AdSoyad!.Trim(),
                Eposta = istek.Eposta!.Trim(),
                Telefon = istek.Telefon,
                Yas = istek.Yas
            };
            etkinlik.Katilimcilar.Add(katilimci);
            return (KayitSonucu.Basarili, katilimci);
        }
    }

    public IReadOnlyList<Katilimci>? Katilimcilar(int etkinlikId)
    {
        lock (_kilit) return _kayitlar.TryGetValue(etkinlikId, out var e) ? e.Katilimcilar.ToList() : null;
    }

    private static Etkinlik Esle(int id, EtkinlikIstegi i) => new()
    {
        Id = id,
        Ad = i.Ad!.Trim(),
        Aciklama = i.Aciklama,
        Kategori = i.Kategori!.Value,
        BaslangicTarihi = i.BaslangicTarihi!.Value,
        BitisTarihi = i.BitisTarihi!.Value,
        Kontenjan = i.Kontenjan,
        Ucret = i.Ucret,
        WebSitesi = i.WebSitesi,
        Etiketler = i.Etiketler.Select(e => e.Trim().ToLowerInvariant()).Distinct().ToList(),
        Mekan = i.Mekan!
    };
}
