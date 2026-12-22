using System.Drawing;
using DevExpress.Utils.Html;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>Kategoriler sayfasındaki bir kartın ekran modeli (hazır metinler).</summary>
    public sealed class KategoriKarti
    {
        private static readonly System.Globalization.CultureInfo Tr = new("tr-TR");

        public KategoriKarti(KategoriOzeti ozet)
        {
            Ozet = ozet;
            Foto = AracFotografi.Getir(ozet.FotoPlaka);
        }

        public KategoriOzeti Ozet { get; }
        public Image Foto { get; }
        public string Ad => Ozet.Kategori.Ad;
        public string AracMetni => $"{Ozet.AracSayisi} araç";
        public string MusaitMetni => $"{Ozet.MusaitSayisi} müsait";
        public string FiyatMetni => Ozet.EnDusukFiyat is decimal f ? f.ToString("N0", Tr) + " ₺ / gün" : "—";
        public string FiyatKurali => Ozet.FiyatKurali;
        public string SurucuSarti => Ozet.SurucuSarti;
        public string SilmeNotu => Ozet.SilmeEngeli is string neden ? "Silinemez: " + neden : "Bu kategoride araç yok, silinebilir.";
    }

    /// <summary>
    /// Kategoriler sayfası: büyük fotoğraflı kartlar. Fiyat kuralı ve sürücü şartı iş katmanından okunur.
    /// Ortak yapı YonetimSayfasi'ndan gelir; bu sayfada filtre çubuğu ve detay paneli kullanılmaz.
    /// </summary>
    public sealed class KategoriForm : YonetimSayfasi<KategoriKarti>
    {
        private readonly KategoriServisi _servis = new();

        /// <summary>"Araçları Gör": Araçlar sayfası bu kategoriyle açılır.</summary>
        public event Action<string>? AraclarIstendi;

        public KategoriForm() => Kur("Kategoriler");

        protected override string Aciklama => "Araç sınıfları, fiyat kuralları ve sürücü şartları.";
        protected override string AnaDugmeYazisi => "Yeni Kategori";
        protected override void AnaIslem() => Duzenle(null);
        protected override string BosDurumMesaji => "Henüz kategori yok.\n\"Yeni Kategori\" ile ilk kategoriyi ekleyebilirsiniz.";

        protected override IReadOnlyList<OzetKarti> OzetKartlari { get; } = new OzetKarti[]
        {
            new("Kategori", Simgeler.Kategori, Tema.Altin, k => k.Count.ToString()),
            new("Toplam Araç", Simgeler.Arac, Tema.Uyari, k => k.Sum(x => x.Ozet.AracSayisi).ToString()),
            new("Müsait Araç", Simgeler.Baslat, Tema.Basarili, k => k.Sum(x => x.Ozet.MusaitSayisi).ToString())
        };

        protected override List<KategoriKarti> VerileriGetir() => _servis.OzetListele().Select(o => new KategoriKarti(o)).ToList();
        protected override int IdAl(KategoriKarti k) => k.Ozet.Kategori.Id;

        // ---------------------------------------------------------------- Kart şablonu

        // Geniş ekranda 4 kart yan yana, dar ekranda ikişerli
        protected override int SutunSayisi(int genislik) => genislik >= 920 ? 4 : genislik >= 520 ? 2 : 1;
        private static int FotoYuksekligi(int w) => w * 10 / 16;   // fotoğraflar 16:10, oran bozulmaz
        protected override int OgeYuksekligi(int genislik) => FotoYuksekligi(genislik) + 296;

        protected override IReadOnlyList<string> SablonAlanlari { get; } = new[]
        {
            nameof(KategoriKarti.Foto), nameof(KategoriKarti.Ad), nameof(KategoriKarti.AracMetni), nameof(KategoriKarti.MusaitMetni),
            nameof(KategoriKarti.FiyatMetni), nameof(KategoriKarti.FiyatKurali), nameof(KategoriKarti.SurucuSarti), nameof(KategoriKarti.SilmeNotu)
        };

        protected override string Sablon => @"
<div id='kart' class='kkart'>
  <img class='foto' src='${Foto}' />
  <div class='icerik'>
    <div class='baslik'>${Ad}</div>
    <div class='satir'><div class='ad'>${AracMetni}</div><div class='deger musait'>${MusaitMetni}</div></div>
    <div class='satir'><div class='ad'>En düşük</div><div class='deger fiyat'>${FiyatMetni}</div></div>
    <div class='satir'><div class='ad'>Fiyat kuralı</div><div class='deger'>${FiyatKurali}</div></div>
    <div class='satir'><div class='ad'>Sürücü</div><div class='deger'>${SurucuSarti}</div></div>
    <div id='araclar' class='dugme altin'>Araçları Gör</div>
    <div class='ikili'>
      <div id='duzenle' class='dugme yari'>Düzenle</div>
      <div id='sil' class='dugme yari son'>Sil</div>
    </div>
    <div class='not'>${SilmeNotu}</div>
  </div>
</div>";

        // DevExpress CSS'inde width, padding ve border'ı içermez; bu yüzden iç genişlikler tek tek düşülür
        protected override string Stil(int w)
        {
            int ic = w - 4 - 28;               // kenarlık (2+2) ve iç boşluk (14+14)
            int yari = (ic - 8) / 2 - 2;
            return @"
.kkart { width: " + (w - 4) + @"px; height: " + (OgeYuksekligi(w) - 4) + @"px; border-radius: 14px; background-color: #26262a; border: 2px solid #3c3c42; }
.kkart:hover { border: 2px solid #6a5a34; }
.foto { width: " + (w - 4) + @"px; height: " + FotoYuksekligi(w) + @"px; border-radius: 12px 12px 0 0; }
.icerik { padding: 10px 14px; }
.baslik { font-size: 15pt; font-weight: bold; color: #ffffff; margin-bottom: 6px; }
.satir { display: flex; width: " + ic + @"px; margin-bottom: 5px; font-size: 9.5pt; }
.ad { width: " + (ic * 38 / 100) + @"px; color: #a0a0a5; }
.deger { width: " + (ic * 62 / 100) + @"px; color: #ffffff; text-align: right; }
.musait { color: #4cb078; font-weight: bold; }
.fiyat { color: #c9a45c; font-weight: bold; }
.dugme { width: " + (ic - 2) + @"px; padding: 7px 0; text-align: center; border-radius: 8px; border: 1px solid #55555c; color: #ffffff; font-size: 9.5pt; font-weight: bold; }
.dugme:hover { background-color: #3a3a40; }
.altin { margin-top: 5px; background-color: #c9a45c; border: 1px solid #c9a45c; color: #1c160a; }
.altin:hover { background-color: #dcb870; }
.ikili { display: flex; margin-top: 8px; }
.yari { width: " + yari + @"px; margin-right: 8px; }
.son { margin-right: 0; }
.pasif { background-color: #3a3a3e; border: 1px solid #3a3a3e; color: #77777c; }
.pasif:hover { background-color: #3a3a3e; }
.not { font-size: 8pt; color: #a0a0a5; margin-top: 8px; }
";
        }

        protected override void OgeyiOzellestir(KategoriKarti k, DxHtmlElement kok, bool secili)
        {
            if (kok.FindElementById("sil") is { } sil)
                sil.ClassName = k.Ozet.SilmeEngeli == null ? "dugme yari son" : "dugme yari son pasif";
        }

        protected override bool OgeTiklandi(KategoriKarti k, string? ogeId)
        {
            switch (ogeId)
            {
                case "araclar": AraclarIstendi?.Invoke(k.Ad); break;
                case "duzenle": Duzenle(k.Ozet.Kategori); break;
                case "sil" when k.Ozet.SilmeEngeli == null: Sil(k.Ozet.Kategori); break;   // pasifken tıklama yok sayılır, neden kartta yazar
            }
            return true;   // bu sayfada detay paneli yok
        }

        // ---------------------------------------------------------------- İşlemler

        private void Duzenle(Kategori? kategori) => Calistir("Kategori kaydı", () =>
        {
            using var form = new KategoriDuzenleForm(kategori);
            if (form.ShowDialog(this) == DialogResult.OK) Yenile();
        });

        private void Sil(Kategori kategori) => Calistir("Kategori silme", () =>
        {
            var cevap = XtraMessageBox.Show($"\"{kategori.Ad}\" kategorisi silinecek. Emin misiniz?", "Kategoriyi Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (cevap != DialogResult.Yes) return;
            _servis.Sil(kategori.Id);
            Yenile();
        });

        protected override IReadOnlyList<ExcelSutunu<KategoriKarti>> ExcelSutunlari { get; } = new ExcelSutunu<KategoriKarti>[]
        {
            new("Kategori", k => k.Ad), new("Araç Sayısı", k => k.Ozet.AracSayisi), new("Müsait", k => k.Ozet.MusaitSayisi),
            new("En Düşük Günlük Fiyat", k => k.Ozet.EnDusukFiyat, "#,##0.00"), new("Fiyat Kuralı", k => k.FiyatKurali), new("Sürücü Şartı", k => k.SurucuSarti)
        };
    }

    /// <summary>
    /// Kategori ekleme/düzenleme penceresi. Fiyat kuralı ve sürücü şartı kategori adına bağlı olduğu için,
    /// yazılan ada hangi kuralların uygulanacağı kaydetmeden önce gösterilir.
    /// </summary>
    public sealed class KategoriDuzenleForm : KucukIslemFormu
    {
        private readonly KategoriServisi _servis = new();
        private readonly Kategori? _duzenlenen;
        private readonly TextEdit _ad = new();

        public KategoriDuzenleForm(Kategori? duzenlenen) : base(duzenlenen == null ? "Yeni Kategori" : "Kategoriyi Düzenle", 78)
        {
            _duzenlenen = duzenlenen;
            _ad.Properties.MaxLength = 50;
            _ad.Text = duzenlenen?.Ad ?? string.Empty;
            _ad.EditValueChanged += (s, e) => { Hata.SetError(_ad, string.Empty); KurallariYaz(); };
            Kur(duzenlenen == null ? "Kategoriyi Ekle" : "Kaydet", ("Kategori Adı", _ad));
            KurallariYaz();
        }

        private void KurallariYaz() =>
            Bilgi.Text = $"{Soluk("Bu ada uygulanacak kurallar:")}<br>Fiyat: <b>{KategoriOzeti.FiyatKuraliGetir(_ad.Text)}</b>   " +
                         $"Sürücü: <b>{KiralamaKurallari.SurucuSartiGetir(_ad.Text).Metin}</b>";

        protected override bool Uygula()
        {
            try
            {
                var taslak = new Kategori { Ad = _ad.Text };   // ad kuralları property'nin set bloğunda denetlenir
                if (_duzenlenen == null) _servis.Ekle(taslak);
                else
                {
                    _duzenlenen.Ad = taslak.Ad;
                    _servis.Guncelle(_duzenlenen);   // aynı ad varsa servis eski adı geri yükler
                }
                return true;
            }
            catch (Exception ex) when (ex is ArgumentException or IsKuraliException)
            {
                Hata.SetError(_ad, ex.Message, ErrorType.Warning);
                return false;
            }
        }
    }
}
