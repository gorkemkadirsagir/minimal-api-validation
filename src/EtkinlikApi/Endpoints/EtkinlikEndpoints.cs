using System.ComponentModel.DataAnnotations;
using EtkinlikApi.Data;
using EtkinlikApi.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace EtkinlikApi.Endpoints;

public static class EtkinlikEndpoints
{
    public static IEndpointRouteBuilder MapEtkinlikEndpoints(this IEndpointRouteBuilder app)
    {
        var grup = app.MapGroup("/api/etkinlikler")
                      .WithTags("Etkinlikler")
                      .ProducesValidationProblem();

        grup.MapGet("/", Listele)
            .WithName("EtkinlikleriListele")
            .WithSummary("Etkinlikleri sayfalı listeler (query parametreleri doğrulanır).");

        grup.MapGet("/{id:int}", Getir)
            .WithName("EtkinlikGetir")
            .WithSummary("Tek bir etkinliği getirir (route parametresi [Range] ile doğrulanır).");

        grup.MapPost("/", Olustur)
            .WithName("EtkinlikOlustur")
            .WithSummary("Yeni etkinlik oluşturur (gövde otomatik doğrulanır).");

        grup.MapPut("/{id:int}", Guncelle)
            .WithName("EtkinlikGuncelle")
            .WithSummary("Etkinliği günceller.");

        grup.MapDelete("/{id:int}", Sil)
            .WithName("EtkinlikSil")
            .WithSummary("Etkinliği siler.");

        grup.MapPost("/{id:int}/katilimcilar", KatilimciKaydet)
            .WithName("KatilimciKaydet")
            .WithSummary("Etkinliğe katılımcı kaydeder (e-posta, TC Kimlik, KVKK doğrulamaları).");

        grup.MapGet("/{id:int}/katilimcilar", KatilimcilariListele)
            .WithName("KatilimcilariListele")
            .WithSummary("Etkinliğin katılımcılarını listeler.");

        return app;
    }

    private static Ok<SayfaliSonuc<Etkinlik>> Listele([AsParameters] EtkinlikSorgusu sorgu, IEtkinlikDeposu depo)
    {
        IEnumerable<Etkinlik> sonuc = depo.Tumu();

        if (!string.IsNullOrWhiteSpace(sorgu.Arama))
            sonuc = sonuc.Where(e => e.Ad.Contains(sorgu.Arama, StringComparison.CurrentCultureIgnoreCase));
        if (!string.IsNullOrWhiteSpace(sorgu.Sehir))
            sonuc = sonuc.Where(e => string.Equals(e.Mekan.Sehir, sorgu.Sehir, StringComparison.CurrentCultureIgnoreCase));

        var liste = sonuc.ToList();
        int no = sorgu.GecerliSayfa, boyut = sorgu.GecerliBoyut;
        var sayfa = liste.Skip((no - 1) * boyut).Take(boyut).ToList();
        return TypedResults.Ok(new SayfaliSonuc<Etkinlik>(sayfa, no, boyut, liste.Count));
    }

    private static Results<Ok<Etkinlik>, NotFound<ProblemDetails>> Getir(
        [Range(1, int.MaxValue, ErrorMessage = "Id pozitif bir sayı olmalıdır.")] int id,
        IEtkinlikDeposu depo)
        => depo.Bul(id) is { } e ? TypedResults.Ok(e) : Bulunamadi(id);

    private static Created<Etkinlik> Olustur(EtkinlikIstegi istek, IEtkinlikDeposu depo, ILogger<Etkinlik> log)
    {
        var etkinlik = depo.Ekle(istek);
        log.LogInformation("Etkinlik oluşturuldu: {Id} - {Ad}", etkinlik.Id, etkinlik.Ad);
        return TypedResults.Created($"/api/etkinlikler/{etkinlik.Id}", etkinlik);
    }

    private static Results<Ok<Etkinlik>, NotFound<ProblemDetails>> Guncelle(
        [Range(1, int.MaxValue, ErrorMessage = "Id pozitif bir sayı olmalıdır.")] int id,
        EtkinlikIstegi istek,
        IEtkinlikDeposu depo)
        => depo.Guncelle(id, istek) is { } e ? TypedResults.Ok(e) : Bulunamadi(id);

    private static Results<NoContent, NotFound<ProblemDetails>> Sil(
        [Range(1, int.MaxValue, ErrorMessage = "Id pozitif bir sayı olmalıdır.")] int id,
        IEtkinlikDeposu depo)
        => depo.Sil(id) ? TypedResults.NoContent() : Bulunamadi(id);

    private static Results<Created<Katilimci>, NotFound<ProblemDetails>, Conflict<ProblemDetails>> KatilimciKaydet(
        [Range(1, int.MaxValue, ErrorMessage = "Id pozitif bir sayı olmalıdır.")] int id,
        KatilimciKayitIstegi istek,
        IEtkinlikDeposu depo)
    {
        var (sonuc, katilimci) = depo.KatilimciEkle(id, istek);
        return sonuc switch
        {
            KayitSonucu.Basarili => TypedResults.Created($"/api/etkinlikler/{id}/katilimcilar/{katilimci!.Id}", katilimci),
            KayitSonucu.EtkinlikYok => Bulunamadi(id),
            KayitSonucu.KontenjanDolu => Cakisma("Kontenjan dolu", "Bu etkinliğin kontenjanı dolmuştur."),
            _ => Cakisma("Zaten kayıtlı", $"'{istek.Eposta}' adresi bu etkinliğe zaten kayıtlı.")
        };
    }

    private static Results<Ok<IReadOnlyList<Katilimci>>, NotFound<ProblemDetails>> KatilimcilariListele(
        [Range(1, int.MaxValue, ErrorMessage = "Id pozitif bir sayı olmalıdır.")] int id,
        IEtkinlikDeposu depo)
        => depo.Katilimcilar(id) is { } liste ? TypedResults.Ok(liste) : Bulunamadi(id);

    private static NotFound<ProblemDetails> Bulunamadi(int id) => TypedResults.NotFound(new ProblemDetails
    {
        Status = StatusCodes.Status404NotFound,
        Title = "Etkinlik bulunamadı",
        Detail = $"{id} numaralı etkinlik bulunamadı."
    });

    private static Conflict<ProblemDetails> Cakisma(string baslik, string detay) => TypedResults.Conflict(new ProblemDetails
    {
        Status = StatusCodes.Status409Conflict,
        Title = baslik,
        Detail = detay
    });
}
