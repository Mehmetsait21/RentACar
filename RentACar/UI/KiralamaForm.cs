using System.Collections;
using System.Drawing;
using System.Globalization;
using DevExpress.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using RentACar.Business;
using RentACar.Business.FiyatHesaplama;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Kiralama listesi (GridControl) ve "Yeni Kiralama" paneli (LayoutControl).
    /// Bu form veritabanına doğrudan erişmez; sadece Business servislerini kullanır.
    /// </summary>
    public class KiralamaForm : XtraForm
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        // Servisler: tüm iş kuralları ve veri işlemleri burada yapılır
        private readonly KiralamaServisi _kiralamaServisi = new();
        private readonly MusteriServisi _musteriServisi = new();
        private readonly AracServisi _aracServisi = new();
        private readonly OdemeServisi _odemeServisi = new();

        // Liste
        private GridControl _grid = null!;
        private GridView _gorunum = null!;

        // Panel
        private LayoutControl _panel = null!;
        private SearchLookUpEdit _musteriEdit = null!;
        private SearchLookUpEdit _aracEdit = null!;
        private DateEdit _baslangicEdit = null!;
        private DateEdit _bitisEdit = null!;
        private LabelControl _ozetYazisi = null!;
        private SimpleButton _baslatDugme = null!;
        private SimpleButton _iptalDugme = null!;

        // Teslim alma alanları ("Listeden Seçilen Kiralama" bölümü)
        private DateEdit _teslimTarihEdit = null!;
        private SpinEdit _kilometreEdit = null!;
        private LabelControl _teslimOzet = null!;
        private SimpleButton _teslimDugme = null!;
        private int? _teslimKiralamaId;   // alanların şu an hangi kiralama için doldurulduğu

        // Ödeme alanları
        private LabelControl _tutarOzet = null!;
        private SpinEdit _odemeTutarEdit = null!;
        private ImageComboBoxEdit _odemeTipiEdit = null!;
        private SimpleButton _odemeDugme = null!;
        private GridControl _odemeGrid = null!;
        private GridView _odemeGorunum = null!;
        private int? _odemeKiralamaId;    // ödeme alanları hangi kiralama için doldurulmuş

        // Panel grupları: kiralama seçilince üstteki gruplar daralır, ödeme/teslim bölümü görünür
        private LayoutControlGroup _yeniGrup = null!, _ozetGrup = null!, _secimGrup = null!, _odemeGrubu = null!, _teslimGrubu = null!;
        private LayoutControlItem _ipucuOgesi = null!, _iptalOgesi = null!;
        private LabelControl _ipucuYazisi = null!;
        private bool? _oncekiSecili;

        // Araç seçim listesindeki satır: plaka + marka model tek yazıda görünür
        private sealed record AracSecenegi(int Id, string Gosterim, string Kategori, decimal GunlukUcret);

        public KiralamaForm()
        {
            Text = "Kiralamalar";
            Size = new Size(1280, 720);

            ArayuzuOlustur();
            SecimListeleriniYukle();
            ListeyiYenile();
            OzetiGuncelle();
        }

        // ---------------------------------------------------------------- Arayüz

        private void ArayuzuOlustur()
        {
            GridiOlustur();
            PaneliOlustur();

            // Fill olan grid önce, sağa yaslı panel sonra eklenir
            Controls.Add(_grid);
            Controls.Add(_panel);

            // Başka formda (Müşteriler, Araçlar) değişiklik olduysa bu forma dönünce güncelle
            Activated += (s, e) =>
            {
                SecimListeleriniYukle();
                ListeyiYenile();
                OzetiGuncelle();
            };
        }

        private void GridiOlustur()
        {
            _grid = new GridControl { Dock = DockStyle.Fill };
            _gorunum = new GridView(_grid);
            _grid.MainView = _gorunum;
            _grid.ViewCollection.Add(_gorunum);

            // Salt okunur liste: işlemler sağ paneldeki düğmelerden yapılır
            GridYardimci.OkunurListeYap(_gorunum);
            _gorunum.OptionsFind.FindNullPrompt = "Kiralama ara...";

            FormYardimci.SutunEkle(_gorunum, "Id", "Id", gorunur: false);
            FormYardimci.SutunEkle(_gorunum, "Musteri.AdSoyad", "Müşteri", 160);

            // Araç sütunu: Kiralama'da hazır bir metin alanı olmadığı için hesaplanan (unbound) sütun
            var aracSutunu = FormYardimci.SutunEkle(_gorunum, "AracBilgisi", "Araç", 220);
            aracSutunu.UnboundType = UnboundColumnType.String;
            _gorunum.CustomUnboundColumnData += AracSutunuVerisi;

            var baslangicSutunu = FormYardimci.SutunEkle(_gorunum, "BaslangicTarihi", "Başlangıç", 100);
            var bitisSutunu = FormYardimci.SutunEkle(_gorunum, "BitisTarihi", "Bitiş", 100);
            FormYardimci.SutunEkle(_gorunum, "GunSayisi", "Gün", 50);
            var ucretSutunu = FormYardimci.SutunEkle(_gorunum, "ToplamUcret", "Toplam Ücret", 120);
            var odenenSutunu = FormYardimci.SutunEkle(_gorunum, "OdenenTutar", "Ödenen", 110);
            var borcSutunu = FormYardimci.SutunEkle(_gorunum, "KalanBorc", "Kalan Borç", 110);
            var durumSutunu = FormYardimci.SutunEkle(_gorunum, "Durum", "Durum", 100);

            foreach (var tarih in new[] { baslangicSutunu, bitisSutunu })
            {
                tarih.DisplayFormat.FormatType = FormatType.DateTime;
                tarih.DisplayFormat.FormatString = "dd.MM.yyyy";
            }
            foreach (var para in new[] { ucretSutunu, odenenSutunu, borcSutunu })
            {
                para.DisplayFormat.FormatType = FormatType.Numeric;
                para.DisplayFormat.FormatString = "#,##0.00 ₺";
            }

            // Durum Türkçe yazıyla görünsün
            var durumAyari = new DevExpress.XtraEditors.Repository.RepositoryItemImageComboBox
            {
                TextEditStyle = TextEditStyles.DisableTextEditor
            };
            foreach (var durum in Enum.GetValues<KiralamaDurumu>())
                durumAyari.Items.Add(new ImageComboBoxItem(EnumYardimci.Metin(durum), durum, -1));
            _grid.RepositoryItems.Add(durumAyari);
            durumSutunu.ColumnEdit = durumAyari;

            // Seçili satıra göre "İptal Et" düğmesi açılıp kapanır
            _gorunum.FocusedRowChanged += (s, e) => SecimPaneliniGuncelle();
            // Aktif kiralamalar vurgulu renkte görünsün
            _gorunum.RowStyle += GorunumRowStyle;
            // Borcu olan satırlarda "Kalan Borç" hücresi kırmızı görünsün
            _gorunum.RowCellStyle += BorcHucresiStili;
        }

        private void BorcHucresiStili(object? sender, RowCellStyleEventArgs e)
        {
            if (e.RowHandle < 0 || e.Column.FieldName != "KalanBorc") return;

            if (_gorunum.GetRow(e.RowHandle) is Kiralama { KalanBorc: > 0 })
            {
                e.Appearance.ForeColor = Color.Red;
                e.Appearance.Font = new Font(e.Appearance.Font, FontStyle.Bold);
            }
        }

        // Seçili kiralamanın ödemelerini gösteren küçük, salt okunur liste
        private void OdemeGridiniOlustur()
        {
            _odemeGrid = new GridControl();
            _odemeGorunum = new GridView(_odemeGrid);
            _odemeGrid.MainView = _odemeGorunum;
            _odemeGrid.ViewCollection.Add(_odemeGorunum);

            _odemeGorunum.OptionsBehavior.AutoPopulateColumns = false;
            _odemeGorunum.OptionsBehavior.ReadOnly = true;
            _odemeGorunum.OptionsBehavior.Editable = false;
            _odemeGorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
            _odemeGorunum.OptionsView.ShowGroupPanel = false;
            _odemeGorunum.OptionsView.ColumnAutoWidth = true;
            _odemeGorunum.OptionsDetail.EnableMasterViewMode = false;

            var tarihSutunu = FormYardimci.SutunEkle(_odemeGorunum, "OdemeTarihi", "Tarih", 110);
            tarihSutunu.DisplayFormat.FormatType = FormatType.DateTime;
            tarihSutunu.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
            var tutarSutunu = FormYardimci.SutunEkle(_odemeGorunum, "Tutar", "Tutar", 90);
            tutarSutunu.DisplayFormat.FormatType = FormatType.Numeric;
            tutarSutunu.DisplayFormat.FormatString = "#,##0.00 ₺";
            FormYardimci.SutunEkle(_odemeGorunum, "OdemeTipi", "Tip", 60);
        }

        private void AracSutunuVerisi(object? sender, CustomColumnDataEventArgs e)
        {
            if (!e.IsGetData || e.Column.FieldName != "AracBilgisi") return;

            if (_grid.DataSource is IList liste && e.ListSourceRowIndex >= 0 && e.ListSourceRowIndex < liste.Count
                && liste[e.ListSourceRowIndex] is Kiralama k)
            {
                e.Value = k.Arac.ToString();   // "34 ABC 123 - Marka Model"
            }
        }

        private void PaneliOlustur()
        {
            _panel = new LayoutControl { Dock = DockStyle.Right, Width = 380 };

            // Müşteri: yazarak arama yapılabilir
            _musteriEdit = new SearchLookUpEdit();
            _musteriEdit.Properties.NullText = "Müşteri arayın...";
            _musteriEdit.Properties.DisplayMember = "AdSoyad";
            _musteriEdit.Properties.ValueMember = "Id";
            _musteriEdit.Properties.PopupFormSize = new Size(420, 300);
            _musteriEdit.Properties.View.OptionsView.ShowAutoFilterRow = true;
            _musteriEdit.Properties.View.Columns.AddVisible("AdSoyad", "Ad Soyad");
            _musteriEdit.Properties.View.Columns.AddVisible("TCKimlikNo", "TC Kimlik No");
            _musteriEdit.Properties.View.Columns.AddVisible("Telefon", "Telefon");

            // Araç: sadece MÜSAİT araçlar listelenir
            _aracEdit = new SearchLookUpEdit();
            _aracEdit.Properties.NullText = "Müsait araç arayın...";
            _aracEdit.Properties.DisplayMember = "Gosterim";
            _aracEdit.Properties.ValueMember = "Id";
            _aracEdit.Properties.PopupFormSize = new Size(480, 300);
            _aracEdit.Properties.View.OptionsView.ShowAutoFilterRow = true;
            _aracEdit.Properties.View.Columns.AddVisible("Gosterim", "Araç");
            _aracEdit.Properties.View.Columns.AddVisible("Kategori", "Kategori");
            var ucretSutunu = _aracEdit.Properties.View.Columns.AddVisible("GunlukUcret", "Günlük Ücret");
            ucretSutunu.DisplayFormat.FormatType = FormatType.Numeric;
            ucretSutunu.DisplayFormat.FormatString = "#,##0.00 ₺";

            _baslangicEdit = TarihEditoru(DateTime.Today);
            _bitisEdit = TarihEditoru(DateTime.Today.AddDays(1));

            // Araç veya tarih değişince fiyat özeti canlı güncellenir
            _musteriEdit.EditValueChanged += (s, e) => OzetiGuncelle();
            _aracEdit.EditValueChanged += (s, e) => OzetiGuncelle();
            _baslangicEdit.EditValueChanged += BaslangicDegisti;
            _bitisEdit.EditValueChanged += (s, e) => OzetiGuncelle();

            _ozetYazisi = new LabelControl
            {
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,   // genişliği panel belirler, yazı sığmazsa kesilmez
                Appearance = { TextOptions = { WordWrap = WordWrap.Wrap } }
            };

            _baslatDugme = FormYardimci.Dugme("Kiralamayı Başlat", Simgeler.Baslat, KiralamaBaslat);
            FormYardimci.DugmeyiOneCikar(_baslatDugme);
            _iptalDugme = FormYardimci.Dugme("Seçili Kiralamayı İptal Et", Simgeler.Iptal, KiralamaIptalEt);

            _ipucuYazisi = new LabelControl
            {
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                Appearance = { TextOptions = { WordWrap = WordWrap.Wrap } },
                Text = "<color=gray>Ödeme ve teslim için listeden bir kiralama seçin</color>"
            };
            _ipucuYazisi.Appearance.Font = new Font(_ipucuYazisi.Font.FontFamily, 11F, FontStyle.Bold);

            // Teslim alma: tarih, dönüş kilometresi ve gecikme önizlemesi
            _teslimTarihEdit = new DateEdit { DateTime = DateTime.Today };
            _teslimTarihEdit.Properties.Mask.EditMask = "dd.MM.yyyy";
            _teslimTarihEdit.Properties.Mask.UseMaskAsDisplayFormat = true;
            _teslimTarihEdit.EditValueChanged += (s, e) => TeslimOnizlemeGuncelle();

            _kilometreEdit = new SpinEdit();
            _kilometreEdit.Properties.IsFloatValue = false;
            _kilometreEdit.Properties.MinValue = 0;
            _kilometreEdit.Properties.MaxValue = 9999999;
            _kilometreEdit.Properties.Mask.EditMask = "n0";
            _kilometreEdit.Properties.Mask.UseMaskAsDisplayFormat = true;

            _teslimOzet = new LabelControl
            {
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                Appearance = { TextOptions = { WordWrap = WordWrap.Wrap } }
            };
            _teslimDugme = FormYardimci.Dugme("Teslim Al", Simgeler.Baslat, TeslimAl);

            // Ödeme: tutar özeti, ödeme tutarı/tipi ve kiralamanın ödeme listesi
            _tutarOzet = new LabelControl
            {
                AllowHtmlString = true,
                AutoSizeMode = LabelAutoSizeMode.None,
                Appearance = { TextOptions = { WordWrap = WordWrap.Wrap } }
            };
            _odemeTutarEdit = new SpinEdit();
            _odemeTutarEdit.Properties.MinValue = 0;
            _odemeTutarEdit.Properties.MaxValue = 99999999;
            _odemeTutarEdit.Properties.Increment = 100;
            _odemeTutarEdit.Properties.Mask.EditMask = "n2";
            _odemeTutarEdit.Properties.Mask.UseMaskAsDisplayFormat = true;

            _odemeTipiEdit = new ImageComboBoxEdit();
            _odemeTipiEdit.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            EnumYardimci.Doldur(_odemeTipiEdit.Properties, Enum.GetValues<OdemeTipi>(), EnumYardimci.Metin);
            _odemeTipiEdit.EditValue = OdemeTipi.Nakit;

            _odemeDugme = FormYardimci.Dugme("Ödeme Al", Simgeler.Ekle, OdemeAl);
            OdemeGridiniOlustur();

            _panel.BeginUpdate();
            try
            {
                _yeniGrup = _panel.AddGroup("Yeni Kiralama");
                _yeniGrup.AddItem("Müşteri", _musteriEdit);
                _yeniGrup.AddItem("Araç", _aracEdit);
                _yeniGrup.AddItem("Başlangıç", _baslangicEdit);
                _yeniGrup.AddItem("Bitiş", _bitisEdit);

                _ozetGrup = _panel.AddGroup("Fiyat Özeti");
                var ozetOgesi = _ozetGrup.AddItem(string.Empty, _ozetYazisi);
                ozetOgesi.TextVisible = false;
                // Özet satırlarının rahat sığması için yeterli yükseklik
                ozetOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
                ozetOgesi.MinSize = new Size(0, 190);
                ozetOgesi.MaxSize = new Size(0, 0);   // 0 = sınırsız: yazı alanı panel genişliğine yayılır

                _panel.AddItem(string.Empty, _baslatDugme).TextVisible = false;

                // Seçili kiralama bölümü: kiralama seçilmemişken sadece ipucu yazısı görünür
                _secimGrup = _panel.AddGroup("Listeden Seçilen Kiralama");
                _ipucuOgesi = _secimGrup.AddItem(string.Empty, _ipucuYazisi);
                _ipucuOgesi.TextVisible = false;

                // Ödeme bölümü üstte: seçince ilk bunu görürsün
                _odemeGrubu = _secimGrup.AddGroup("Ödeme");
                var tutarOgesi = _odemeGrubu.AddItem(string.Empty, _tutarOzet);
                tutarOgesi.TextVisible = false;
                tutarOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
                tutarOgesi.MinSize = new Size(0, 70);
                tutarOgesi.MaxSize = new Size(0, 0);
                _odemeGrubu.AddItem("Ödeme Tutarı", _odemeTutarEdit);
                _odemeGrubu.AddItem("Ödeme Tipi", _odemeTipiEdit);
                _odemeGrubu.AddItem(string.Empty, _odemeDugme).TextVisible = false;
                var odemeListeOgesi = _odemeGrubu.AddItem("Ödemeler", _odemeGrid);
                odemeListeOgesi.TextLocation = DevExpress.Utils.Locations.Top;
                odemeListeOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
                odemeListeOgesi.MinSize = new Size(0, 110);
                odemeListeOgesi.MaxSize = new Size(0, 0);

                _teslimGrubu = _secimGrup.AddGroup("Teslim Alma");
                _teslimGrubu.AddItem("Teslim Tarihi", _teslimTarihEdit);
                _teslimGrubu.AddItem("Dönüş Km", _kilometreEdit);
                var teslimOzetOgesi = _teslimGrubu.AddItem(string.Empty, _teslimOzet);
                teslimOzetOgesi.TextVisible = false;
                teslimOzetOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
                teslimOzetOgesi.MinSize = new Size(0, 60);
                teslimOzetOgesi.MaxSize = new Size(0, 0);
                _teslimGrubu.AddItem(string.Empty, _teslimDugme).TextVisible = false;

                _iptalOgesi = _secimGrup.AddItem(string.Empty, _iptalDugme);
                _iptalOgesi.TextVisible = false;

                // Artan boşluk grupların arasına değil, panelin en altına gitsin
                _panel.Root.AddItem(new EmptySpaceItem());
            }
            finally
            {
                _panel.EndUpdate();
            }

            SecimPaneliniGuncelle();
        }

        private static DateEdit TarihEditoru(DateTime varsayilan)
        {
            var edit = new DateEdit { DateTime = varsayilan };
            edit.Properties.MinValue = DateTime.Today;   // geçmiş tarih seçilemez
            edit.Properties.Mask.EditMask = "dd.MM.yyyy";
            edit.Properties.Mask.UseMaskAsDisplayFormat = true;
            return edit;
        }

        // Başlangıç ilerletilince bitiş tarihi geride kalmasın
        private void BaslangicDegisti(object? sender, EventArgs e)
        {
            if (_baslangicEdit.EditValue is DateTime baslangic)
            {
                _bitisEdit.Properties.MinValue = baslangic;
                if (_bitisEdit.EditValue is DateTime bitis && bitis < baslangic)
                    _bitisEdit.EditValue = baslangic;   // bu değişiklik özeti de tetikler
            }
            OzetiGuncelle();
        }

        /// <summary>
        /// Araç Asistanı'ndan gelen araç ve tarihleri "Yeni Kiralama" panelinde seçili hale getirir.
        /// Araç artık müsait değilse kullanıcı uyarılır ve false döner.
        /// </summary>
        public bool AracSec(int aracId, DateTime baslangic, DateTime bitis)
        {
            SecimListeleriniYukle();

            // Yeni kiralama hazırlanıyor: imleç filtre satırına alınarak eski seçim kaldırılır, üstteki gruplar açılır
            _gorunum.FocusedRowHandle = GridControl.AutoFilterRowHandle;
            SecimPaneliniGuncelle();
            _yeniGrup.Expanded = _ozetGrup.Expanded = true;

            _baslangicEdit.EditValue = baslangic;
            _bitisEdit.EditValue = bitis;

            bool listede = _aracEdit.Properties.DataSource is List<AracSecenegi> secenekler
                && secenekler.Any(a => a.Id == aracId);
            _aracEdit.EditValue = listede ? aracId : null;

            if (!listede)
                FormYardimci.UyariGoster("Seçtiğiniz araç artık müsait değil.");

            // İmleç Müşteri alanına alınır. Form ilk açılırken grid arama kutusu odağı gecikmeli olarak kendine çektiği için
            // bekleyen işler bitince (uygulama boşta kalınca) odaklanılır
            Application.Idle += MusteriAlaninaOdaklan;
            return listede;
        }

        // Tek seferlik çalışır: odağı verdikten sonra kendini olaydan çıkarır
        private void MusteriAlaninaOdaklan(object? sender, EventArgs e)
        {
            Application.Idle -= MusteriAlaninaOdaklan;
            if (!IsDisposed)
                _musteriEdit.Focus();
        }

        // ---------------------------------------------------------------- Veri yükleme

        /// <summary>Müşteri ve müsait araç listelerini yeniler; kullanıcının seçimini korur.</summary>
        private void SecimListeleriniYukle()
        {
            try
            {
                object? secilenMusteri = _musteriEdit.EditValue;
                object? secilenArac = _aracEdit.EditValue;

                _musteriEdit.Properties.DataSource = _musteriServisi.Listele();
                _aracEdit.Properties.DataSource = _aracServisi.MusaitAraclariListele()
                    .Select(a => new AracSecenegi(a.Id, a.ToString(), a.Kategori.Ad, a.GunlukUcret))
                    .ToList();

                _musteriEdit.EditValue = secilenMusteri;
                // Seçili araç artık müsait değilse (ör. başka yerde kiralandı) seçim kendiliğinden boşalır
                _aracEdit.EditValue = secilenArac;
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Müşteri ve araç listeleri yüklenirken bir hata oluştu:\n" + ex.Message);
            }
        }

        private void ListeyiYenile()
        {
            try
            {
                int? seciliId = (_gorunum.GetFocusedRow() as Kiralama)?.Id;
                // Seçim bilerek boş bırakıldıysa (Araç Asistanı'ndan gelince) yenilemede de boş kalsın
                bool secimBos = _gorunum.DataRowCount > 0 && _gorunum.FocusedRowHandle == GridControl.AutoFilterRowHandle;

                _grid.DataSource = _kiralamaServisi.Listele();
                GridYardimci.SutunlariSigdir(_gorunum);

                if (seciliId != null)
                {
                    int satir = _gorunum.LocateByValue("Id", seciliId.Value);
                    if (satir != GridControl.InvalidRowHandle)
                        _gorunum.FocusedRowHandle = satir;
                }
                else if (secimBos)
                {
                    // Grid veri gelince ilk satırı kendiliğinden seçer; filtre satırına dönülür (kayıt seçili olmaz)
                    _gorunum.FocusedRowHandle = GridControl.AutoFilterRowHandle;
                }
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Kiralamalar yüklenirken bir hata oluştu:\n" + ex.Message);
            }

            SecimPaneliniGuncelle();
        }

        // ---------------------------------------------------------------- Fiyat özeti

        /// <summary>Seçili araç ve tarihlere göre fiyat dökümünü yazar (hesabı IFiyatHesaplayici yapar).</summary>
        private void OzetiGuncelle()
        {
            if (_aracEdit.EditValue is not int aracId
                || _baslangicEdit.EditValue is not DateTime baslangic
                || _bitisEdit.EditValue is not DateTime bitis)
            {
                _ozetYazisi.Text = "<color=gray>Fiyat özeti için araç ve tarih seçin.</color>";
                return;
            }

            try
            {
                FiyatOzeti ozet = _kiralamaServisi.FiyatOzetiHesapla(aracId, baslangic, bitis);

                string kategoriSatiri = ozet.KategoriFarki == 0
                    ? "Standart fiyat"
                    : $"{(ozet.KategoriFarki < 0 ? "İndirim" : "Ek ücret")}";
                string uzunDonemSatiri = ozet.UzunDonemUygulandi
                    ? $"<color=seagreen>-{Para(ozet.UzunDonemIndirimi)}</color>"
                    : $"<color=gray>yok ({FiyatHesaplayiciBase.UzunDonemGunSiniri} günden uzun kiralamalarda)</color>";

                _ozetYazisi.Text =
                    $"Gün sayısı: <b>{ozet.GunSayisi} gün</b><br>" +
                    $"Günlük ücret: <b>{Para(ozet.GunlukUcret)}</b><br>" +
                    $"Ara tutar: {Para(ozet.AraTutar)}<br>" +
                    $"Kategori ({ozet.KategoriAciklama}): {kategoriSatiri} <b>{ImzaliPara(ozet.KategoriFarki)}</b><br>" +
                    $"Uzun dönem indirimi (%{FiyatHesaplayiciBase.UzunDonemIndirimOrani * 100:0}): {uzunDonemSatiri}<br>" +
                    $"<br><size=18><b>Toplam: <color=seagreen>{Para(ozet.Toplam)}</color></b></size>";
            }
            catch (Exception ex) when (ex is IsKuraliException || ex is ArgumentException)
            {
                // Geçersiz tarih gibi durumlarda hata penceresi açmak yerine özet alanında uyarılır
                _ozetYazisi.Text = $"<color=darkorange>{ex.Message}</color>";
            }
            catch (Exception ex)
            {
                _ozetYazisi.Text = "<color=red>Fiyat hesaplanamadı: " + ex.Message + "</color>";
            }
        }

        private static string Para(decimal tutar) => tutar.ToString("N2", Tr) + " ₺";

        private static string ImzaliPara(decimal tutar) =>
            (tutar > 0 ? "+" : string.Empty) + Para(tutar);

        // ---------------------------------------------------------------- Kiralama işlemleri

        private void KiralamaBaslat()
        {
            try
            {
                if (_musteriEdit.EditValue is not int musteriId)
                    throw new IsKuraliException("Lütfen bir müşteri seçin.");
                if (_aracEdit.EditValue is not int aracId)
                    throw new IsKuraliException("Lütfen kiralanacak bir araç seçin.");
                if (_baslangicEdit.EditValue is not DateTime baslangic || _bitisEdit.EditValue is not DateTime bitis)
                    throw new IsKuraliException("Lütfen başlangıç ve bitiş tarihlerini seçin.");

                Kiralama kiralama = _kiralamaServisi.KiralamaBaslat(musteriId, aracId, baslangic, bitis);

                // Araç artık kirada: listeler yenilenir, araç seçimi boşalır
                _aracEdit.EditValue = null;
                SecimListeleriniYukle();
                ListeyiYenile();
                FormBildirici.KiralamaDegistiBildir();   // açık Araç formu da yenilensin
                OzetiGuncelle();

                FormYardimci.BilgiGoster(
                    $"Kiralama başlatıldı.\nToplam ücret: {Para(kiralama.ToplamUcret)}");
            }
            catch (IsKuraliException ex)
            {
                // İş kuralı ihlali (ör. ehliyet yetersiz, araç kirada)
                FormYardimci.UyariGoster(ex.Message);
                SecimListeleriniYukle();
            }
            catch (ArgumentException ex)
            {
                FormYardimci.UyariGoster(ex.Message);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Kiralama başlatılırken beklenmeyen bir hata oluştu:\n" + ex.Message);
            }
        }

        private void KiralamaIptalEt()
        {
            if (_gorunum.GetFocusedRow() is not Kiralama { Durum: KiralamaDurumu.Aktif } kiralama)
            {
                FormYardimci.UyariGoster("İptal etmek için listeden aktif bir kiralama seçin.");
                return;
            }

            var onay = XtraMessageBox.Show(
                $"{kiralama.Musteri.AdSoyad} adına {kiralama.Arac} kiralaması iptal edilecek. Emin misiniz?",
                "İptal Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (onay != DialogResult.Yes)
                return;

            try
            {
                _kiralamaServisi.IptalEt(kiralama.Id);

                // Araç tekrar müsait oldu: listeler yenilenir
                SecimListeleriniYukle();
                ListeyiYenile();
                FormBildirici.KiralamaDegistiBildir();   // açık Araç formu da yenilensin
                OzetiGuncelle();
                FormYardimci.BilgiGoster("Kiralama iptal edildi.");
            }
            catch (IsKuraliException ex)
            {
                // Ör. başlamış veya ödemesi alınmış kiralama iptal edilemez
                FormYardimci.UyariGoster(ex.Message);
                ListeyiYenile();
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Kiralama iptal edilirken beklenmeyen bir hata oluştu:\n" + ex.Message);
            }
        }

        // ---------------------------------------------------------------- Ödeme

        /// <summary>
        /// Seçili kiralamanın Toplam / Ödenen / Kalan Borç tutarlarını ve ödeme listesini gösterir.
        /// Tutarlar OdemeServisi'nden alınır (borç hesabı iş katmanında yapılır).
        /// </summary>
        private void OdemePaneliniGuncelle(Kiralama? kiralama, bool varsayilanTutarYaz)
        {
            if (kiralama == null)
            {
                _odemeKiralamaId = null;
                _odemeGrid.DataSource = null;
                _tutarOzet.Text = "<color=gray>Ödeme için listeden bir kiralama seçin.</color>";
                _odemeTutarEdit.Enabled = _odemeTipiEdit.Enabled = _odemeDugme.Enabled = false;
                return;
            }

            try
            {
                decimal odenen = _odemeServisi.OdenenToplam(kiralama.Id);
                decimal kalan = _odemeServisi.KalanBorcHesapla(kiralama.Id);
                string kalanRenk = kalan > 0 ? "red" : "seagreen";

                _tutarOzet.Text =
                    $"Toplam: <b>{Para(kiralama.ToplamUcret)}</b><br>" +
                    $"Ödenen: <b>{Para(odenen)}</b><br>" +
                    $"Kalan Borç: <b><color={kalanRenk}>{Para(kalan)}</color></b>";
                _odemeGrid.DataSource = _odemeServisi.Listele(kiralama.Id);

                // Borç yoksa (veya iptal edilmişse) ödeme alınamaz
                bool odemeAlinabilir = kalan > 0;
                _odemeTutarEdit.Enabled = _odemeTipiEdit.Enabled = _odemeDugme.Enabled = odemeAlinabilir;

                // Tutar kutusu sadece seçim değişince (veya ödeme alınınca) kalan borçla dolar
                // (üst sınır önce ayarlanır; yoksa yeni değer eski sınıra göre kırpılır)
                _odemeTutarEdit.Properties.MaxValue = Math.Max(kalan, 0.01m);   // borçtan fazlası yazılamaz
                if (varsayilanTutarYaz || _odemeKiralamaId != kiralama.Id)
                    _odemeTutarEdit.Value = kalan;
                _odemeKiralamaId = kiralama.Id;
            }
            catch (Exception ex)
            {
                _tutarOzet.Text = "<color=red>Ödeme bilgileri yüklenemedi: " + ex.Message + "</color>";
                _odemeTutarEdit.Enabled = _odemeTipiEdit.Enabled = _odemeDugme.Enabled = false;
            }
        }

        private void OdemeAl()
        {
            if (_gorunum.GetFocusedRow() is not Kiralama kiralama)
            {
                FormYardimci.UyariGoster("Ödeme almak için listeden bir kiralama seçin.");
                return;
            }

            try
            {
                if (_odemeTipiEdit.EditValue is not OdemeTipi odemeTipi)
                    throw new IsKuraliException("Lütfen ödeme tipini seçin.");

                Odeme odeme = _odemeServisi.OdemeEkle(kiralama.Id, _odemeTutarEdit.Value, odemeTipi);

                // Grid (Ödenen / Kalan Borç) ve ödeme paneli yenilenir
                ListeyiYenile();
                OdemePaneliniGuncelle(_gorunum.GetFocusedRow() as Kiralama, varsayilanTutarYaz: true);
                FormBildirici.OdemeDegistiBildir();   // Ana Sayfa'daki tahsilat güncellensin

                FormYardimci.BilgiGoster($"{Para(odeme.Tutar)} tutarında ödeme ({EnumYardimci.Metin(odeme.OdemeTipi)}) alındı.");
            }
            catch (IsKuraliException ex)
            {
                // Ör. tutar kalan borçtan fazla, iptal edilmiş kiralama
                FormYardimci.UyariGoster(ex.Message);
            }
            catch (ArgumentException ex)
            {
                FormYardimci.UyariGoster(ex.Message);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Ödeme alınırken beklenmeyen bir hata oluştu:\n" + ex.Message);
            }
        }

        // ---------------------------------------------------------------- Teslim alma

        /// <summary>
        /// Seçili satıra göre "Listeden Seçilen Kiralama" bölümünü ayarlar:
        /// sadece aktif kiralamada iptal, başlamış aktif kiralamada ayrıca teslim alma açılır.
        /// </summary>
        private void SecimPaneliniGuncelle()
        {
            var kiralama = _gorunum.GetFocusedRow() as Kiralama;
            bool aktif = kiralama is { Durum: KiralamaDurumu.Aktif };
            bool teslimEdilebilir = aktif && kiralama!.BaslangicTarihi.Date <= DateTime.Today;

            // Seçim durumu değişince paneli düzenle: kiralama seçiliyse "Yeni Kiralama" ve "Fiyat Özeti"
            // daralır, ödeme/teslim bölümü kaydırmadan görünür; seçim yoksa ipucu yazısı çıkar.
            // (Daralan gruplar başlıktaki okla yeniden açılabilir.)
            bool secili = kiralama != null;
            _ipucuOgesi.Visibility = secili ? DevExpress.XtraLayout.Utils.LayoutVisibility.Never : DevExpress.XtraLayout.Utils.LayoutVisibility.Always;
            _odemeGrubu.Visibility = _teslimGrubu.Visibility = _iptalOgesi.Visibility = secili
                ? DevExpress.XtraLayout.Utils.LayoutVisibility.Always
                : DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
            if (_oncekiSecili != secili)
            {
                _yeniGrup.ExpandButtonVisible = _ozetGrup.ExpandButtonVisible = true;
                _yeniGrup.Expanded = _ozetGrup.Expanded = !secili;
                _oncekiSecili = secili;
            }

            _iptalDugme.Enabled = aktif;
            OdemePaneliniGuncelle(kiralama, varsayilanTutarYaz: false);
            _teslimTarihEdit.Enabled = _kilometreEdit.Enabled = _teslimDugme.Enabled = teslimEdilebilir;

            if (!teslimEdilebilir)
            {
                _teslimKiralamaId = null;
                _teslimOzet.Text = aktif
                    ? "<color=gray>Kiralama henüz başlamadı; teslim alınamaz.</color>"
                    : "<color=gray>Teslim almak için listeden aktif bir kiralama seçin.</color>";
                return;
            }

            // Alanlar sadece seçim değişince varsayılana döner; kullanıcının yazdığı değer liste yenilenince silinmez
            if (_teslimKiralamaId != kiralama!.Id)
            {
                _teslimKiralamaId = kiralama.Id;
                _teslimTarihEdit.Properties.MinValue = kiralama.BaslangicTarihi.Date;
                _teslimTarihEdit.Properties.MaxValue = DateTime.Today;
                _teslimTarihEdit.EditValue = DateTime.Today;
                _kilometreEdit.Properties.MinValue = kiralama.Arac.Kilometre;   // km geriye gidemez
                _kilometreEdit.Value = kiralama.Arac.Kilometre;
            }

            TeslimOnizlemeGuncelle();
        }

        /// <summary>Seçilen teslim tarihine göre gecikme ve ek ücreti, teslim almadan önce gösterir.</summary>
        private void TeslimOnizlemeGuncelle()
        {
            if (_gorunum.GetFocusedRow() is not Kiralama { Durum: KiralamaDurumu.Aktif } kiralama
                || _teslimTarihEdit.EditValue is not DateTime teslimTarihi)
                return;

            try
            {
                TeslimOnizlemesi onizleme = _kiralamaServisi.TeslimOnizle(kiralama.Id, teslimTarihi);

                string planlanan = $"Planlanan bitiş: <b>{kiralama.BitisTarihi:dd.MM.yyyy}</b><br>";
                _teslimOzet.Text = onizleme.GecikmeGunu == 0
                    ? planlanan + "<color=seagreen>Zamanında teslim: ek ücret yok.</color>" +
                      $"<br>Toplam ücret: <b>{Para(onizleme.YeniToplam)}</b>"
                    : planlanan + $"<color=red>Gecikme: {onizleme.GecikmeGunu} gün, ek ücret: <b>{Para(onizleme.GecikmeUcreti)}</b></color>" +
                      $"<br>Yeni toplam ücret: <b>{Para(onizleme.YeniToplam)}</b>";
            }
            catch (Exception ex) when (ex is IsKuraliException || ex is ArgumentException)
            {
                _teslimOzet.Text = $"<color=darkorange>{ex.Message}</color>";
            }
            catch (Exception ex)
            {
                _teslimOzet.Text = "<color=red>Önizleme hesaplanamadı: " + ex.Message + "</color>";
            }
        }

        private void TeslimAl()
        {
            if (_gorunum.GetFocusedRow() is not Kiralama { Durum: KiralamaDurumu.Aktif } kiralama)
            {
                FormYardimci.UyariGoster("Teslim almak için listeden aktif bir kiralama seçin.");
                return;
            }

            try
            {
                if (_teslimTarihEdit.EditValue is not DateTime teslimTarihi)
                    throw new IsKuraliException("Lütfen teslim tarihini seçin.");
                int kilometre = (int)_kilometreEdit.Value;

                // Onay penceresinde gecikme ücreti de görünsün
                TeslimOnizlemesi onizleme = _kiralamaServisi.TeslimOnizle(kiralama.Id, teslimTarihi);
                string gecikmeYazisi = onizleme.GecikmeGunu > 0
                    ? $"\nGecikme: {onizleme.GecikmeGunu} gün, ek ücret: {Para(onizleme.GecikmeUcreti)}"
                    : string.Empty;
                var onay = XtraMessageBox.Show(
                    $"{kiralama.Arac} aracı {kiralama.Musteri.AdSoyad} adına teslim alınacak.{gecikmeYazisi}\nEmin misiniz?",
                    "Teslim Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (onay != DialogResult.Yes)
                    return;

                decimal gecikmeUcreti = _kiralamaServisi.TeslimAl(kiralama.Id, teslimTarihi, kilometre);

                // Kiralama tamamlandı, araç müsait oldu: listeler yenilenir
                _teslimKiralamaId = null;
                _odemeKiralamaId = null;   // gecikme ücreti toplamı değiştirdi: ödeme tutarı yeniden dolsun
                SecimListeleriniYukle();
                ListeyiYenile();
                FormBildirici.KiralamaDegistiBildir();   // açık Araç formu da yenilensin
                OzetiGuncelle();

                FormYardimci.BilgiGoster(gecikmeUcreti > 0
                    ? $"Araç teslim alındı.\nGecikme ücreti: {Para(gecikmeUcreti)}"
                    : "Araç teslim alındı.");
            }
            catch (IsKuraliException ex)
            {
                // Ör. km mevcut km'den küçük, tarih geçersiz
                FormYardimci.UyariGoster(ex.Message);
                ListeyiYenile();
            }
            catch (ArgumentException ex)
            {
                FormYardimci.UyariGoster(ex.Message);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Araç teslim alınırken beklenmeyen bir hata oluştu:\n" + ex.Message);
            }
        }

        // ---------------------------------------------------------------- Görünüm

        // Aktif kiralamalar açık yeşil zeminle vurgulanır
        private void GorunumRowStyle(object? sender, RowStyleEventArgs e)
        {
            if (e.RowHandle < 0) return;

            if (_gorunum.GetRow(e.RowHandle) is Kiralama { Durum: KiralamaDurumu.Aktif })
            {
                e.Appearance.BackColor = Color.FromArgb(200, 230, 201);
                e.Appearance.ForeColor = Color.FromArgb(27, 94, 32);
                e.HighPriority = true;
            }
        }
    }
}
