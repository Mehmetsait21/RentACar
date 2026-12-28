using System.Drawing;
using System.Globalization;
using DevExpress.Utils;
using DevExpress.Utils.Html;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Tile;

namespace RentACar.UI
{
    /// <summary>
    /// Yönetim sayfalarının (Kiralamalar, Müşteriler, Kategoriler) ortak temeli (kalıtım + generic).
    /// Ortak kısım burada bir kez yazılır: başlık ve açıklama, ana işlem ve Excel düğmeleri, özet kartları,
    /// arama + sayılı filtre düğmeleri, HTML şablonlu liste, boş durum yazısı ve sağdan açılan detay paneli.
    /// Alt sınıf yalnızca kendine özel parçaları (veri, şablon, filtreler, detay içeriği) override eder.
    /// </summary>
    /// <typeparam name="TSatir">Listedeki bir satırın ekran modeli.</typeparam>
    public abstract class YonetimSayfasi<TSatir> : XtraForm, ISayfa where TSatir : class
    {
        protected static readonly CultureInfo Tr = new("tr-TR");
        protected static string Para(decimal tutar) => tutar.ToString("N0", Tr) + " ₺";

        /// <summary>Üstteki özet kartının tanımı; Deger her yenilemede tüm satırlardan yeniden hesaplanır.</summary>
        protected sealed record OzetKarti(string Etiket, string Simge, Color Renk, Func<IReadOnlyList<TSatir>, string> Deger);

        /// <summary>Filtre düğmesi (sekme): adı ve hangi satırları gösterdiği.</summary>
        protected sealed record Filtre(string Ad, Func<TSatir, bool> Kosul);

        private const int Kenar = 24;
        private const int Bosluk = 10;

        private readonly List<(IstatistikKarti Kart, OzetKarti Tanim)> _kartlar = new();
        private readonly List<(SimpleButton Dugme, Filtre Filtre)> _filtreDugmeleri = new();
        private List<TSatir> _tumu = new();
        private List<TSatir> _gorunen = new();
        private Filtre? _seciliFiltre;
        private int? _seciliId;
        private Size _ogeBoyutu;

        private TextEdit? _arama;
        private GridControl _grid = null!;
        private TileView _liste = null!;
        private LabelControl _bosYazi = null!;

        protected DetayPaneli Detay { get; } = new();

        // ---------------------------------------------------------------- Alt sınıfın dolduracağı parçalar

        protected abstract string Aciklama { get; }
        protected abstract string AnaDugmeYazisi { get; }
        protected abstract void AnaIslem();

        protected abstract IReadOnlyList<OzetKarti> OzetKartlari { get; }

        /// <summary>Boşsa arama ve filtre çubuğu hiç oluşturulmaz (ör. Kategoriler).</summary>
        protected virtual IReadOnlyList<Filtre> Filtreler => Array.Empty<Filtre>();
        protected virtual string AramaIpucu => "Ara...";
        protected virtual string AramaMetni(TSatir satir) => string.Empty;

        protected abstract List<TSatir> VerileriGetir();
        protected abstract int IdAl(TSatir satir);

        /// <summary>Listede bir öğenin HTML şablonu; alanlar ${Ad} ile TSatir'dan okunur.</summary>
        protected abstract string Sablon { get; }
        protected abstract IReadOnlyList<string> SablonAlanlari { get; }
        protected abstract string Stil(int genislik);

        /// <summary>Öğe yüksekliği ve verilen genişlikte kaç sütun olacağı (listelerde 1, kartlarda daha çok).</summary>
        protected abstract int OgeYuksekligi(int genislik);
        protected virtual int SutunSayisi(int genislik) => 1;

        /// <summary>Çizimden hemen önce satıra özel sınıf atamaları (rozet rengi, pasif düğme...).</summary>
        protected virtual void OgeyiOzellestir(TSatir satir, DxHtmlElement kok, bool secili) { }

        /// <summary>Öğedeki bir düğmeye tıklanırsa true döner; false ise satıra tıklanmış sayılır ve detay açılır.</summary>
        protected virtual bool OgeTiklandi(TSatir satir, string? ogeId) => false;

        /// <summary>Detay panelini doldurur; bu sayfada detay yoksa false döner.</summary>
        protected virtual bool DetayiDoldur(TSatir satir) => false;

        protected abstract string BosDurumMesaji { get; }
        protected abstract IReadOnlyList<ExcelSutunu<TSatir>> ExcelSutunlari { get; }

        // ---------------------------------------------------------------- Kurulum

        /// <summary>Arayüzü kurar. Alt sınıfın constructor'ı kendi alanlarını hazırladıktan sonra çağırır.</summary>
        protected void Kur(string baslik)
        {
            Text = baslik;
            _seciliFiltre = Filtreler.FirstOrDefault();

            var liste = new Panel { Dock = DockStyle.Fill };
            ListeyiKur();
            _bosYazi = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, Visible = false };
            _bosYazi.Appearance.Font = Tema.Yazi(12F);
            _bosYazi.Appearance.ForeColor = Tema.SolukYazi;
            _bosYazi.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            _bosYazi.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            _bosYazi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            liste.Controls.Add(_grid);
            liste.Controls.Add(_bosYazi);

            Detay.Kapatildi += () => { _seciliId = null; _liste.RefreshData(); };

            // Fill önce, kenara yaslananlar sonra; üsttekiler ters sırayla dizilir
            Controls.Add(liste);
            Controls.Add(Detay);
            if (Filtreler.Count > 0) Controls.Add(AracCubugu());
            Controls.Add(KartlariKur());
            Controls.Add(BaslikCubugu(baslik));
            Olcek.Uygula(this);
            Resize += (s, e) => DetayiYerlestir();
        }

        // Geniş pencerede detay sağa yaslanır ve liste daralır; dar pencerede listenin üzerine açılır panel olur
        private void DetayiYerlestir()
        {
            bool acilir = ClientSize.Width < Olcek.Px(1100);
            int genislik = Math.Clamp(ClientSize.Width / 3, Olcek.Px(360), Olcek.Px(430));
            Detay.Dock = acilir ? DockStyle.None : DockStyle.Right;
            Controls.SetChildIndex(Detay, acilir ? 0 : 1);
            if (acilir)
            {
                int ust = _grid.Parent!.Top;
                Detay.SetBounds(ClientSize.Width - genislik, ust, genislik, ClientSize.Height - ust);
            }
            else Detay.Width = genislik;
        }

        private Control BaslikCubugu(string baslik)
        {
            var cubuk = new Panel { Dock = DockStyle.Top, Height = 84, Padding = new Padding(Kenar, 10, Kenar, 0) };

            var ad = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 42, Text = baslik };
            ad.Appearance.Font = Tema.Baslik(20F);
            ad.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            var aciklama = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 24, Text = Aciklama };
            aciklama.Appearance.ForeColor = Tema.SolukYazi;
            aciklama.Appearance.Font = Tema.Yazi(10F);
            var yazilar = new Panel { Dock = DockStyle.Fill };
            yazilar.Controls.Add(aciklama);
            yazilar.Controls.Add(ad);

            var ana = FormYardimci.Dugme(AnaDugmeYazisi, "svgimages/icon%20builder/actions_add.svg", AnaIslem);
            ana.Size = new Size(180, 40);
            ana.Margin = new Padding(10, 0, 0, 0);
            FormYardimci.DugmeyiOneCikar(ana);
            var excel = FormYardimci.Dugme("Excel'e Aktar", "svgimages/export/exporttoxlsx.svg",
                () => ExcelAktarici.SorVeKaydet(this, Text, _gorunen, ExcelSutunlari));
            excel.Size = new Size(150, 40);
            excel.Margin = new Padding(0);

            var sag = new FlowLayoutPanel
            {
                Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Padding = new Padding(0, 8, 0, 0)
            };
            sag.Controls.Add(excel);
            sag.Controls.Add(ana);

            cubuk.Controls.Add(yazilar);
            cubuk.Controls.Add(sag);
            return cubuk;
        }

        private Control KartlariKur()
        {
            var tablo = new KartIzgarasi(enAzGenislik: 205, satirYuksekligi: 92, aralik: 12, enCokSutun: 4) { Padding = new Padding(Kenar, 4, Kenar, 8) };
            foreach (OzetKarti tanim in OzetKartlari)
            {
                var kart = new IstatistikKarti(tanim.Etiket, tanim.Simge, tanim.Renk) { Tiklanabilir = false };
                tablo.Controls.Add(kart);
                _kartlar.Add((kart, tanim));
            }
            return tablo;
        }

        // Üst satırda arama, alt satırda sayılı filtre düğmeleri (Araçlar sayfasındaki düzen)
        private Control AracCubugu()
        {
            var cubuk = new Panel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(Kenar, 4, Kenar, 4) };

            _arama = new TextEdit { Dock = DockStyle.Top, MaximumSize = new Size(800, 0) };   // geniş ekranda aşırı uzamasın
            _arama.Properties.NullValuePrompt = AramaIpucu;
            _arama.Properties.NullValuePromptShowForEmptyValue = true;
            _arama.Properties.ShowNullValuePromptWhenFocused = true;
            _arama.Properties.Appearance.Font = Tema.Yazi(10.5F);
            _arama.EditValueChanged += (s, e) => Suz();

            var dugmeler = new FlowLayoutPanel { Padding = new Padding(0, 8, 0, 0) };
            foreach (Filtre f in Filtreler)
            {
                var dugme = new SimpleButton { Height = 34, Margin = new Padding(0, 0, 6, 4) };
                dugme.Click += (s, e) => { _seciliFiltre = f; Suz(); };
                dugmeler.Controls.Add(dugme);
                _filtreDugmeleri.Add((dugme, f));
            }

            cubuk.Controls.Add(new IkiYanliSatir(dugmeler));   // dar pencerede düğmeler alt satıra geçer
            cubuk.Controls.Add(_arama);
            return cubuk;
        }

        // Liste, gruplama alanı ve filtre satırı olmayan bir TileView'dir; her satır HTML şablonuyla çizilir
        private void ListeyiKur()
        {
            _grid = new GridControl { Dock = DockStyle.Fill };
            _liste = new TileView(_grid);
            _liste.OptionsTiles.HighlightFocusedTileStyle = HighlightFocusedTileStyle.None;   // köşeli odak çerçevesi çizilmez; seçili kartı şablondaki altın çerçeve gösterir
            _liste.OptionsTiles.Orientation = Orientation.Vertical;   // yalnızca dikey kaydırma
            _liste.OptionsTiles.IndentBetweenItems = Bosluk;
            _liste.OptionsTiles.Padding = new Padding(Kenar, 6, Kenar, 12);
            _liste.OptionsTiles.ColumnCount = 0;
            _liste.OptionsTiles.RowCount = 0;
            _liste.OptionsTiles.HorizontalContentAlignment = HorzAlignment.Near;
            _liste.OptionsTiles.VerticalContentAlignment = VertAlignment.Top;
            _liste.OptionsTiles.ItemPadding = new Padding(0);
            _liste.OptionsHtmlTemplate.ItemAutoHeight = false;
            foreach (var g in new[] { _liste.Appearance.ItemNormal, _liste.Appearance.ItemFocused, _liste.Appearance.ItemSelected, _liste.Appearance.ItemHovered, _liste.Appearance.ItemPressed })
            {
                g.BackColor = Color.Transparent; g.BorderColor = Color.Transparent;
                g.Options.UseBackColor = true; g.Options.UseBorderColor = true;
            }
            foreach (string alan in SablonAlanlari) _liste.Columns.AddField(alan);
            _liste.TileHtmlTemplate.Template = Sablon;

            _liste.ItemCustomize += (s, e) =>
            {
                if (_liste.GetRow(e.RowHandle) is TSatir satir) OgeyiOzellestir(satir, e.HtmlElement, IdAl(satir) == _seciliId);
            };
            _liste.HtmlElementMouseClick += (s, e) =>
            {
                if (_liste.GetRow(e.RowHandle) is not TSatir satir) return;
                if (!OgeTiklandi(satir, e.ElementId)) DetayiAc(satir);
            };
            _grid.ViewCollection.Add(_liste);
            _grid.MainView = _liste;
            _grid.SizeChanged += (s, e) => GenisligiAyarla();
        }

        // Öğeler kullanılabilir genişliği eşit paylaşır; bu yüzden hiçbir alan kesilmez, yatay kaydırma çıkmaz
        private void GenisligiAyarla()
        {
            // Öğe boyutu 96 DPI ölçüsüyle verilir; DevExpress ekran ölçeğine kendisi büyütür
            int genislik = Olcek.Mantiksal(_grid.ClientSize.Width - SystemInformation.VerticalScrollBarWidth) - 2 * Kenar;
            if (genislik < 280) return;
            int sutun = Math.Max(1, SutunSayisi(genislik));
            int w = (genislik - Bosluk * (sutun - 1)) / sutun;
            var boyut = new Size(w, OgeYuksekligi(w));
            if (boyut == _ogeBoyutu) return;
            _ogeBoyutu = boyut;
            _liste.OptionsTiles.ItemSize = boyut;
            _liste.TileHtmlTemplate.Styles = Stil(boyut.Width);
        }

        // ---------------------------------------------------------------- Veri

        public void SayfaGosterildi() => Yenile();

        /// <summary>Verileri servisten yeniden okur; özetler, sayılar, liste ve açık detay birlikte yenilenir.</summary>
        protected void Yenile()
        {
            try
            {
                _tumu = VerileriGetir();
                foreach (var (kart, tanim) in _kartlar) kart.DegerYaz(tanim.Deger(_tumu));
                Suz();

                if (_seciliId is not int id) return;
                if (_tumu.FirstOrDefault(s => IdAl(s) == id) is { } satir) DetayiAc(satir);
                else DetayiKapat();
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster($"{Text} yüklenirken bir hata oluştu:\n" + ex.Message);
            }
        }

        private void Suz()
        {
            string aranan = _arama?.Text.Trim() ?? string.Empty;
            _gorunen = _tumu
                .Where(s => _seciliFiltre == null || _seciliFiltre.Kosul(s))
                .Where(s => aranan.Length == 0 || Tr.CompareInfo.IndexOf(AramaMetni(s), aranan, CompareOptions.IgnoreCase) >= 0)
                .ToList();

            foreach (var (dugme, filtre) in _filtreDugmeleri)
            {
                dugme.Text = $"{filtre.Ad} ({_tumu.Count(filtre.Kosul)})";
                FormYardimci.FiltreDugmesiniBoya(dugme, filtre == _seciliFiltre);
                FormYardimci.GenisligiYaziyaUydur(dugme);   // sayı değişince yazı kesilmesin
            }

            _grid.DataSource = _gorunen;
            _grid.Visible = _gorunen.Count > 0;
            _bosYazi.Visible = _gorunen.Count == 0;
            _bosYazi.Text = _tumu.Count == 0 ? BosDurumMesaji : "Bu filtreye uyan kayıt yok.";
            GenisligiAyarla();
        }

        private void DetayiAc(TSatir satir)
        {
            try
            {
                if (!DetayiDoldur(satir)) return;
                _seciliId = IdAl(satir);
                DetayiYerlestir();
                Detay.Goster();
                _liste.RefreshData();   // seçili satırın altın çerçevesi yenilensin
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Detay açılırken bir hata oluştu:\n" + ex.Message);
            }
        }

        protected void DetayiKapat()
        {
            _seciliId = null;
            Detay.Visible = false;
            _liste.RefreshData();
        }

        /// <summary>
        /// İş kuralı ve beklenmeyen hataları ortak biçimde gösterir; iş başarılıysa sayfayı yeniler.
        /// Alt sınıflardaki düğmeler işlemlerini bununla sarar.
        /// </summary>
        protected void Calistir(string islemAdi, Action islem)
        {
            try { islem(); }
            catch (Business.IsKuraliException ex) { FormYardimci.UyariGoster(ex.Message); }
            catch (ArgumentException ex) { FormYardimci.UyariGoster(ex.Message); }
            catch (Exception ex) { FormYardimci.HataGoster($"{islemAdi} sırasında bir hata oluştu:\n" + ex.Message); }
        }

        /// <summary>Tüm yönetim listelerinde ortak satır görünümü.</summary>
        protected static string OrtakStil(int w, int h) => @"
.kart { display: flex; align-items: center; width: " + (w - 4) + @"px; height: " + (h - 4) + @"px; border-radius: 12px; background-color: #26262a; border: 2px solid #3c3c42; }
.kart:hover { border: 2px solid #6a5a34; }
.secili { border: 2px solid #c9a45c; }
.ana { font-size: 11pt; font-weight: bold; color: #ffffff; }
.alt { font-size: 9pt; color: #a0a0a5; margin-top: 4px; }
.sag { text-align: right; }
.gizli { display: none; }
";
    }
}
