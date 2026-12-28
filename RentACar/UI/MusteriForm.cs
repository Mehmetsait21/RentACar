using DevExpress.Utils.Html;
using DevExpress.XtraEditors;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>Müşteri listesindeki bir satırın ekran modeli (hazır metinler, TC maskeli).</summary>
    public sealed class MusteriSatiri
    {
        private static readonly System.Globalization.CultureInfo Tr = new("tr-TR");

        public MusteriSatiri(MusteriOzeti ozet) => Ozet = ozet;

        public MusteriOzeti Ozet { get; }
        public Musteri Musteri => Ozet.Musteri;

        public string BasHarfler => Avatar.BasHarfler(Musteri.AdSoyad);
        public string AdSoyad => Musteri.AdSoyad;
        public string Tc => "TC " + MetinBicimi.TcMaskele(Musteri.TCKimlikNo);
        public string Telefon => MetinBicimi.Telefon(Musteri.Telefon);
        public string Eposta => Musteri.Eposta ?? "E-posta yok";
        public string EhliyetYili => $"{Musteri.EhliyetYiliHesapla(DateTime.Today)} yıl";
        public string EhliyetAlis => $"ehliyet ({Musteri.EhliyetTarihi.Year})";
        public string KiralamaSayisi => Ozet.KiralamaSayisi.ToString();
        public string Harcama => Ozet.ToplamHarcama.ToString("N0", Tr) + " ₺";
        public string BorcMetni => Ozet.KalanBorc > 0 ? $"Borç {Ozet.KalanBorc.ToString("N0", Tr)} ₺" : "harcama";
    }

    /// <summary>
    /// Yöneticinin Müşteriler sayfası. Ortak yapı YonetimSayfasi'ndan gelir; veritabanına doğrudan erişmez,
    /// yalnızca servisleri kullanır.
    /// </summary>
    public sealed class MusteriForm : YonetimSayfasi<MusteriSatiri>
    {
        private readonly MusteriServisi _servis = new();
        private readonly KiralamaServisi _kiralamalar = new();

        /// <summary>"Bu Müşteriye Kirala": ana pencere sihirbazı bu müşteri seçili olarak açar.</summary>
        public event Action<int>? KiralaIstendi;

        public MusteriForm()
        {
            Kur("Müşteriler");
            FormBildirici.KiralamaDegisti += Yenile;
            FormBildirici.OdemeDegisti += Yenile;
            FormClosed += (s, e) =>
            {
                FormBildirici.KiralamaDegisti -= Yenile;
                FormBildirici.OdemeDegisti -= Yenile;
            };
        }

        protected override string Aciklama => "Müşteri bilgileri, kiralama geçmişi ve borç durumu.";
        protected override string AnaDugmeYazisi => "Yeni Müşteri";
        protected override void AnaIslem() => Duzenle(null);
        protected override string BosDurumMesaji => "Henüz müşteri yok.\n\"Yeni Müşteri\" ile ilk müşteriyi ekleyebilirsiniz.";

        protected override IReadOnlyList<OzetKarti> OzetKartlari { get; } = new OzetKarti[]
        {
            new("Toplam Müşteri", Simgeler.Musteri, Tema.Altin, s => s.Count.ToString()),
            new("Aktif Kiralaması Olan", Simgeler.Kirala, Tema.Basarili, s => s.Count(m => m.Ozet.AktifKiralamaVar).ToString()),
            new("Bu Ay Yeni", Simgeler.YeniMusteri, Tema.Uyari, s => s.Count(m => m.Ozet.BuAyYeni(DateTime.Today)).ToString())
        };

        protected override IReadOnlyList<Filtre> Filtreler { get; } = new Filtre[]
        {
            new("Tümü", _ => true),
            new("Aktif Kiralaması Olan", s => s.Ozet.AktifKiralamaVar),
            new("Borcu Olan", s => s.Ozet.KalanBorc > 0)
        };

        protected override string AramaIpucu => "Ad soyad, telefon, e-posta veya TC Kimlik No ara...";

        // Telefon hem "0505 123" hem "0505123" yazılınca bulunsun
        protected override string AramaMetni(MusteriSatiri s) =>
            $"{s.AdSoyad} {s.Telefon} {s.Telefon.Replace(" ", "")} {s.Musteri.Eposta} {s.Musteri.TCKimlikNo}";

        protected override List<MusteriSatiri> VerileriGetir() => _servis.OzetListele().Select(o => new MusteriSatiri(o)).ToList();
        protected override int IdAl(MusteriSatiri s) => s.Musteri.Id;

        // ---------------------------------------------------------------- Satır şablonu

        protected override int OgeYuksekligi(int genislik) => 76;

        protected override IReadOnlyList<string> SablonAlanlari { get; } = new[]
        {
            nameof(MusteriSatiri.BasHarfler), nameof(MusteriSatiri.AdSoyad), nameof(MusteriSatiri.Tc), nameof(MusteriSatiri.Telefon),
            nameof(MusteriSatiri.Eposta), nameof(MusteriSatiri.EhliyetYili), nameof(MusteriSatiri.EhliyetAlis),
            nameof(MusteriSatiri.KiralamaSayisi), nameof(MusteriSatiri.Harcama), nameof(MusteriSatiri.BorcMetni)
        };

        protected override string Sablon => @"
<div id='kart' class='kart'>
  <div class='avatar'>${BasHarfler}</div>
  <div class='s1'><div class='ana'>${AdSoyad}</div><div class='alt'>${Tc}</div></div>
  <div class='s2'><div class='tel'>${Telefon}</div><div class='alt'>${Eposta}</div></div>
  <div class='s3'><div class='tel'>${EhliyetYili}</div><div class='alt'>${EhliyetAlis}</div></div>
  <div class='s4'><div class='tel'>${KiralamaSayisi}</div><div class='alt'>kiralama</div></div>
  <div class='s5 sag'><div class='ana'>${Harcama}</div><div id='borc' class='alt'>${BorcMetni}</div></div>
</div>";

        protected override string Stil(int w)
        {
            bool dar = w < 760;   // detay paneli açıkken yazılar küçülür, sütunlar yine sığar
            int ic = w - 58 - 5 * 12 - 20;
            int Pay(int yuzde) => ic * yuzde / 100;
            return OrtakStil(w, OgeYuksekligi(w)) + @"
.avatar { display: flex; align-items: center; justify-content: center; width: 42px; height: 42px; margin-left: 14px; border-radius: 21px; background-color: #c9a45c; color: #1c160a; font-size: 11pt; font-weight: bold; }
.s1 { width: " + Pay(24) + @"px; margin-left: 12px; }
.s2 { width: " + Pay(31) + @"px; margin-left: 12px; }
.s3 { width: " + Pay(17) + @"px; margin-left: 12px; }
.s4 { width: " + Pay(11) + @"px; margin-left: 12px; }
.s5 { width: " + Pay(17) + @"px; margin-left: 12px; }
.ana { font-size: " + (dar ? "9.5pt" : "11pt") + @"; }
.tel { font-size: " + (dar ? "9pt" : "10.5pt") + @"; color: #d0d0d5; }
.alt { font-size: " + (dar ? "8pt" : "9pt") + @"; }
.borc { color: #e8963c; }
";
        }

        protected override void OgeyiOzellestir(MusteriSatiri s, DxHtmlElement kok, bool secili)
        {
            if (kok.FindElementById("kart") is { } kart) kart.ClassName = secili ? "kart secili" : "kart";
            if (kok.FindElementById("borc") is { } borc) borc.ClassName = s.Ozet.KalanBorc > 0 ? "alt borc" : "alt";
        }

        // ---------------------------------------------------------------- Detay paneli

        protected override bool DetayiDoldur(MusteriSatiri s)
        {
            Musteri m = s.Musteri;
            Detay.Basla(m.AdSoyad, $"Müşteri kaydı: {m.OlusturmaTarihi:dd.MM.yyyy}");

            Detay.Bolum("Bilgiler");
            Detay.MaskeliSatir("TC Kimlik No", MetinBicimi.TcMaskele(m.TCKimlikNo), m.TCKimlikNo);
            Detay.Satir("Telefon", s.Telefon);
            Detay.Satir("E-posta", m.Eposta ?? "—");
            Detay.Satir("Doğum tarihi", m.DogumTarihi is DateTime d ? $"{d:dd.MM.yyyy} ({m.YasHesapla(DateTime.Today)} yaş)" : "Eksik",
                m.DogumTarihi == null ? Tema.Uyari : null);
            Detay.Satir("Ehliyet no", m.EhliyetNo);
            Detay.Satir("Ehliyet alış tarihi", $"{m.EhliyetTarihi:dd.MM.yyyy} ({s.EhliyetYili})");

            Detay.Bolum("Hesap Özeti");
            Detay.Satir("Kiralama sayısı", s.KiralamaSayisi);
            Detay.Satir("Toplam harcama", s.Harcama);
            Detay.Satir("Kalan borç", Para(s.Ozet.KalanBorc), s.Ozet.KalanBorc > 0 ? Tema.Uyari : Tema.Basarili, true);

            Detay.Bolum("Kiralama Geçmişi");
            var gecmis = _kiralamalar.MusteriKiralamalari(m.Id);
            if (gecmis.Count == 0) Detay.Not("Henüz kiralama yapmadı.");
            foreach (Kiralama k in gecmis)
            {
                GorunurDurum durum = KiralamaServisi.GorunurDurumuHesapla(k, DateTime.Today);
                Detay.Satir($"{k.Arac.Marka} {k.Arac.Model}", Para(k.ToplamUcret), kalin: true);
                Detay.Satir($"{k.BaslangicTarihi:dd.MM.yyyy} – {k.BitisTarihi:dd.MM.yyyy}", DurumGorunumu.KisaMetin(durum), DurumGorunumu.Renk(durum));
            }

            Detay.Dugme("Bu Müşteriye Kirala", Simgeler.Kirala, () => KiralaIstendi?.Invoke(m.Id), oneCikan: true);
            Detay.Dugme("Düzenle", Simgeler.Guncelle, () => Duzenle(m));
            Detay.Dugme("Sil", Simgeler.Sil, () => Sil(m), pasifNedeni: _servis.SilmeEngeli(m.Id));
            return true;
        }

        private void Duzenle(Musteri? musteri) => Calistir("Müşteri kaydı", () =>
        {
            using var form = new MusteriDuzenleForm(musteri);
            if (form.ShowDialog(this) == DialogResult.OK) Yenile();
        });

        private void Sil(Musteri m) => Calistir("Müşteri silme", () =>
        {
            var cevap = XtraMessageBox.Show($"{m.AdSoyad} kaydı silinecek. Emin misiniz?", "Müşteriyi Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (cevap != DialogResult.Yes) return;
            _servis.Sil(m.Id);
            Yenile();
        });

        // Kişisel veri olduğu için TC dosyaya da maskeli yazılır
        protected override IReadOnlyList<ExcelSutunu<MusteriSatiri>> ExcelSutunlari { get; } = new ExcelSutunu<MusteriSatiri>[]
        {
            new("Ad Soyad", s => s.AdSoyad), new("TC Kimlik No", s => MetinBicimi.TcMaskele(s.Musteri.TCKimlikNo)),
            new("Telefon", s => s.Telefon), new("E-posta", s => s.Musteri.Eposta),
            new("Doğum Tarihi", s => s.Musteri.DogumTarihi, "dd.MM.yyyy"), new("Ehliyet Tarihi", s => s.Musteri.EhliyetTarihi, "dd.MM.yyyy"),
            new("Kiralama Sayısı", s => s.Ozet.KiralamaSayisi), new("Toplam Harcama", s => s.Ozet.ToplamHarcama, "#,##0.00"),
            new("Kalan Borç", s => s.Ozet.KalanBorc, "#,##0.00")
        };
    }
}
