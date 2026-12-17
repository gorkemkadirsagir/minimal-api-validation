const $ = (s, r = document) => r.querySelector(s);
const $$ = (s, r = document) => [...r.querySelectorAll(s)];

const yanitEl = $("#yanit"), durumEl = $("#durum");

function yanitGoster(status, body) {
  durumEl.textContent = status ? `HTTP ${status}` : "—";
  durumEl.className = "status " + (status && status < 300 ? "s2" : "s4");
  yanitEl.textContent = typeof body === "string" ? body : JSON.stringify(body, null, 2);
}

async function istek(method, url, govde) {
  const res = await fetch(url, {
    method,
    headers: govde ? { "Content-Type": "application/json" } : {},
    body: govde ? JSON.stringify(govde) : undefined
  });
  const text = await res.text();
  let data = text;
  try { data = text ? JSON.parse(text) : ""; } catch { }
  return { status: res.status, data };
}

function toast(msg) {
  const t = document.createElement("div");
  t.className = "toast"; t.textContent = msg;
  document.body.append(t); setTimeout(() => t.remove(), 2600);
}

function formuJsonaCevir(form) {
  const obj = {};
  for (const el of $$("[name]", form)) {
    const tip = el.dataset.type;
    let v = el.type === "checkbox" ? el.checked : el.value.trim();
    if (tip === "int") v = v === "" ? 0 : Number.isFinite(+v) ? parseInt(v, 10) : v;
    else if (tip === "decimal") v = v === "" ? 0 : Number.isFinite(+v.replace(",", ".")) ? +v.replace(",", ".") : v;
    else if (tip === "list") v = v ? v.split(",").map(s => s.trim()) : [];
    else if (tip !== "bool" && v === "") v = null;

    const yol = el.name.split(".");
    let hedef = obj;
    yol.slice(0, -1).forEach(p => hedef = hedef[p] ??= {});
    hedef[yol.at(-1)] = v;
  }
  return obj;
}

function hatalariTemizle(form) {
  $$(".err-msg", form).forEach(e => e.remove());
  $$(".invalid", form).forEach(e => e.classList.remove("invalid"));
}

function hatalariGoster(form, errors) {
  for (const [anahtar, mesajlar] of Object.entries(errors ?? {})) {
    const el = $$("[name]", form).find(i => i.name.toLowerCase() === anahtar.toLowerCase());
    const hedef = el ?? $(".actions", form);
    el?.classList.add("invalid");
    const div = document.createElement("div");
    div.className = "err-msg";
    div.textContent = (el ? "" : `${anahtar || "Genel"}: `) + mesajlar.join(" ");
    (el?.closest("label") ?? hedef).append(div);
  }
}

const tarih = (gun, saat) => {
  const d = new Date(); d.setDate(d.getDate() + gun); d.setHours(saat, 0, 0, 0);
  const p = n => String(n).padStart(2, "0");
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}T${p(d.getHours())}:00`;
};

const ornekler = {
  "etkinlik-hatali": {
    Ad: "API", Kategori: "Hackathon", Kontenjan: "3", BaslangicTarihi: tarih(-2, 10), BitisTarihi: tarih(-3, 10),
    Ucret: "99999", WebSitesi: "site-adresi", Etiketler: "a,b,c,d,e,f", Aciklama: "",
    "Mekan.Ad": "", "Mekan.Sehir": "", "Mekan.Adres": "kısa", "Mekan.PostaKodu": "34A"
  },
  "etkinlik-gecerli": {
    Ad: "Yapay Zekâ ve .NET Buluşması", Kategori: "Seminer", Kontenjan: "80", BaslangicTarihi: tarih(10, 14), BitisTarihi: tarih(10, 17),
    Ucret: "0", WebSitesi: "https://learn.microsoft.com", Etiketler: "ai, dotnet", Aciklama: "Öğrencilere açık seminer.",
    "Mekan.Ad": "Konferans Salonu", "Mekan.Sehir": "Eskişehir", "Mekan.Adres": "İki Eylül Kampüsü, Tepebaşı", "Mekan.PostaKodu": "26555"
  },
  "katilimci-hatali": {
    AdSoyad: "A1", Eposta: "ali@", EpostaTekrar: "veli@ornek.com", Telefon: "12345", TcKimlikNo: "12345678901", Yas: "12", KvkkOnay: false
  },
  "katilimci-gecerli": () => ({
    AdSoyad: "Ayşe Yılmaz", Eposta: `ayse${Math.floor(Math.random() * 1000)}@ornek.com`, Telefon: "05321234567",
    TcKimlikNo: "10000000146", Yas: "21", KvkkOnay: true
  })
};

function doldur(form, anahtar) {
  let veri = ornekler[anahtar];
  if (typeof veri === "function") veri = veri();
  if (veri.Eposta && !("EpostaTekrar" in veri)) veri.EpostaTekrar = veri.Eposta;
  for (const [ad, deger] of Object.entries(veri)) {
    const el = $(`[name="${ad}"]`, form);
    if (!el) continue;
    if (el.type === "checkbox") el.checked = !!deger; else el.value = deger;
  }
  hatalariTemizle(form);
}

async function listeyiYukle() {
  const p = new URLSearchParams({ sayfa: 1, boyut: $("#boyut").value });
  if ($("#arama").value.trim()) p.set("arama", $("#arama").value.trim());
  const { status, data } = await istek("GET", `/api/etkinlikler?${p}`);
  const liste = $("#liste"), hata = $("#listeHata");
  hata.innerHTML = "";
  if (status !== 200) {
    liste.innerHTML = "";
    hata.innerHTML = `<p class="err-msg">Query parametreleri doğrulanamadı (HTTP ${status}):</p>`;
    const pre = document.createElement("pre"); pre.className = "code";
    pre.textContent = JSON.stringify(data.errors ?? data, null, 2); hata.append(pre);
    yanitGoster(status, data);
    return;
  }
  liste.innerHTML = data.veriler.length ? "" : `<div class="empty">Kayıt bulunamadı.</div>`;
  const sec = $("#etkinlikSec");
  const secili = sec.value;
  sec.innerHTML = "";
  for (const e of data.veriler) {
    const yuzde = Math.round((e.kayitliKisi / e.kontenjan) * 100);
    const kart = document.createElement("article");
    kart.className = "card";
    kart.innerHTML = `
      <div class="row"><h3></h3><span class="badge"></span></div>
      <div class="meta"></div>
      <div class="bar"><i style="width:${yuzde}%"></i></div>
      <div class="row"><span class="meta"></span><button class="del" title="DELETE">Sil</button></div>
      <div class="tags"></div>`;
    $("h3", kart).textContent = `#${e.id} ${e.ad}`;
    $(".badge", kart).textContent = e.kategori;
    $$(".meta", kart)[0].textContent =
      `📍 ${e.mekan.ad}, ${e.mekan.sehir} · 📅 ${new Date(e.baslangicTarihi).toLocaleString("tr-TR", { dateStyle: "medium", timeStyle: "short" })} · ${e.ucret ? e.ucret + " TL" : "Ücretsiz"}`;
    $$(".meta", kart)[1].textContent = `${e.kayitliKisi}/${e.kontenjan} kişi · kalan ${e.kalanKontenjan}`;
    $(".tags", kart).append(...e.etiketler.map(t => Object.assign(document.createElement("span"), { textContent: "#" + t })));
    $(".del", kart).onclick = async () => {
      const r = await istek("DELETE", `/api/etkinlikler/${e.id}`);
      yanitGoster(r.status, r.data || "(204 No Content)");
      listeyiYukle();
    };
    liste.append(kart);
    sec.append(new Option(`${e.id} — ${e.ad} (kalan ${e.kalanKontenjan})`, e.id));
  }
  if ([...sec.options].some(o => o.value === secili)) sec.value = secili;
  else if (data.veriler.length) sec.value = data.veriler[0].id;
}

for (const form of $$("form.tabpane")) {
  form.addEventListener("submit", async ev => {
    ev.preventDefault();
    hatalariTemizle(form);
    let url = form.dataset.endpoint;
    if (url.includes("{id}")) {
      const id = $("#etkinlikSec").value;
      if (!id) { hatalariGoster(form, { "": ["Önce bir etkinlik seçin."] }); return; }
      url = url.replace("{id}", id);
    }
    let status, data;
    try {
      ({ status, data } = await istek("POST", url, formuJsonaCevir(form)));
    } catch {
      yanitGoster(0, "Sunucuya ulaşılamadı. Uygulamanın çalıştığından emin olun.");
      hatalariGoster(form, { "": ["Sunucuya ulaşılamadı."] });
      return;
    }
    yanitGoster(status, data);
    if (status === 400 && data.errors) hatalariGoster(form, data.errors);
    else if (status >= 400) hatalariGoster(form, { "": [data.detail ?? data.title ?? "Hata"] });
    else { toast("✓ Kayıt başarılı"); listeyiYukle(); }
  });
}

$$("[data-fill]").forEach(b => b.onclick = () => doldur(b.closest("form"), b.dataset.fill));

$$(".tab").forEach(t => t.onclick = () => {
  $$(".tab").forEach(x => x.classList.toggle("active", x === t));
  $$(".tabpane").forEach(p => p.classList.toggle("active", p.id === t.dataset.tab));
});

$("#yenile").onclick = listeyiYukle;
$("#boyut").onchange = listeyiYukle;
let aramaZamanlayici;
$("#arama").oninput = () => { clearTimeout(aramaZamanlayici); aramaZamanlayici = setTimeout(listeyiYukle, 300); };

(async () => {
  try {
    const r = await istek("GET", "/saglik");
    $("#saglik").textContent = r.status === 200 ? "● API çalışıyor" : "API hatası";
    if (r.status === 200) $("#saglik").classList.add("ok");
  } catch { $("#saglik").textContent = "API'ye ulaşılamadı"; }
  listeyiYukle();
})();
