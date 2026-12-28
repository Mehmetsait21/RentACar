using System.Drawing;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Tile;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Araç vitrini: fotoğraflı kartlar (TileView) ya da liste (GridView), üstte filtre çubuğu.
    /// Ekleme ve düzenleme AracDuzenleFormu penceresinde yapılır.
    /// Bu form veritabanına doğrudan erişmez; sadece Business katmanındaki servisleri kullanır.
    /// </summary>
    public partial class AracForm : XtraForm, ISayfa
    {
        // Servisler: tüm iş kuralları ve veri işlemleri burada yapılır
        private readonly AracServisi _aracServisi = new();
        private readonly KategoriServisi _kategoriServisi = new();

        // Liste
        private GridControl _grid = null!;
        private GridView _gorunum = null!;   // liste (tablo) görünümü
        private TileView _kartlar = null!;   // fotoğraflı kart görünümü

        private readonly IOturum _oturum;
        private readonly bool _yonetici;   // araç ekleme/düzenleme/silme yetkisi

        // Listede seçili aracın Id'si (filtre değişince ya da liste yenilenince seçim korunur)
        private int? _seciliId;

        /// <summary>Karttaki "Kirala"ya basılınca tetiklenir: araç Id, alış ve iade tarihi.</summary>
        public event Action<int, DateTime, DateTime>? KiralaIstendi;

        /// <summary>Karta tıklanınca tetiklenir: araç Id (detay sayfası açılır).</summary>
        public event Action<int>? DetayIstendi;

        // Şu an ekranda olan görünüm (kart ya da liste)
        private ColumnView Aktif => (ColumnView)_grid.MainView;

        public AracForm(IOturum oturum)
        {
            _oturum = oturum;
            _yonetici = oturum.Yapabilir(Islem.AracEkleDuzenleSil);

            Text = "Araçlar";
            Size = new Size(1280, 720);

            ArayuzuOlustur();
            Olcek.Uygula(this);
            KategorileriYukle();
            ListeyiYenile(null);
        }

        // ---------------------------------------------------------------- Arayüz

        private void ArayuzuOlustur()
        {
            GridiOlustur();

            // Fill olan grid önce, üste yaslanan filtre çubuğu sonra eklenir
            Controls.Add(_grid);
            Controls.Add(FiltreCubuguOlustur());
            _yeniDugme.Visible = _yonetici;   // Yeni Araç yalnızca yöneticide

            // Kiralama başlatılınca/iptal edilince araç durumu (Kirada/Müsait) hemen yenilensin.
            // Form kapanınca abonelik kaldırılır; yoksa kapalı form bellekte kalır.
            FormBildirici.KiralamaDegisti += KiralamaDegisti;
            FormClosed += (s, e) => FormBildirici.KiralamaDegisti -= KiralamaDegisti;
        }

        // Başka sayfada (ör. Kategoriler) değişiklik olduysa bu sayfaya dönünce güncelle
        public void SayfaGosterildi()
        {
            KategorileriYukle();
            Aktif.RefreshData();
        }

        // Kiralama formundan gelen "değişti" duyurusu: araç durumları (Kirada/Müsait) yenilenir, seçim korunur
        private void KiralamaDegisti() => ListeyiYenile(_seciliId);

        private void GridiOlustur()
        {
            _grid = new GridControl { Dock = DockStyle.Fill };

            KartGoruntusunuOlustur();
            ListeGoruntusunuOlustur();

            // Açılışta fotoğraflı kartlar görünür; "Liste" seçilince tablo görünümüne geçilir
            _grid.ViewCollection.Add(_kartlar);
            _grid.ViewCollection.Add(_gorunum);
            _grid.MainView = _kartlar;
        }

        // Fotoğraflı araç kartları (TileView). Her kartın görünümü AracKartiSablonu'ndaki HTML/CSS şablonundan gelir.
        private void KartGoruntusunuOlustur()
        {
            _kartlar = new TileView(_grid);
            _kartlar.OptionsTiles.HighlightFocusedTileStyle = HighlightFocusedTileStyle.None;   // köşeli odak çerçevesi çizilmez; seçili kartı şablondaki altın çerçeve gösterir
            _kartlar.OptionsTiles.ItemSize = new Size(AracKartiSablonu.EnAzGenislik, AracKartiSablonu.KartYukseklik);
            _kartlar.OptionsTiles.IndentBetweenItems = AracKartiSablonu.Bosluk;
            _kartlar.OptionsTiles.Padding = new Padding(AracKartiSablonu.Bosluk, 6, AracKartiSablonu.Bosluk, 10);
            _kartlar.OptionsTiles.LayoutMode = TileViewLayoutMode.Default;
            // Kartlar pencere genişliğine göre satırlara sarılır, dikey kaydırılır; üstte boşluk kalmaz
            _kartlar.OptionsTiles.Orientation = Orientation.Vertical;
            _kartlar.OptionsTiles.ColumnCount = 0;
            _kartlar.OptionsTiles.RowCount = 0;
            _kartlar.OptionsTiles.HorizontalContentAlignment = HorzAlignment.Near;
            _kartlar.OptionsTiles.VerticalContentAlignment = VertAlignment.Top;
            _kartlar.OptionsTiles.ItemPadding = new Padding(0);
            _kartlar.Appearance.ItemNormal.BackColor = Color.Transparent;
            _kartlar.Appearance.ItemNormal.Options.UseBackColor = true;
            _kartlar.Appearance.ItemFocused.BackColor = Color.Transparent;
            _kartlar.Appearance.ItemFocused.Options.UseBackColor = true;
            _kartlar.Appearance.ItemSelected.BackColor = Color.Transparent;
            _kartlar.Appearance.ItemSelected.Options.UseBackColor = true;

            // Şablonda kullanılan alanlar sütun olarak tanımlanır
            foreach (string alan in new[]
            {
                nameof(AracGorunumu.Foto), nameof(AracGorunumu.Baslik), nameof(AracGorunumu.KategoriAdi),
                nameof(AracGorunumu.DurumMetni), nameof(AracGorunumu.YakitMetni), nameof(AracGorunumu.VitesMetni),
                nameof(AracGorunumu.KoltukMetni), nameof(AracGorunumu.BagajMetni), nameof(AracGorunumu.FiyatMetni), nameof(AracGorunumu.PoliceMetni)
            })
                _kartlar.Columns.AddField(alan);

            _kartlar.TileHtmlTemplate.Template = AracKartiSablonu.Html;
            _kartlar.TileHtmlTemplate.Styles = AracKartiSablonu.Css(AracKartiSablonu.EnAzGenislik);

            // Seçili kartın altın çerçevesini kartın kendisi çizer (CSS "secili"); TileView kendi çerçevesini çizmesin ki kaymasın
            foreach (var gorunum in new[] { _kartlar.Appearance.ItemNormal, _kartlar.Appearance.ItemFocused, _kartlar.Appearance.ItemSelected, _kartlar.Appearance.ItemHovered, _kartlar.Appearance.ItemPressed })
            {
                gorunum.BorderColor = Color.Transparent;
                gorunum.Options.UseBorderColor = true;
            }

            // Pencere boyutu değişince sütun sayısı (3-5) ve kart genişliği yeniden hesaplanır
            _grid.SizeChanged += (s, e) => KartGenisliginiAyarla();
            // Kart yüksekliği içeriğe göre ayarlanır; altta boşluk kalmaz ve seçili çerçeve kartla birebir çakışır
            _kartlar.OptionsHtmlTemplate.ItemAutoHeight = true;

            // Kartlardaki küçük simgeler (yakıt, vites, koltuk, bagaj); şablonda adlarıyla çağrılır
            var simgeler = new SvgImageCollection();
            simgeler.Add("yakit", Simgeler.Boya(Simgeler.Al("svgimages/icon%20builder/weather_lightning.svg")!, Tema.SolukYazi));
            simgeler.Add("vites", Simgeler.Boya(Simgeler.Al("svgimages/icon%20builder/actions_settings.svg")!, Tema.SolukYazi));
            simgeler.Add("koltuk", Simgeler.Boya(Simgeler.Al("svgimages/icon%20builder/actions_user.svg")!, Tema.SolukYazi));
            simgeler.Add("bagaj", Simgeler.Boya(Simgeler.Al("svgimages/icon%20builder/travel_suitcase.svg")!, Tema.SolukYazi));
            _kartlar.HtmlImages = simgeler;

            _kartlar.ItemCustomize += KartiOzellestir;
            _kartlar.HtmlElementMouseClick += KartTiklandi;
            _kartlar.FocusedRowChanged += (s, e) => SeciliyiHatirla(_kartlar);
        }

        private int _kartGenisligi;

        // Kullanılabilir genişliğe göre 1-6 sütun seçilir; kartlar bu genişliği eşit paylaşır, sağda boşluk kalmaz
        private void KartGenisliginiAyarla()
        {
            int bosluk = AracKartiSablonu.Bosluk;
            // Kart boyutları 96 DPI ölçüsüyle verilir; DevExpress ekran ölçeğine kendisi büyütür
            int kullanilabilir = Olcek.Mantiksal(_grid.ClientSize.Width - SystemInformation.VerticalScrollBarWidth) - 2 * bosluk;
            if (kullanilabilir <= 0) return;

            int sutun = Math.Clamp((kullanilabilir + bosluk) / (AracKartiSablonu.EnAzGenislik + bosluk), 1, 6);
            int genislik = (kullanilabilir - bosluk * (sutun - 1)) / sutun;
            if (genislik == _kartGenisligi) return;

            _kartGenisligi = genislik;
            _kartlar.OptionsTiles.ItemSize = new Size(genislik, AracKartiSablonu.KartYukseklik);
            _kartlar.TileHtmlTemplate.Styles = AracKartiSablonu.Css(genislik);
        }

        // Her kart çizilirken: durum rozetinin rengi ve (müsait değilse) Kirala düğmesinin pasifliği ayarlanır
        private void KartiOzellestir(object? sender, TileViewItemCustomizeEventArgs e)
        {
            if (_kartlar.GetRow(e.RowHandle) is not AracGorunumu satir)
                return;

            var kart = e.HtmlElement.FindElementById(AracKartiSablonu.KartId);
            if (kart != null)
                kart.ClassName = e.RowHandle == _kartlar.FocusedRowHandle ? "kart secili" : "kart";

            var rozet = e.HtmlElement.FindElementById(AracKartiSablonu.DurumRozetiId);
            if (rozet != null)
                rozet.ClassName = satir.Durum switch
                {
                    AracDurumu.Kirada => "rozet durum kirada",
                    AracDurumu.Bakimda => "rozet durum bakimda",
                    _ => "rozet durum"
                };

            // Poliçe rozeti: süresi dolmuş kırmızı, 30 gün içinde bitecek turuncu; geçerliyse hiç görünmez
            var police = e.HtmlElement.FindElementById(AracKartiSablonu.PoliceRozetiId);
            if (police != null)
                police.ClassName = satir.PoliceDurumu switch
                {
                    PoliceDurumu.SuresiDoldu => "rozet police",
                    PoliceDurumu.Yaklasiyor => "rozet police yaklasiyor",
                    _ => "rozet police gizli"
                };

            // Düzenle düğmesi yalnızca yöneticide görünür; yoksa Kirala kartın tüm genişliğini alır
            var duzenle = e.HtmlElement.FindElementById(AracKartiSablonu.DuzenleId);
            if (duzenle != null && !_yonetici)
                duzenle.ClassName = "dugme gizli";

            var kirala = e.HtmlElement.FindElementById(AracKartiSablonu.KiralaId);
            if (kirala != null)
                kirala.ClassName = "dugme altin" + (KiralanabilirMi(satir) ? "" : " pasif") + (_yonetici ? "" : " tam");
        }

        // Karttaki Düzenle / Kirala düğmelerine tıklama
        private void KartTiklandi(object? sender, TileViewHtmlElementMouseEventArgs e)
        {
            if (e.Row is not AracGorunumu satir)
                return;

            _kartlar.FocusedRowHandle = e.RowHandle;
            switch (e.ElementId)
            {
                case AracKartiSablonu.DuzenleId:
                    DuzenleIstendi(satir);
                    break;
                case AracKartiSablonu.KiralaId:
                    KiralaIsteginiGonder(satir);
                    break;
                default:
                    DetayIstendi?.Invoke(satir.Id);   // düğme dışında karta tıklanınca araç detayı açılır
                    break;
            }
        }

        // Bugün müsait araçların Id'leri; liste her yenilendiğinde servisteki ortak hesaptan alınır
        private HashSet<int> _musaitIdler = new();

        private bool KiralanabilirMi(AracGorunumu a) => _musaitIdler.Contains(a.Id);

        // Kirala: sadece müsait araçlar kiralanabilir; Kiralama ekranı bu araç seçili açılır
        private void KiralaIsteginiGonder(AracGorunumu satir)
        {
            if (!KiralanabilirMi(satir))
            {
                UyariGoster(satir.PoliceDurumu == PoliceDurumu.SuresiDoldu
                    ? $"{satir.Baslik} kiralanamaz: poliçe ya da muayene süresi dolmuş."
                    : $"{satir.Baslik} şu an müsait değil, kiralanamaz.");
                return;
            }

            DateTime baslangic = _tarihFiltresi?.Baslangic ?? DateTime.Today;
            DateTime bitis = _tarihFiltresi?.Bitis ?? DateTime.Today.AddDays(3);
            KiralaIstendi?.Invoke(satir.Id, baslangic, bitis);
        }

        // Düzenle: araç düzenleme penceresi açılır (silme de oradadır)
        private void DuzenleIstendi(AracGorunumu satir)
        {
            if (_yonetici)
                DuzenlemePenceresiniAc(satir.Id);
        }

        // Aktif görünümde odaklanan aracın Id'si hatırlanır (filtre ve yenilemede seçim korunur)
        private void SeciliyiHatirla(ColumnView gorunum)
        {
            if (gorunum == Aktif)
                _seciliId = (gorunum.GetFocusedRow() as AracGorunumu)?.Id;
        }

        // Liste görünümünde bir satıra çift tıklanınca
        private void ListeCiftTiklandi(object? sender, EventArgs e)
        {
            if (!_yonetici) return;   // düzenleme yetkisi yalnızca yöneticide
            var nokta = _gorunum.GridControl.PointToClient(Control.MousePosition);
            if (_gorunum.CalcHitInfo(nokta).InDataRow && _gorunum.GetFocusedRow() is AracGorunumu satir)
                DuzenlemePenceresiniAc(satir.Id);
        }

        // Liste görünümü: önceki tablo; kart yerine "Liste" seçilince kullanılır
        private void ListeGoruntusunuOlustur()
        {
            _gorunum = new GridView(_grid);

            // Salt okunur liste: düzenleme sağ paneldeki alanlardan yapılır
            GridYardimci.OkunurListeYap(_gorunum);
            _gorunum.OptionsFind.FindNullPrompt = "Araç ara...";

            SutunEkle("Id", "Id", gorunur: false);
            SutunEkle(nameof(AracGorunumu.Plaka), "Plaka", 100);
            SutunEkle(nameof(AracGorunumu.Marka), "Marka", 100);
            SutunEkle(nameof(AracGorunumu.Model), "Model", 110);
            SutunEkle(nameof(AracGorunumu.Yil), "Yıl", 60);
            SutunEkle(nameof(AracGorunumu.KategoriAdi), "Kategori", 110);
            var yakitSutunu = SutunEkle(nameof(AracGorunumu.YakitTipi), "Yakıt", 80);
            var vitesSutunu = SutunEkle(nameof(AracGorunumu.VitesTipi), "Vites", 80);
            var ucretSutunu = SutunEkle(nameof(AracGorunumu.GunlukUcret), "Günlük Ücret", 110);
            var kmSutunu = SutunEkle(nameof(AracGorunumu.Kilometre), "Km", 90);
            var durumSutunu = SutunEkle(nameof(AracGorunumu.Durum), "Durum", 90);

            ucretSutunu.DisplayFormat.FormatType = FormatType.Numeric;
            ucretSutunu.DisplayFormat.FormatString = "#,##0.00 ₺";
            kmSutunu.DisplayFormat.FormatType = FormatType.Numeric;
            kmSutunu.DisplayFormat.FormatString = "#,##0";

            // Enum sütunları Türkçe yazılarla görünsün
            yakitSutunu.ColumnEdit = EnumSutunAyari(YakitTipiDegerleri(), EnumYardimci.Metin);
            vitesSutunu.ColumnEdit = EnumSutunAyari(Enum.GetValues<VitesTipi>(), EnumYardimci.Metin);
            durumSutunu.ColumnEdit = EnumSutunAyari(Enum.GetValues<AracDurumu>(), EnumYardimci.Metin);

            // Satır seçilince bilgiler panele dolsun
            _gorunum.FocusedRowChanged += (s, e) => SeciliyiHatirla(_gorunum);
            // Satıra çift tıklayınca düzenleme penceresi açılır
            _gorunum.DoubleClick += ListeCiftTiklandi;
            // "Kirada" araçlar farklı renkte görünsün
            _gorunum.RowStyle += GorunumRowStyle;
        }

        private GridColumn SutunEkle(string alan, string baslik, int genislik = 80, bool gorunur = true)
        {
            GridColumn sutun = gorunur
                ? _gorunum.Columns.AddVisible(alan, baslik)
                : _gorunum.Columns.AddField(alan);
            sutun.Caption = baslik;
            if (gorunur) sutun.Width = genislik;
            return sutun;
        }

        private RepositoryItemImageComboBox EnumSutunAyari<T>(IEnumerable<T> degerler, Func<T, string> metin)
            where T : struct, Enum
        {
            var ayar = new RepositoryItemImageComboBox { TextEditStyle = TextEditStyles.DisableTextEditor };
            EnumYardimci.Doldur(ayar, degerler, metin);
            _grid.RepositoryItems.Add(ayar);
            return ayar;
        }

        private static IEnumerable<YakitTipi> YakitTipiDegerleri() => Enum.GetValues<YakitTipi>();

        // ---------------------------------------------------------------- Tarihe göre filtre (Ana Sayfa'daki Hızlı Kiralama)

        // Doluysa liste, bu tarih aralığında kiralanabilir araçlarla sınırlıdır
        private (DateTime Baslangic, DateTime Bitis, string? Kategori)? _tarihFiltresi;

        /// <summary>
        /// Listeyi, verilen tarihlerde kiralanabilen araçlarla (ve istenirse tek kategoriyle) sınırlar.
        /// Kural (bakımda olmayan, çakışan kiralaması olmayan) AracServisi'nde; burada sadece sonuç gösterilir.
        /// </summary>
        public void TariheGoreFiltrele(DateTime baslangic, DateTime bitis, string? kategoriAdi)
        {
            // Kategori, filtre çubuğundaki düğmeyle süzülür; böylece kullanıcı "Tümü"ne basıp diğerlerini de görebilir
            _tarihFiltresi = (baslangic, bitis, null);
            _seciliKategori = kategoriAdi;
            KategoriDugmeleriniKur(_kategoriServisi.Listele().Select(k => k.Ad));
            ListeyiYenile(null);
        }

        /// <summary>Kategoriler sayfasındaki "Araçları Gör": diğer süzgeçler temizlenir, yalnızca bu kategori gösterilir.</summary>
        public void KategoriyeGoreFiltrele(string kategoriAdi)
        {
            _tarihFiltresi = null;
            _seciliKategori = kategoriAdi;
            _aramaEdit.Text = string.Empty;
            _vitesFiltre.SelectedIndex = _yakitFiltre.SelectedIndex = 0;
            KategoriDugmeleriniKur(_kategoriServisi.Listele().Select(k => k.Ad));
            ListeyiYenile(null);
        }

        // Tarih filtresi varsa ona göre, yoksa tüm araçları getirir
        private List<Arac> AraclariGetir()
        {
            if (_tarihFiltresi is { } f)
                return _aracServisi.MusaitAraclariListele(f.Baslangic, f.Bitis, f.Kategori);
            return _aracServisi.Listele();
        }

        // ---------------------------------------------------------------- Veri yükleme

        private void KategorileriYukle()
        {
            try
            {
                KategoriDugmeleriniKur(_kategoriServisi.Listele().Select(k => k.Ad));
            }
            catch (Exception ex)
            {
                HataGoster("Kategoriler yüklenirken bir hata oluştu:\n" + ex.Message);
            }
        }

        // Araçları servisten alıp ekran modeline çevirerek her iki görünüme (kart + liste) verir
        private void VeriyiGoster()
        {
            _musaitIdler = _aracServisi.MusaitAraclariListele().Select(a => a.Id).ToHashSet();
            _tumAraclar = AraclariGetir().Select(a => new AracGorunumu(a)).ToList();
            KategoriSayilariniYaz();
            TarihBandiniGuncelle();
            FiltreUygula();   // filtre çubuğundaki seçimlere göre süzülür ve görünümlere verilir
        }

        /// <summary>Listeyi servisten yeniden çeker; verilen Id'li aracı seçer (null ise seçimi kaldırır).</summary>
        private void ListeyiYenile(int? odaklanacakId)
        {
            try
            {
                _seciliId = odaklanacakId;   // FiltreUygula seçimi buradan geri bulur
                VeriyiGoster();
            }
            catch (Exception ex)
            {
                HataGoster("Araçlar yüklenirken bir hata oluştu:\n" + ex.Message);
            }
        }

        // ---------------------------------------------------------------- Ekleme / düzenleme penceresi

        // Yeni Araç (aracId = null) ya da Düzenle: modal pencere açılır; değişiklik olduysa liste yenilenir
        private void DuzenlemePenceresiniAc(int? aracId)
        {
            try
            {
                using var pencere = new AracDuzenleFormu(aracId);
                pencere.ShowDialog(this);

                if (pencere.Degisti)
                    ListeyiYenile(pencere.KayitliId);
            }
            catch (Exception ex)
            {
                HataGoster("Araç penceresi açılırken bir hata oluştu:\n" + ex.Message);
            }
        }

        private void YeniKayit() => DuzenlemePenceresiniAc(null);

        // ---------------------------------------------------------------- Görünüm

        // Kirada olan araçlar (liste görünümünde) altın tonunda boyanır
        private void GorunumRowStyle(object? sender, RowStyleEventArgs e)
        {
            if (e.RowHandle < 0) return;

            if (_gorunum.GetRow(e.RowHandle) is AracGorunumu { Durum: AracDurumu.Kirada })
            {
                e.Appearance.BackColor = Tema.KiradaZemin;
                e.Appearance.ForeColor = Tema.KiradaYazi;
                e.HighPriority = true;
            }
        }

        // ---------------------------------------------------------------- Mesajlar

        private static void UyariGoster(string mesaj) =>
            XtraMessageBox.Show(mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        private static void HataGoster(string mesaj) =>
            XtraMessageBox.Show(mesaj, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
