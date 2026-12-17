using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EtkinlikApi.Tests;

public class DogrulamaTestleri(WebApplicationFactory<Program> fabrika) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _istemci = fabrika.CreateClient();

    private static object GecerliEtkinlik(string ad = "Test Konferansı") => new
    {
        ad,
        kategori = "Konferans",
        baslangicTarihi = DateTime.Now.AddDays(10),
        bitisTarihi = DateTime.Now.AddDays(10).AddHours(4),
        kontenjan = 100,
        ucret = 0,
        etiketler = new[] { "test" },
        mekan = new { ad = "Salon A", sehir = "Ankara", adres = "Kızılay Meydanı No: 10", postaKodu = "06420" }
    };

    private static object GecerliKatilimci(string eposta) => new
    {
        adSoyad = "Ayşe Yılmaz",
        eposta,
        epostaTekrar = eposta,
        telefon = "05321234567",
        tcKimlikNo = "10000000146",
        yas = 21,
        kvkkOnay = true
    };

    private static async Task<IDictionary<string, string[]>> HatalariOku(HttpResponseMessage yanit)
    {
        Assert.Equal(HttpStatusCode.BadRequest, yanit.StatusCode);
        Assert.Equal("application/problem+json", yanit.Content.Headers.ContentType?.MediaType);
        var problem = await yanit.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.NotNull(problem);
        return problem.Errors;
    }

    [Fact]
    public async Task Gecerli_etkinlik_201_Created_doner()
    {
        var yanit = await _istemci.PostAsJsonAsync("/api/etkinlikler", GecerliEtkinlik());
        Assert.Equal(HttpStatusCode.Created, yanit.StatusCode);
        Assert.NotNull(yanit.Headers.Location);
    }

    [Fact]
    public async Task Bos_govde_tum_zorunlu_alanlar_icin_400_doner()
    {
        var hatalar = await HatalariOku(await _istemci.PostAsJsonAsync("/api/etkinlikler", new { }));

        Assert.Contains("Ad", hatalar.Keys);
        Assert.Contains("Kategori", hatalar.Keys);
        Assert.Contains("BaslangicTarihi", hatalar.Keys);
        Assert.Contains("Mekan", hatalar.Keys);
        Assert.Contains("Kontenjan", hatalar.Keys);
    }

    [Fact]
    public async Task Ic_ice_Mekan_nesnesi_dogrulanir()
    {
        var govde = new
        {
            ad = "Geçerli Etkinlik Adı", kategori = "Seminer",
            baslangicTarihi = DateTime.Now.AddDays(5), bitisTarihi = DateTime.Now.AddDays(5).AddHours(2),
            kontenjan = 10,
            mekan = new { ad = "X", adres = "kısa", postaKodu = "ABCDE" }
        };
        var hatalar = await HatalariOku(await _istemci.PostAsJsonAsync("/api/etkinlikler", govde));

        Assert.Contains("Mekan.Ad", hatalar.Keys);
        Assert.Contains("Mekan.Sehir", hatalar.Keys);
        Assert.Contains("Mekan.Adres", hatalar.Keys);
        Assert.Contains("Mekan.PostaKodu", hatalar.Keys);
    }

    [Fact]
    public async Task IValidatableObject_bitis_baslangictan_once_olamaz()
    {
        var govde = new
        {
            ad = "Ters Tarihli Etkinlik", kategori = "Hackathon",
            baslangicTarihi = DateTime.Now.AddDays(5), bitisTarihi = DateTime.Now.AddDays(4),
            kontenjan = 5,
            mekan = new { ad = "Salon", sehir = "İzmir", adres = "Alsancak Kordon Boyu No: 1" }
        };
        var hatalar = await HatalariOku(await _istemci.PostAsJsonAsync("/api/etkinlikler", govde));

        Assert.Equal("Bitiş tarihi, başlangıç tarihinden sonra olmalıdır.", Assert.Single(hatalar["BitisTarihi"]));
        Assert.Contains("Kontenjan", hatalar.Keys);
    }

    [Fact]
    public async Task Ozel_GelecekTarih_attribute_gecmis_tarihi_reddeder()
    {
        var govde = new
        {
            ad = "Geçmişte Kalan Etkinlik", kategori = "Konser",
            baslangicTarihi = DateTime.Now.AddDays(-1), bitisTarihi = DateTime.Now,
            kontenjan = 10,
            mekan = new { ad = "Salon", sehir = "İzmir", adres = "Alsancak Kordon Boyu No: 1" }
        };
        var hatalar = await HatalariOku(await _istemci.PostAsJsonAsync("/api/etkinlikler", govde));
        Assert.Contains("BaslangicTarihi", hatalar.Keys);
    }

    [Theory]
    [InlineData("12345678901")]
    [InlineData("01234567890")]
    [InlineData("1234567890A")]
    public async Task Ozel_TcKimlikNo_attribute_gecersiz_numarayi_reddeder(string tc)
    {
        var govde = new
        {
            adSoyad = "Ali Veli", eposta = "ali@ornek.com", epostaTekrar = "ali@ornek.com",
            tcKimlikNo = tc, yas = 20, kvkkOnay = true
        };
        var hatalar = await HatalariOku(await _istemci.PostAsJsonAsync("/api/etkinlikler/1/katilimcilar", govde));
        Assert.Equal(["TcKimlikNo"], hatalar.Keys);
    }

    [Fact]
    public async Task Katilimci_Compare_EmailAddress_Range_ve_KVKK_kurallari()
    {
        var govde = new
        {
            adSoyad = "Ali Veli", eposta = "ali@", epostaTekrar = "veli@ornek.com",
            tcKimlikNo = "10000000146", yas = 10, kvkkOnay = false
        };
        var hatalar = await HatalariOku(await _istemci.PostAsJsonAsync("/api/etkinlikler/1/katilimcilar", govde));

        Assert.Contains("Eposta", hatalar.Keys);
        Assert.Contains("EpostaTekrar", hatalar.Keys);
        Assert.Contains("Yas", hatalar.Keys);
        Assert.Contains("KvkkOnay", hatalar.Keys);
    }

    [Fact]
    public async Task Query_parametreleri_AsParameters_ile_dogrulanir()
    {
        var hatalar = await HatalariOku(await _istemci.GetAsync("/api/etkinlikler?sayfa=0&boyut=500"));
        Assert.Contains("Sayfa", hatalar.Keys);
        Assert.Contains("Boyut", hatalar.Keys);
    }

    [Fact]
    public async Task Query_parametreleri_verilmezse_varsayilanlar_kullanilir()
    {
        var yanit = await _istemci.GetAsync("/api/etkinlikler");
        Assert.Equal(HttpStatusCode.OK, yanit.StatusCode);
    }

    [Fact]
    public async Task Gecersiz_enum_degeri_500_degil_400_doner()
    {
        var yanit = await _istemci.PostAsJsonAsync("/api/etkinlikler", new { ad = "Enum Testi", kategori = "Yok" });
        Assert.Equal(HttpStatusCode.BadRequest, yanit.StatusCode);
    }

    [Fact]
    public async Task Route_parametresi_Range_ile_dogrulanir()
    {
        var hatalar = await HatalariOku(await _istemci.GetAsync("/api/etkinlikler/0"));
        Assert.Contains("id", hatalar.Keys);
    }

    [Fact]
    public async Task Is_kurali_ayni_eposta_ikinci_kez_409_Conflict_doner()
    {
        var olustur = await _istemci.PostAsJsonAsync("/api/etkinlikler", GecerliEtkinlik("Tekrar Kayıt Testi"));
        var konum = olustur.Headers.Location!.ToString();

        var ilk = await _istemci.PostAsJsonAsync($"{konum}/katilimcilar", GecerliKatilimci("tekrar@ornek.com"));
        var ikinci = await _istemci.PostAsJsonAsync($"{konum}/katilimcilar", GecerliKatilimci("tekrar@ornek.com"));

        Assert.Equal(HttpStatusCode.Created, ilk.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, ikinci.StatusCode);
    }

    [Fact]
    public async Task Gecersiz_istek_handlera_ulasmaz_kayit_olusmaz()
    {
        var once = await _istemci.GetFromJsonAsync<ListeYaniti>("/api/etkinlikler?boyut=50");
        await _istemci.PostAsJsonAsync("/api/etkinlikler", new { ad = "x" });
        var sonra = await _istemci.GetFromJsonAsync<ListeYaniti>("/api/etkinlikler?boyut=50");

        Assert.Equal(once!.ToplamKayit, sonra!.ToplamKayit);
    }

    private sealed record ListeYaniti(int ToplamKayit);
}
