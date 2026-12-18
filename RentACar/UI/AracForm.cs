using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Tile;
using DevExpress.Utils.Svg;
using DevExpress.XtraLayout;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Araç listesi (GridControl) ve düzenleme paneli (LayoutControl).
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
        private TileView _kartlar = null!;    // fotoğraflı kart görünümü

        // Düzenleme paneli
        private LayoutControl _panel = null!;
        private TextEdit _plakaEdit = null!;
        private TextEdit _markaEdit = null!;
        private TextEdit _modelEdit = null!;
        private SpinEdit _yilEdit = null!;
        private LookUpEdit _kategoriEdit = null!;
        private ImageComboBoxEdit _yakitEdit = null!;
        private ImageComboBoxEdit _vitesEdit = null!;
        private ImageComboBoxEdit _durumEdit = null!;
        private SpinEdit _ucretEdit = null!;
        private SpinEdit _kmEdit = null!;
        private SimpleButton _yeniDugme = null!;
        private SimpleButton _kaydetDugme = null!;
        private SimpleButton _silDugme = null!;
        private SimpleButton _temizleDugme = null!;
        private LayoutControlItem _uyariOgesi = null!;

        // Listeden seçili aracın Id'si; null ise "yeni kayıt" modundayız
        private int? _seciliId;

        /// <summary>Karttaki "Kirala"ya basılınca tetiklenir: araç Id, alış ve iade tarihi.</summary>
        public event Action<int, DateTime, DateTime>? KiralaIstendi;

        // Şu an ekranda olan görünüm (kart ya da liste)
        private ColumnView Aktif => (ColumnView)_grid.MainView;

        public AracForm()
        {
            Text = "Araçlar";
            Size = new Size(1280, 720);

            ArayuzuOlustur();
            KategorileriYukle();
            ListeyiYenile(null);
        }

        // ---------------------------------------------------------------- Arayüz

        private void ArayuzuOlustur()
        {
            GridiOlustur();
            PaneliOlustur();

            // Fill olan grid önce, sağa yaslı panel sonra eklenir
            Controls.Add(_grid);
            Controls.Add(_panel);
            Controls.Add(FiltreCubuguOlustur());   // en üstte, tüm genişlikte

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

        // Kiralama formundan gelen "değişti" duyurusu
        private void KiralamaDegisti()
        {
            if (_seciliId != null)
            {
                // Seçili araç korunur; paneldeki kilit (kirada ise düzenlenemez) de güncellenir
                ListeyiYenile(_seciliId);
                return;
            }

            // Yeni kayıt modunda panelde yazılanlar silinmesin: sadece liste yenilenir
            try
            {
                VeriyiGoster();
                
                Aktif.FocusedRowHandle = GridControl.InvalidRowHandle;
            }
            catch (Exception ex)
            {
                HataGoster("Araçlar yenilenirken bir hata oluştu:\n" + ex.Message);
            }
        }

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
            _kartlar.OptionsTiles.ItemSize = new Size(AracKartiSablonu.KartGenislik, AracKartiSablonu.KartYukseklik);
            _kartlar.OptionsTiles.IndentBetweenItems = 6;
            _kartlar.OptionsTiles.Padding = new Padding(14);
            _kartlar.OptionsTiles.LayoutMode = TileViewLayoutMode.Default;
            _kartlar.OptionsTiles.HorizontalContentAlignment = HorzAlignment.Center;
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
                nameof(AracGorunumu.KoltukMetni), nameof(AracGorunumu.BagajMetni), nameof(AracGorunumu.FiyatMetni)
            })
                _kartlar.Columns.AddField(alan);

            _kartlar.TileHtmlTemplate.Template = AracKartiSablonu.Html;
            _kartlar.TileHtmlTemplate.Styles = AracKartiSablonu.Css;
            _kartlar.OptionsHtmlTemplate.ItemAutoHeight = false;

            // Kartlardaki küçük simgeler (yakıt, vites, koltuk, bagaj); şablonda adlarıyla çağrılır
            var simgeler = new SvgImageCollection();
            simgeler.Add("yakit", Simgeler.Boya(Simgeler.Al("svgimages/icon%20builder/weather_lightning.svg")!, Tema.SolukYazi));
            simgeler.Add("vites", Simgeler.Boya(Simgeler.Al("svgimages/icon%20builder/actions_settings.svg")!, Tema.SolukYazi));
            simgeler.Add("koltuk", Simgeler.Boya(Simgeler.Al("svgimages/icon%20builder/actions_user.svg")!, Tema.SolukYazi));
            simgeler.Add("bagaj", Simgeler.Boya(Simgeler.Al("svgimages/icon%20builder/travel_suitcase.svg")!, Tema.SolukYazi));
            _kartlar.HtmlImages = simgeler;

            _kartlar.ItemCustomize += KartiOzellestir;
            _kartlar.HtmlElementMouseClick += KartTiklandi;
            _kartlar.FocusedRowChanged += (s, e) => SeciliSatiriPaneleDoldur();
        }

        // Her kart çizilirken: durum rozetinin rengi ve (müsait değilse) Kirala düğmesinin pasifliği ayarlanır
        private void KartiOzellestir(object? sender, TileViewItemCustomizeEventArgs e)
        {
            if (_kartlar.GetRow(e.RowHandle) is not AracGorunumu satir)
                return;

            var rozet = e.HtmlElement.FindElementById(AracKartiSablonu.DurumRozetiId);
            if (rozet != null)
                rozet.ClassName = satir.Durum switch
                {
                    AracDurumu.Kirada => "rozet durum kirada",
                    AracDurumu.Bakimda => "rozet durum bakimda",
                    _ => "rozet durum"
                };

            var kirala = e.HtmlElement.FindElementById(AracKartiSablonu.KiralaId);
            if (kirala != null)
                kirala.ClassName = satir.Durum == AracDurumu.Musait ? "dugme altin" : "dugme altin pasif";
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
            }
        }

        // Kirala: sadece müsait araçlar kiralanabilir; Kiralama ekranı bu araç seçili açılır
        private void KiralaIsteginiGonder(AracGorunumu satir)
        {
            if (satir.Durum != AracDurumu.Musait)
            {
                UyariGoster($"{satir.Baslik} şu an müsait değil, kiralanamaz.");
                return;
            }

            DateTime baslangic = _tarihFiltresi?.Baslangic ?? DateTime.Today;
            DateTime bitis = _tarihFiltresi?.Bitis ?? DateTime.Today.AddDays(3);
            KiralaIstendi?.Invoke(satir.Id, baslangic, bitis);
        }

        // Düzenle: araç seçilir ve sağdaki düzenleme paneli ilk alana odaklanır
        private void DuzenleIstendi(AracGorunumu satir)
        {
            SeciliSatiriPaneleDoldur();
            _plakaEdit.Focus();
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
            _gorunum.FocusedRowChanged += (s, e) => SeciliSatiriPaneleDoldur();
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

        private void PaneliOlustur()
        {
            _panel = new LayoutControl { Dock = DockStyle.Right, Width = 340 };

            _plakaEdit = new TextEdit();
            _plakaEdit.Properties.MaxLength = 15;
            _markaEdit = new TextEdit();
            _modelEdit = new TextEdit();

            _yilEdit = SayiEditoru(1990, DateTime.Now.Year + 1, ondalikli: false);
            _kategoriEdit = new LookUpEdit();
            _kategoriEdit.Properties.NullText = "Kategori seçin...";
            _kategoriEdit.Properties.DisplayMember = "Ad";
            _kategoriEdit.Properties.ValueMember = "Id";
            _kategoriEdit.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Kategori"));
            _kategoriEdit.Properties.ShowHeader = false;
            _kategoriEdit.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;

            _yakitEdit = EnumEditoru(YakitTipiDegerleri(), EnumYardimci.Metin);
            _vitesEdit = EnumEditoru(Enum.GetValues<VitesTipi>(), EnumYardimci.Metin);
            // Durum listesinde "Kirada" yoktur: araç sadece kiralama başlatılınca kirada olur
            _durumEdit = EnumEditoru(new[] { AracDurumu.Musait, AracDurumu.Bakimda }, EnumYardimci.Metin);

            _ucretEdit = SayiEditoru(0, 1_000_000, ondalikli: true);
            _ucretEdit.Properties.Increment = 50;
            _ucretEdit.Properties.DisplayFormat.FormatType = FormatType.Numeric;
            _ucretEdit.Properties.DisplayFormat.FormatString = "#,##0.00";
            _ucretEdit.Properties.EditMask = "n2";
            _kmEdit = SayiEditoru(0, 3_000_000, ondalikli: false);
            _kmEdit.Properties.Increment = 1000;

            _panel.BeginUpdate();
            try
            {
                _panel.AddItem("Plaka", _plakaEdit);
                _panel.AddItem("Marka", _markaEdit);
                _panel.AddItem("Model", _modelEdit);
                _panel.AddItem("Yıl", _yilEdit);
                _panel.AddItem("Kategori", _kategoriEdit);
                _panel.AddItem("Yakıt", _yakitEdit);
                _panel.AddItem("Vites", _vitesEdit);
                _panel.AddItem("Durum", _durumEdit);
                _panel.AddItem("Günlük Ücret (₺)", _ucretEdit);
                _panel.AddItem("Kilometre", _kmEdit);

                // Kiradaki araç için bilgi yazısı (sadece o durumda görünür)
                var uyari = new LabelControl
                {
                    Text = "Bu araç şu an kirada. Teslim alınana kadar düzenlenemez ve silinemez.",
                    Appearance = { ForeColor = Tema.Uyari },
                    AutoSizeMode = LabelAutoSizeMode.Vertical
                };
                _uyariOgesi = _panel.AddItem(string.Empty, uyari);
                _uyariOgesi.TextVisible = false;
                _uyariOgesi.Visibility = DevExpress.XtraLayout.Utils.LayoutVisibility.Never;

                // Düğmeler: 2x2 düzen
                _yeniDugme = Dugme("Yeni", Simgeler.Yeni, YeniKayit);
                _kaydetDugme = Dugme("Kaydet", Simgeler.Kaydet, Kaydet);
                _silDugme = Dugme("Sil", Simgeler.Sil, Sil);
                _temizleDugme = Dugme("Temizle", Simgeler.Temizle, Temizle);
                FormYardimci.DugmeyiOneCikar(_kaydetDugme);

                var yeniOge = _panel.AddItem(string.Empty, _yeniDugme);
                var kaydetOge = _panel.AddItem(string.Empty, _kaydetDugme);
                var silOge = _panel.AddItem(string.Empty, _silDugme);
                var temizleOge = _panel.AddItem(string.Empty, _temizleDugme);
                foreach (var oge in new[] { yeniOge, kaydetOge, silOge, temizleOge })
                    oge.TextVisible = false;
            }
            finally
            {
                _panel.EndUpdate();
            }
        }

        private static SpinEdit SayiEditoru(decimal en_az, decimal en_cok, bool ondalikli)
        {
            var edit = new SpinEdit();
            edit.Properties.MinValue = en_az;
            edit.Properties.MaxValue = en_cok;
            edit.Properties.IsFloatValue = ondalikli;
            if (!ondalikli) edit.Properties.EditMask = "n0";
            return edit;
        }

        private static ImageComboBoxEdit EnumEditoru<T>(IEnumerable<T> degerler, Func<T, string> metin)
            where T : struct, Enum
        {
            var edit = new ImageComboBoxEdit();
            edit.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;   // sadece listeden seçilir
            EnumYardimci.Doldur(edit.Properties, degerler, metin);
            return edit;
        }

        private static SimpleButton Dugme(string yazi, string simge, Action tiklandiginda)
        {
            var dugme = new SimpleButton { Text = yazi };
            dugme.ImageOptions.SvgImage = Simgeler.Al(simge);
            dugme.ImageOptions.SvgImageSize = new Size(20, 20);
            dugme.Click += (s, e) => tiklandiginda();
            return dugme;
        }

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
                object? secili = _kategoriEdit.EditValue;
                var kategoriler = _kategoriServisi.Listele();
                _kategoriEdit.Properties.DataSource = kategoriler;
                KategoriDugmeleriniKur(kategoriler.Select(k => k.Ad));
                _kategoriEdit.EditValue = secili;   // kullanıcının seçimi korunur
            }
            catch (Exception ex)
            {
                HataGoster("Kategoriler yüklenirken bir hata oluştu:\n" + ex.Message);
            }
        }

        // Araçları servisten alıp ekran modeline çevirerek her iki görünüme (kart + liste) verir
        private void VeriyiGoster()
        {
            _tumAraclar = AraclariGetir().Select(a => new AracGorunumu(a)).ToList();
            TarihBandiniGuncelle();
            FiltreUygula();   // filtre çubuğundaki seçimlere göre süzülür ve görünümlere verilir
        }

        /// <summary>Listeyi servisten yeniden çeker; verilen Id'li satırı seçer (null ise yeni kayıt moduna geçer).</summary>
        private void ListeyiYenile(int? odaklanacakId)
        {
            try
            {
                VeriyiGoster();
                
            }
            catch (Exception ex)
            {
                HataGoster("Araçlar yüklenirken bir hata oluştu:\n" + ex.Message);
                return;
            }

            if (odaklanacakId != null)
            {
                int satir = Aktif.LocateByValue("Id", odaklanacakId.Value);
                if (satir != GridControl.InvalidRowHandle)
                {
                    Aktif.FocusedRowHandle = satir;
                    SeciliSatiriPaneleDoldur();
                    return;
                }
            }

            Aktif.FocusedRowHandle = GridControl.InvalidRowHandle;
            PaneliBosalt();
        }

        // ---------------------------------------------------------------- Panel işlemleri

        private void SeciliSatiriPaneleDoldur()
        {
            if (Aktif.GetFocusedRow() is not AracGorunumu { Arac: var arac })
                return;

            _seciliId = arac.Id;
            _plakaEdit.Text = arac.Plaka;
            _markaEdit.Text = arac.Marka;
            _modelEdit.Text = arac.Model;
            _yilEdit.Value = arac.Yil;
            _kategoriEdit.EditValue = arac.KategoriId;
            _yakitEdit.EditValue = arac.YakitTipi;
            _vitesEdit.EditValue = arac.VitesTipi;
            _ucretEdit.Value = arac.GunlukUcret;
            _kmEdit.Value = arac.Kilometre;

            bool kirada = arac.Durum == AracDurumu.Kirada;
            if (kirada)
            {
                // Kirada sadece bilgi olarak gösterilir, seçilemez
                EnumYardimci.Doldur(_durumEdit.Properties, Enum.GetValues<AracDurumu>(), EnumYardimci.Metin);
            }
            else
            {
                EnumYardimci.Doldur(_durumEdit.Properties, new[] { AracDurumu.Musait, AracDurumu.Bakimda }, EnumYardimci.Metin);
            }
            _durumEdit.EditValue = arac.Durum;

            DuzenlemeKilidiniAyarla(kirada);
        }

        // Kiradaki araçta düzenleme ve silme kapatılır
        private void DuzenlemeKilidiniAyarla(bool kirada)
        {
            _kaydetDugme.Enabled = !kirada;
            _silDugme.Enabled = !kirada;
            _durumEdit.Properties.ReadOnly = kirada;
            _uyariOgesi.Visibility = kirada
                ? DevExpress.XtraLayout.Utils.LayoutVisibility.Always
                : DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
        }

        /// <summary>Paneldeki alanları yeni kayıt için varsayılan değerlere getirir.</summary>
        private void PaneliBosalt()
        {
            _seciliId = null;
            _plakaEdit.Text = string.Empty;
            _markaEdit.Text = string.Empty;
            _modelEdit.Text = string.Empty;
            _yilEdit.Value = DateTime.Now.Year;
            _kategoriEdit.EditValue = null;
            _yakitEdit.EditValue = YakitTipi.Benzin;
            _vitesEdit.EditValue = VitesTipi.Manuel;
            _ucretEdit.Value = 0;
            _kmEdit.Value = 0;

            EnumYardimci.Doldur(_durumEdit.Properties, new[] { AracDurumu.Musait, AracDurumu.Bakimda }, EnumYardimci.Metin);
            _durumEdit.EditValue = AracDurumu.Musait;
            DuzenlemeKilidiniAyarla(false);
        }

        private void YeniKayit()
        {
            Aktif.FocusedRowHandle = GridControl.InvalidRowHandle;
            PaneliBosalt();
            _plakaEdit.Focus();
        }

        // Temizle: paneli boşaltır ve listedeki arama/filtreleri de sıfırlar
        private void Temizle()
        {
            _gorunum.ClearColumnsFilter();
            _gorunum.FindFilterText = string.Empty;
            // Filtre çubuğu ve tarih filtresi de sıfırlanır; tüm araçlar listelenir
            _tarihFiltresi = null;
            FiltreleriSifirla();
            KategorileriYukle();   // kategori düğmeleri "Tümü" seçili olarak yeniden kurulur
            ListeyiYenile(null);
            YeniKayit();
        }

        // ---------------------------------------------------------------- Kaydet / Sil

        /// <summary>
        /// Paneldeki değerlerden yeni bir Arac nesnesi oluşturur.
        /// Entity'nin property set blokları doğrulama yapar; hatalıysa ArgumentException fırlatır.
        /// Veritabanındaki gerçek nesneye dokunmadan önce doğrulamak için geçici nesne kullanılır.
        /// </summary>
        private Arac PaneldenAracOlustur()
        {
            return new Arac
            {
                Plaka = _plakaEdit.Text,
                Marka = _markaEdit.Text,
                Model = _modelEdit.Text,
                Yil = Convert.ToInt32(_yilEdit.Value),
                KategoriId = _kategoriEdit.EditValue is int id ? id : 0,
                YakitTipi = (YakitTipi)_yakitEdit.EditValue,
                VitesTipi = (VitesTipi)_vitesEdit.EditValue,
                GunlukUcret = _ucretEdit.Value,
                Kilometre = Convert.ToInt32(_kmEdit.Value),
                Durum = (AracDurumu)_durumEdit.EditValue
            };
        }

        private void Kaydet()
        {
            try
            {
                Arac girilen = PaneldenAracOlustur();   // alanlar burada doğrulanır
                int kayitliId;

                if (_seciliId == null)
                {
                    _aracServisi.Ekle(girilen);
                    kayitliId = girilen.Id;
                }
                else
                {
                    Arac mevcut = _aracServisi.Getir(_seciliId.Value)
                        ?? throw new IsKuraliException("Araç bulunamadı. Liste yenilenecek.");

                    // Doğrulanmış değerler mevcut kayda aktarılır
                    mevcut.Plaka = girilen.Plaka;
                    mevcut.Marka = girilen.Marka;
                    mevcut.Model = girilen.Model;
                    mevcut.Yil = girilen.Yil;
                    mevcut.KategoriId = girilen.KategoriId;
                    mevcut.YakitTipi = girilen.YakitTipi;
                    mevcut.VitesTipi = girilen.VitesTipi;
                    mevcut.GunlukUcret = girilen.GunlukUcret;
                    mevcut.Kilometre = girilen.Kilometre;
                    mevcut.Durum = girilen.Durum;

                    _aracServisi.Guncelle(mevcut);
                    kayitliId = mevcut.Id;
                }

                ListeyiYenile(kayitliId);
                XtraMessageBox.Show("Araç kaydedildi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (IsKuraliException ex)
            {
                // İş kuralı ihlali (ör. aynı plaka var)
                UyariGoster(ex.Message);
                ListeyiYenile(_seciliId);   // geri alınan kaydı listede doğru göster
            }
            catch (ArgumentException ex)
            {
                // Entity doğrulaması (ör. boş plaka, negatif ücret)
                UyariGoster(ex.Message);
            }
            catch (Exception ex)
            {
                HataGoster("Araç kaydedilirken beklenmeyen bir hata oluştu:\n" + ex.Message);
            }
        }

        private void Sil()
        {
            if (_seciliId == null)
            {
                UyariGoster("Silmek için listeden bir araç seçin.");
                return;
            }

            var onay = XtraMessageBox.Show(
                "Seçili araç silinecek. Emin misiniz?", "Silme Onayı",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (onay != DialogResult.Yes)
                return;

            try
            {
                _aracServisi.Sil(_seciliId.Value);
                ListeyiYenile(null);
            }
            catch (IsKuraliException ex)
            {
                UyariGoster(ex.Message);
            }
            catch (ArgumentException ex)
            {
                UyariGoster(ex.Message);
            }
            catch (Exception ex)
            {
                HataGoster("Araç silinirken beklenmeyen bir hata oluştu:\n" + ex.Message);
            }
        }

        // ---------------------------------------------------------------- Görünüm

        // Kirada olan araçlar altın tonunda boyanır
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
