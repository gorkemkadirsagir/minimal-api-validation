param([string]$Adres = "http://localhost:5080")

$ErrorActionPreference = "Stop"
$gecici = Join-Path ([IO.Path]::GetTempPath()) "etkinlik-govde.json"
$basarili = 0; $hatali = 0

function Gonder($metot, $yol, $govde) {
    $argumanlar = @("-s", "-w", "`n%{http_code}", "-X", $metot, "$Adres$yol")
    if ($null -ne $govde) {
        [IO.File]::WriteAllText($gecici, ($govde | ConvertTo-Json -Depth 5 -Compress), (New-Object Text.UTF8Encoding $false))
        $argumanlar += @("-H", "Content-Type: application/json", "--data-binary", "@$gecici")
    }
    $cikti = (& curl.exe @argumanlar) -join "`n"
    $satirlar = $cikti -split "`n"
    $kod = [int]$satirlar[-1]
    $metin = ($satirlar[0..($satirlar.Length - 2)] -join "`n")
    $json = $null
    if ($metin) { try { $json = $metin | ConvertFrom-Json } catch { } }
    return [pscustomobject]@{ Kod = $kod; Json = $json }
}

function Kontrol($ad, $kosul) {
    if ($kosul) { $script:basarili++; Write-Host "  [GEÇTİ]  $ad" -ForegroundColor Green }
    else        { $script:hatali++;   Write-Host "  [KALDI]  $ad" -ForegroundColor Red }
}

function Hatalar($yanit) {
    if ($yanit.Json -and $yanit.Json.errors) { return @($yanit.Json.errors.PSObject.Properties.Name) } else { return @() }
}

$gelecek = (Get-Date).AddDays(10).ToString("yyyy-MM-ddT10:00:00")
$gelecekBitis = (Get-Date).AddDays(10).ToString("yyyy-MM-ddT14:00:00")
$gecmis = (Get-Date).AddDays(-2).ToString("yyyy-MM-ddT10:00:00")
$benzersiz = Get-Random -Maximum 1000000

$gecerliEtkinlik = @{
    ad = "Doğrulama Testi $benzersiz"; kategori = "Seminer"
    baslangicTarihi = $gelecek; bitisTarihi = $gelecekBitis
    kontenjan = 2; ucret = 0; webSitesi = "https://learn.microsoft.com"; etiketler = @("test")
    mekan = @{ ad = "Salon A"; sehir = "Ankara"; adres = "Kızılay Meydanı No: 10"; postaKodu = "06420" }
}
function Katilimci($eposta) {
    @{ adSoyad = "Ayşe Yılmaz"; eposta = $eposta; epostaTekrar = $eposta; telefon = "05321234567"
       tcKimlikNo = "10000000146"; yas = 21; kvkkOnay = $true }
}

Write-Host "`nSistem" -ForegroundColor Cyan
$r = Gonder GET "/saglik" $null;                  Kontrol "GET /saglik -> 200" ($r.Kod -eq 200)
$r = Gonder GET "/" $null;                        Kontrol "Web arayüzü açılıyor -> 200" ($r.Kod -eq 200)
$r = Gonder GET "/openapi/v1.json" $null;         Kontrol "OpenAPI dokümanı -> 200" ($r.Kod -eq 200)

Write-Host "`nEtkinlik CRUD" -ForegroundColor Cyan
$r = Gonder GET "/api/etkinlikler?sayfa=1&boyut=10" $null
Kontrol "Listele -> 200 ve kayıt var" ($r.Kod -eq 200 -and $r.Json.toplamKayit -ge 1)
$r = Gonder POST "/api/etkinlikler" $gecerliEtkinlik
Kontrol "Geçerli etkinlik oluştur -> 201" ($r.Kod -eq 201)
$id = $r.Json.id
$r = Gonder GET "/api/etkinlikler/$id" $null;     Kontrol "Oluşturulanı getir -> 200" ($r.Kod -eq 200 -and $r.Json.ad -eq $gecerliEtkinlik.ad)
$guncel = $gecerliEtkinlik.Clone(); $guncel.ad = "Güncellenmiş Test $benzersiz"
$r = Gonder PUT "/api/etkinlikler/$id" $guncel;   Kontrol "Güncelle -> 200" ($r.Kod -eq 200 -and $r.Json.ad -eq $guncel.ad)
$r = Gonder GET "/api/etkinlikler/99999" $null;   Kontrol "Olmayan etkinlik -> 404" ($r.Kod -eq 404)
$r = Gonder GET "/api/etkinlikler" $null;         Kontrol "Parametresiz listele -> 200 (varsayılan sayfa 1, boyut 10)" ($r.Kod -eq 200 -and $r.Json.sayfa -eq 1 -and $r.Json.boyut -eq 10)
$r = Gonder POST "/api/etkinlikler" @{ ad = "Enum Hatası Testi"; kategori = "OlmayanKategori" }
Kontrol "Geçersiz enum değeri -> 400 (500 değil)" ($r.Kod -eq 400)

Write-Host "`nGövde doğrulaması (Data Annotations)" -ForegroundColor Cyan
$r = Gonder POST "/api/etkinlikler" @{}
$h = Hatalar $r
Kontrol "Boş gövde -> 400 + zorunlu alanlar" ($r.Kod -eq 400 -and $h -contains "Ad" -and $h -contains "Kategori" -and $h -contains "Mekan")
$r = Gonder POST "/api/etkinlikler" @{ ad = "Geçerli Ad"; kategori = "Seminer"; baslangicTarihi = $gelecek; bitisTarihi = $gelecekBitis; kontenjan = 10; mekan = @{ ad = "X"; adres = "kısa"; postaKodu = "AB" } }
$h = Hatalar $r
Kontrol "İç içe Mekan hataları (Mekan.Ad, Mekan.Sehir, Mekan.Adres, Mekan.PostaKodu)" ($r.Kod -eq 400 -and $h -contains "Mekan.Ad" -and $h -contains "Mekan.Sehir" -and $h -contains "Mekan.Adres" -and $h -contains "Mekan.PostaKodu")
$r = Gonder POST "/api/etkinlikler" @{ ad = "Geçerli Ad"; kategori = "Seminer"; baslangicTarihi = $gelecek; bitisTarihi = $gelecekBitis; kontenjan = 0; ucret = 99999; webSitesi = "site"; etiketler = @("a","b","c","d","e","f"); mekan = $gecerliEtkinlik.mekan }
$h = Hatalar $r
Kontrol "[Range] [Url] [MaxLength] -> Kontenjan, Ucret, WebSitesi, Etiketler" ($r.Kod -eq 400 -and $h -contains "Kontenjan" -and $h -contains "Ucret" -and $h -contains "WebSitesi" -and $h -contains "Etiketler")
$r = Gonder POST "/api/etkinlikler" @{ ad = "Geçmiş Etkinlik"; kategori = "Konser"; baslangicTarihi = $gecmis; bitisTarihi = $gelecek; kontenjan = 10; mekan = $gecerliEtkinlik.mekan }
Kontrol "Özel [GelecekTarih] -> BaslangicTarihi" ($r.Kod -eq 400 -and (Hatalar $r) -contains "BaslangicTarihi")
$r = Gonder POST "/api/etkinlikler" @{ ad = "Ters Tarihli Hackathon"; kategori = "Hackathon"; baslangicTarihi = $gelecekBitis; bitisTarihi = $gelecek; kontenjan = 5; mekan = $gecerliEtkinlik.mekan }
$h = Hatalar $r
Kontrol "IValidatableObject -> BitisTarihi + Hackathon kontenjanı" ($r.Kod -eq 400 -and $h -contains "BitisTarihi" -and $h -contains "Kontenjan")
Kontrol "Yanıt RFC 9457 ProblemDetails (title, status, traceId)" ($r.Json.status -eq 400 -and $r.Json.title -and $r.Json.traceId)

Write-Host "`nParametre doğrulaması" -ForegroundColor Cyan
$r = Gonder GET "/api/etkinlikler/0" $null
Kontrol "Route [Range] id=0 -> 400" ($r.Kod -eq 400 -and (Hatalar $r) -contains "id")
$r = Gonder GET "/api/etkinlikler?sayfa=0&boyut=100" $null
$h = Hatalar $r
Kontrol "Query [AsParameters] sayfa=0&boyut=100 -> 400" ($r.Kod -eq 400 -and $h -contains "Sayfa" -and $h -contains "Boyut")

Write-Host "`nKatılımcı kaydı" -ForegroundColor Cyan
$r = Gonder POST "/api/etkinlikler/$id/katilimcilar" @{ adSoyad = "A1"; eposta = "ali@"; epostaTekrar = "veli@ornek.com"; telefon = "12345"; tcKimlikNo = "12345678901"; yas = 10; kvkkOnay = $false }
$h = Hatalar $r
Kontrol "Geçersiz katılımcı -> 7 alan hatası" ($r.Kod -eq 400 -and (@("AdSoyad","Eposta","EpostaTekrar","Telefon","TcKimlikNo","Yas","KvkkOnay") | ? { $h -notcontains $_ }).Count -eq 0)
$r = Gonder POST "/api/etkinlikler/$id/katilimcilar" (Katilimci "kisi1-$benzersiz@ornek.com")
Kontrol "Geçerli katılımcı -> 201" ($r.Kod -eq 201)
$r = Gonder POST "/api/etkinlikler/$id/katilimcilar" (Katilimci "kisi1-$benzersiz@ornek.com")
Kontrol "Aynı e-posta tekrar -> 409 Conflict" ($r.Kod -eq 409)
$r = Gonder POST "/api/etkinlikler/$id/katilimcilar" (Katilimci "kisi2-$benzersiz@ornek.com")
Kontrol "İkinci katılımcı -> 201" ($r.Kod -eq 201)
$r = Gonder POST "/api/etkinlikler/$id/katilimcilar" (Katilimci "kisi3-$benzersiz@ornek.com")
Kontrol "Kontenjan dolu -> 409 Conflict" ($r.Kod -eq 409)
$r = Gonder GET "/api/etkinlikler/$id/katilimcilar" $null
Kontrol "Katılımcıları listele -> 2 kişi" ($r.Kod -eq 200 -and @($r.Json).Count -eq 2)
$r = Gonder POST "/api/etkinlikler/99999/katilimcilar" (Katilimci "yok-$benzersiz@ornek.com")
Kontrol "Olmayan etkinliğe kayıt -> 404" ($r.Kod -eq 404)

Write-Host "`nSilme" -ForegroundColor Cyan
$r = Gonder DELETE "/api/etkinlikler/$id" $null;  Kontrol "Sil -> 204" ($r.Kod -eq 204)
$r = Gonder GET "/api/etkinlikler/$id" $null;     Kontrol "Silineni getir -> 404" ($r.Kod -eq 404)

Remove-Item $gecici -ErrorAction SilentlyContinue
Write-Host "`nSONUÇ: $basarili geçti, $hatali kaldı`n" -ForegroundColor $(if ($hatali) { "Red" } else { "Green" })
exit $hatali
