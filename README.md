# Etkinlik Kayıt API
### Controller yapısına ihtiyaç duymadan, Minimal API'lerde Data Annotations ile otomatik model doğrulaması

ASP.NET Core **10** ile gelen `builder.Services.AddValidation()` özelliğini kullanan, uçtan uca çalışan örnek proje.
Hiçbir Controller, `ModelState.IsValid` veya elle yazılmış `if` kontrolü yoktur: Geçersiz istekler endpoint'e
**hiç ulaşmaz**, framework otomatik olarak `400 Bad Request` + RFC 9457 `ValidationProblemDetails` döner.

![Etkinlik Kayıt API arayüzü](docs/ekran.png)

## Çalıştırma

| Yöntem | Komut |
|---|---|
| Çift tıkla | `CALISTIR.cmd` |
| Terminal | `dotnet run --project src/EtkinlikApi` |
| Visual Studio 2026 / VS Code | `MinimalValidation.slnx` dosyasını açıp F5 |

Gereksinim: **.NET 10 SDK** (`CALISTIR.cmd` yoksa `winget` ile kurar).

| Adres | İçerik |
|---|---|
| http://localhost:5080 | Web arayüzü (formlar, canlı hata gösterimi) |
| http://localhost:5080/scalar | Etkileşimli API dokümantasyonu (Scalar) |
| http://localhost:5080/openapi/v1.json | OpenAPI 3.1 dokümanı |
| `src/EtkinlikApi/EtkinlikApi.http` | Hazır HTTP istek senaryoları |
| `DOGRULA.ps1` | Çalışan API'ye 27 canlı kontrol gönderir |

## Proje yapısı

```
MinimalValidation/
├─ src/EtkinlikApi/
│  ├─ Program.cs                  ← AddValidation(), ProblemDetails, OpenAPI
│  ├─ Endpoints/
│  │  └─ EtkinlikEndpoints.cs     ← MapGroup ile CRUD + katılımcı kaydı (Controller yok)
│  ├─ Models/
│  │  ├─ Etkinlik.cs              ← EtkinlikIstegi (IValidatableObject) + Mekan (nested)
│  │  ├─ Katilimci.cs             ← KatilimciKayitIstegi (Compare, EmailAddress, Phone…)
│  │  └─ Sorgular.cs              ← [AsParameters] query doğrulaması
│  ├─ Validation/
│  │  ├─ GelecekTarihAttribute.cs ← Özel ValidationAttribute
│  │  └─ TcKimlikNoAttribute.cs   ← T.C. Kimlik No algoritması
│  ├─ Data/EtkinlikDeposu.cs      ← Thread-safe bellek içi depo
│  └─ wwwroot/                    ← HTML/CSS/JS arayüz
├─ tests/EtkinlikApi.Tests/       ← 15 entegrasyon testi (WebApplicationFactory)
└─ DOGRULA.ps1                    ← Canlı API'ye 27 HTTP kontrolü
```

## Gösterilen doğrulama özellikleri

| Özellik | Nerede |
|---|---|
| `[Required]`, `[StringLength]`, `[Range]`, `[MaxLength]` | `EtkinlikIstegi` |
| `[EmailAddress]`, `[Phone]`, `[Url]`, `[RegularExpression]`, `[Compare]` | `KatilimciKayitIstegi`, `Mekan` |
| `[Display(Name=…)]` ile Türkçe alan adları | Tüm modeller |
| `[Range(typeof(bool),"true","true")]` (onay kutusu) | `KvkkOnay` |
| İç içe nesne doğrulaması (`Mekan.Ad`) | `EtkinlikIstegi.Mekan` |
| Alanlar arası kural: `IValidatableObject` | Bitiş > Başlangıç, maks. 7 gün, Hackathon ≥ 10 kişi |
| Özel attribute: `ValidationAttribute` | `[GelecekTarih]`, `[TcKimlikNo]` |
| Route parametresi doğrulaması | `[Range(1, int.MaxValue)] int id` |
| Query parametresi doğrulaması | `[AsParameters] EtkinlikSorgusu` |
| Özelleştirilmiş hata yanıtı | `AddProblemDetails(CustomizeProblemDetails)` |
| İş kuralı ≠ format kuralı | Kontenjan dolu / tekrar kayıt → `409 Conflict` |

## Testler

```powershell
dotnet test                                          # 15 entegrasyon testi
powershell -ExecutionPolicy Bypass -File DOGRULA.ps1 # uygulama çalışırken 27 canlı kontrol
```

> Not: Kurumsal "Uygulama Denetimi" (Smart App Control / WDAC) açık olan bilgisayarlarda yeni derlenmiş
> DLL'ler test çalıştırıcısı tarafından engellenebilir. Bu durumda uygulamanın kendisi yine çalışır;
> `EtkinlikApi.http` senaryoları veya web arayüzü ile aynı kontroller elle yapılabilir.

Örnek geçerli T.C. Kimlik No (algoritmaya uygun test numarası): `10000000146`
