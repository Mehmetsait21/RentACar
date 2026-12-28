using System.Drawing;
using DevExpress.Utils.Html;
using DevExpress.XtraEditors;
using RentACar.Business;
using RentACar.Business.FiyatHesaplama;
using RentACar.Business.Vitrin;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>Kiralamalar listesindeki bir satırın ekran modeli (hazır metinler).</summary>
    public sealed class KiralamaSatiri
    {
        private static readonly System.Globalization.CultureInfo Tr = new("tr-TR");

        public KiralamaSatiri(Kiralama k, IadeGecikmesi? gecikme)
        {
            Kiralama = k;
            Gecikme = gecikme;
            Durum = KiralamaServisi.GorunurDurumuHesapla(k, DateTime.Today);
            Foto = AracFotografi.Kucuk(k.Arac.Plaka);
        }

        public Kiralama Kiralama { get; }
        public IadeGecikmesi? Gecikme { get; }   // yalnızca geç iade edilenlerde dolu
        public GorunurDurum Durum { get; }
        public Image Foto { get; }

        public string Arac => $"{Kiralama.Arac.Marka} {Kiralama.Arac.Model}";
        public string Plaka => Kiralama.Arac.Plaka;
        public string Musteri => Kiralama.Musteri.AdSoyad;
        public string RezNo => Kiralama.RezervasyonNo ?? "—";
        public string Tarih => $"{Kiralama.BaslangicTarihi:dd.MM.yyyy} – {Kiralama.BitisTarihi:dd.MM.yyyy}";
        public string TarihKisa => Kiralama.BaslangicTarihi.ToString("dd MMM", Tr) + " – " + Kiralama.BitisTarihi.ToString("dd MMM", Tr);   // dar liste için
        public string Sure => KiralamaServisi.GeriSayimMetni(Kiralama, DateTime.Today) ?? $"{Kiralama.GunSayisi} gün";
        public string Tutar => Kiralama.ToplamUcret.ToString("N0", Tr) + " ₺";
        public string GecikmeGunMetni => Gecikme is { } g ? $"{g.Gun} gün geç iade" : "";
        public string GecikmeUcretMetni => Gecikme is { } g ? $"Gecikme +{g.Ucret.ToString("N0", Tr)} ₺" : "";
        public string DurumMetni => DurumGorunumu.KisaMetin(Durum);

        public string OdemeMetni =>
            Durum == GorunurDurum.Iptal ? "—"
            : Kiralama.KalanBorc == 0 ? "Ödendi"
            : Kiralama.OdenenTutar > 0 ? $"Kalan {Kiralama.KalanBorc.ToString("N0", Tr)} ₺"
            : "Ödenmedi";
    }

    /// <summary>
    /// Yöneticinin Kiralamalar sayfası. Ortak yapı YonetimSayfasi'ndan gelir; burada yalnızca kiralamaya özel
    /// kartlar, sekmeler, satır şablonu ve detay paneli vardır. Yeni kiralama sihirbazda yapılır.
    /// </summary>
    public sealed class KiralamaForm : YonetimSayfasi<KiralamaSatiri>
    {
        private readonly KiralamaServisi _servis = new();
        private readonly OdemeServisi _odemeler = new();

        /// <summary>"+ Yeni Kiralama": ana pencere Kiralama Sihirbazı'nı açar.</summary>
        public event Action? YeniKiralamaIstendi;

        public KiralamaForm()
        {
            Kur("Kiralamalar");

            // Sihirbazdan kiralama yapılınca ya da ödeme alınınca açık sayfa kendini yeniler
            FormBildirici.KiralamaDegisti += Yenile;
            FormBildirici.OdemeDegisti += Yenile;
            FormClosed += (s, e) =>
            {
                FormBildirici.KiralamaDegisti -= Yenile;
                FormBildirici.OdemeDegisti -= Yenile;
            };
        }

        protected override string Aciklama => "Tüm rezervasyonlar, teslimler ve ödemeler. Ayrıntı için satıra tıklayın.";
        protected override string AnaDugmeYazisi => "Yeni Kiralama";
        protected override void AnaIslem() => YeniKiralamaIstendi?.Invoke();
        protected override string BosDurumMesaji => "Henüz kiralama yok.\n\"Yeni Kiralama\" ile ilk kiralamayı başlatabilirsiniz.";

        private static KiralamaYonetimOzeti Ozet(IEnumerable<KiralamaSatiri> s) =>
            KiralamaYonetimOzeti.Hesapla(s.Select(x => x.Kiralama), DateTime.Today);

        protected override IReadOnlyList<OzetKarti> OzetKartlari { get; } = new OzetKarti[]
        {
            new("Aktif", Simgeler.Kirala, Tema.Basarili, s => Ozet(s).Aktif.ToString()),
            new("Bugün Dönecek", Simgeler.Kiralama, Tema.Altin, s => Ozet(s).BugunDonecek.ToString()),
            new("Geciken", Simgeler.Iptal, Tema.Tehlike, s => Ozet(s).Geciken.ToString()),
            new("Tahsil Edilecek Tutar", Simgeler.Kampanya, Tema.Uyari, s => Para(Ozet(s).TahsilEdilecek))
        };

        protected override IReadOnlyList<Filtre> Filtreler { get; } = new Filtre[]
        {
            new("Tümü", _ => true),
            new("Teslim Bekleyen", s => s.Durum == GorunurDurum.TeslimBekliyor),
            new("Kullanımda", s => s.Durum == GorunurDurum.Kullanimda),
            new("Geciken", s => s.Durum == GorunurDurum.Gecikmis),
            new("Tamamlanan", s => s.Durum == GorunurDurum.Tamamlandi),
            new("İptal", s => s.Durum == GorunurDurum.Iptal)
        };

        protected override string AramaIpucu => "Müşteri, araç, plaka veya rezervasyon no ara...";
        protected override string AramaMetni(KiralamaSatiri s) => $"{s.Musteri} {s.Arac} {s.Plaka} {s.RezNo}";
        protected override List<KiralamaSatiri> VerileriGetir() => _servis.Listele().Select(k => new KiralamaSatiri(k, _servis.IadeGecikmesiGetir(k))).ToList();
        protected override int IdAl(KiralamaSatiri s) => s.Kiralama.Id;

        // ---------------------------------------------------------------- Satır şablonu

        protected override int OgeYuksekligi(int genislik) => 88;

        protected override IReadOnlyList<string> SablonAlanlari { get; } = new[]
        {
            nameof(KiralamaSatiri.Foto), nameof(KiralamaSatiri.Arac), nameof(KiralamaSatiri.Plaka), nameof(KiralamaSatiri.Musteri),
            nameof(KiralamaSatiri.RezNo), nameof(KiralamaSatiri.Tarih), nameof(KiralamaSatiri.TarihKisa), nameof(KiralamaSatiri.Sure), nameof(KiralamaSatiri.Tutar),
            nameof(KiralamaSatiri.OdemeMetni), nameof(KiralamaSatiri.DurumMetni),
            nameof(KiralamaSatiri.GecikmeGunMetni), nameof(KiralamaSatiri.GecikmeUcretMetni)
        };

        protected override string Sablon => @"
<div id='kart' class='kart'>
  <img class='foto' src='${Foto}' />
  <div class='s1'><div class='ana'>${Arac}</div><div class='alt'>${Plaka}</div></div>
  <div class='s2'><div class='ana ince'>${Musteri}</div><div class='alt'>${RezNo}</div></div>
  <div class='s3'><div class='tarih uzun'>${Tarih}</div><div class='tarih kisa'>${TarihKisa}</div><div class='alt'>${Sure}</div><div id='gecGun' class='gecikme gizli'>${GecikmeGunMetni}</div></div>
  <div class='s4 sag'><div class='ana'>${Tutar}</div><div id='odeme' class='odeme'>${OdemeMetni}</div><div id='gecUcret' class='gecikme gizli'>${GecikmeUcretMetni}</div></div>
  <div class='s5'><div id='durum' class='durum'>${DurumMetni}</div></div>
</div>";

        protected override string Stil(int w)
        {
            // Dar listede (detay paneli açıkken) fotoğraf gizlenir; sütunlar kalan genişliği oranlı paylaşır
            bool dar = w < 840;
            int foto = dar ? 0 : 118;
            int ic = w - foto - 5 * 14 - 12;
            int Pay(int genis, int darPay) => ic * (dar ? darPay : genis) / 100;
            return OrtakStil(w, OgeYuksekligi(w)) + DurumGorunumu.Css + @"
.foto { width: 112px; height: 70px; border-radius: 8px; margin-left: 6px; " + (dar ? "display: none;" : "") + @" }
.s1 { width: " + Pay(23, 23) + @"px; margin-left: 14px; }
.s2 { width: " + Pay(21, 21) + @"px; margin-left: 14px; }
.s3 { width: " + Pay(24, 19) + @"px; margin-left: 14px; }
.s4 { width: " + Pay(14, 17) + @"px; margin-left: 14px; }
.s5 { width: " + Pay(18, 20) + @"px; margin-left: 14px; }
.ana { font-size: " + (dar ? "9.5pt" : "11pt") + @"; }
.ince { font-weight: normal; }
.alt { font-size: " + (dar ? "8pt" : "9pt") + @"; }
.tarih { font-size: " + (dar ? "8.5pt" : "10pt") + @"; color: #d0d0d5; }
." + (dar ? "uzun" : "kisa") + @" { display: none; }
.odeme { font-size: " + (dar ? "8pt" : "9pt") + @"; margin-top: 4px; color: #a0a0a5; }
.gecikme { font-size: " + (dar ? "8pt" : "9pt") + @"; margin-top: 3px; color: #e06060; }
.borc { color: #e8963c; }
.odendi { color: #4cb078; }
.durum { padding: 4px 0; " + (dar ? "font-size: 8pt;" : "") + @" }
";
        }

        protected override void OgeyiOzellestir(KiralamaSatiri s, DxHtmlElement kok, bool secili)
        {
            if (kok.FindElementById("kart") is { } kart) kart.ClassName = secili ? "kart secili" : "kart";
            if (kok.FindElementById("durum") is { } durum) durum.ClassName = DurumGorunumu.CssSinifi(s.Durum);
            foreach (string id in new[] { "gecGun", "gecUcret" })
                if (kok.FindElementById(id) is { } gecikme) gecikme.ClassName = s.Gecikme != null ? "gecikme" : "gecikme gizli";
            if (kok.FindElementById("odeme") is { } odeme)
                odeme.ClassName = s.Durum == GorunurDurum.Iptal ? "odeme" : s.Kiralama.KalanBorc > 0 ? "odeme borc" : "odeme odendi";
        }

        // ---------------------------------------------------------------- Detay paneli

        protected override bool DetayiDoldur(KiralamaSatiri s)
        {
            Kiralama k = s.Kiralama;
            FiyatDokumu dokum = _servis.KiralamaDokumuGetir(k.Id);   // güvence ve ek hizmetleri de yükler
            var odemeler = _odemeler.Listele(k.Id);

            Detay.Basla(s.Arac, $"{s.Plaka} · {s.RezNo}", AracFotografi.Getir(s.Plaka));
            Detay.Satir("Durum", DurumGorunumu.KisaMetin(s.Durum), DurumGorunumu.Renk(s.Durum), true);
            if (KiralamaServisi.GeriSayimMetni(k, DateTime.Today) is { } sayim) Detay.Satir("Süre bilgisi", sayim);
            Detay.Satir("Alış", $"{k.BaslangicTarihi:dd.MM.yyyy}");
            Detay.Satir("İade", $"{k.BitisTarihi:dd.MM.yyyy} ({k.GunSayisi} gün)");
            if (k.TeslimTarihi is DateTime teslim) Detay.Satir("Teslim alındı", $"{teslim:dd.MM.yyyy}");
            if (s.Gecikme is { } gecikme)
            {
                Detay.Satir("Gecikme", $"{gecikme.Gun} gün", Tema.Tehlike, true);
                Detay.Satir("Gecikme ücreti", Para(gecikme.Ucret), Tema.Tehlike, true);
            }
            if (k.AlisKm is int alisKm) Detay.Satir("Alış kilometresi", $"{alisKm.ToString("N0", Tr)} km");
            if (k.IadeKm is int iadeKm) Detay.Satir("İade kilometresi", $"{iadeKm.ToString("N0", Tr)} km");
            Detay.Satir("Alış şubesi", SubeServisi.AdGetir(k.AlisSubesi));
            Detay.Satir("İade şubesi", SubeServisi.AdGetir(k.IadeSubesi ?? k.AlisSubesi));

            Detay.Bolum("Müşteri");
            Detay.Satir("Ad Soyad", s.Musteri);
            Detay.Satir("Telefon", MetinBicimi.Telefon(k.Musteri.Telefon));
            Detay.Satir("E-posta", k.Musteri.Eposta ?? "—");

            Detay.Bolum("Güvence ve Ek Hizmetler");
            Detay.Satir("Güvence", k.GuvencePaketi?.Ad ?? "Seçilmedi");
            if (k.GuvencePaketi is { } g)
            {
                decimal muafiyet = g.MuafiyetHesapla(k.Arac.Kategori?.Ad);
                Detay.Satir("Muafiyet", muafiyet == 0 ? "yok" : Para(muafiyet));
            }
            var ekler = k.EkHizmetler.Select(e => e.EkHizmet.Ad).ToList();
            Detay.Satir("Ek hizmetler", ekler.Count == 0 ? "Yok" : string.Join(", ", ekler));

            Detay.Bolum("Fiyat Dökümü");
            foreach (FiyatKalemi kalem in dokum.Kalemler)
                Detay.Satir(kalem.Ad, (kalem.Tutar < 0 ? "−" : "") + Para(Math.Abs(kalem.Tutar)), kalem.Tutar < 0 ? Tema.Basarili : null);
            Detay.Satir("Toplam", Para(k.ToplamUcret), Tema.Altin, true);

            Detay.Bolum("Ödeme Geçmişi");
            if (odemeler.Count == 0) Detay.Not("Henüz ödeme alınmadı.");
            foreach (Odeme o in odemeler)
                Detay.Satir($"{o.OdemeTarihi:dd.MM.yyyy HH:mm} · {EnumYardimci.Metin(o.OdemeTipi)}", Para(o.Tutar));
            Detay.Satir("Kalan borç", Para(k.KalanBorc), k.KalanBorc > 0 ? Tema.Uyari : Tema.Basarili, true);

            // Yalnızca bu durumda yapılabilen işlemlerin düğmeleri eklenir
            if (k.KalanBorc > 0)
                Detay.Dugme("Ödeme Al", Simgeler.Kampanya, () => OdemeAl(k), oneCikan: true);
            if (s.Durum is GorunurDurum.Kullanimda or GorunurDurum.Gecikmis)
                Detay.Dugme("Teslim Al", Simgeler.Arac, () => TeslimAl(k));
            if (KiralamaServisi.IptalEdilebilirMi(k, DateTime.Today) && odemeler.Count == 0)   // ödemesi alınmış kiralama iptal edilemez
                Detay.Dugme("İptal Et", Simgeler.Iptal, () => IptalEt(s));
            if (s.Durum != GorunurDurum.Iptal)
                Detay.Dugme("PDF Sözleşme", Simgeler.Pdf, () => SozlesmeOnizlemeForm.Ac(this, k.Id));
            return true;
        }

        private void OdemeAl(Kiralama k) => Calistir("Ödeme alma", () =>
        {
            using var form = new OdemeAlForm(k);
            if (form.ShowDialog(this) != DialogResult.OK) return;
            FormBildirici.OdemeDegistiBildir();   // bu sayfa ve Ana Sayfa'daki tahsilat yenilenir
            FormYardimci.BilgiGoster($"{Para(form.Odeme!.Tutar)} tutarında ödeme alındı.");
        });

        private void TeslimAl(Kiralama k) => Calistir("Teslim alma", () =>
        {
            using var form = new TeslimAlForm(k);
            if (form.ShowDialog(this) != DialogResult.OK) return;
            FormBildirici.KiralamaDegistiBildir();
            FormYardimci.BilgiGoster(form.GecikmeUcreti > 0
                ? $"Araç teslim alındı.\nGecikme ücreti: {Para(form.GecikmeUcreti)}"
                : "Araç teslim alındı.");
        });

        private void IptalEt(KiralamaSatiri s) => Calistir("İptal", () =>
        {
            var cevap = XtraMessageBox.Show($"{s.Musteri} adına {s.Arac} ({s.Tarih}) kiralaması iptal edilecek. Emin misiniz?",
                "Kiralamayı İptal Et", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (cevap != DialogResult.Yes) return;
            _servis.IptalEt(s.Kiralama.Id);
            FormBildirici.KiralamaDegistiBildir();
        });

        protected override IReadOnlyList<ExcelSutunu<KiralamaSatiri>> ExcelSutunlari { get; } = new ExcelSutunu<KiralamaSatiri>[]
        {
            new("Rezervasyon No", s => s.RezNo), new("Araç", s => s.Arac), new("Plaka", s => s.Plaka), new("Müşteri", s => s.Musteri),
            new("Alış", s => s.Kiralama.BaslangicTarihi.Date, "dd.MM.yyyy"), new("İade", s => s.Kiralama.BitisTarihi.Date, "dd.MM.yyyy"),
            new("Gün", s => s.Kiralama.GunSayisi), new("Tutar", s => s.Kiralama.ToplamUcret, "#,##0.00"),
            new("Ödenen", s => s.Kiralama.OdenenTutar, "#,##0.00"), new("Kalan Borç", s => s.Kiralama.KalanBorc, "#,##0.00"),
            new("Durum", s => s.DurumMetni)
        };
    }
}
