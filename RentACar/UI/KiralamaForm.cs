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
            var durumSutunu = FormYardimci.SutunEkle(_gorunum, "Durum", "Durum", 100);

            foreach (var tarih in new[] { baslangicSutunu, bitisSutunu })
            {
                tarih.DisplayFormat.FormatType = FormatType.DateTime;
                tarih.DisplayFormat.FormatString = "dd.MM.yyyy";
            }
            ucretSutunu.DisplayFormat.FormatType = FormatType.Numeric;
            ucretSutunu.DisplayFormat.FormatString = "#,##0.00 ₺";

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

            _panel.BeginUpdate();
            try
            {
                var yeniGrup = _panel.AddGroup("Yeni Kiralama");
                yeniGrup.AddItem("Müşteri", _musteriEdit);
                yeniGrup.AddItem("Araç", _aracEdit);
                yeniGrup.AddItem("Başlangıç", _baslangicEdit);
                yeniGrup.AddItem("Bitiş", _bitisEdit);

                var ozetGrup = _panel.AddGroup("Fiyat Özeti");
                var ozetOgesi = ozetGrup.AddItem(string.Empty, _ozetYazisi);
                ozetOgesi.TextVisible = false;
                // Özet satırlarının rahat sığması için yeterli yükseklik
                ozetOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
                ozetOgesi.MinSize = new Size(0, 190);
                ozetOgesi.MaxSize = new Size(0, 0);   // 0 = sınırsız: yazı alanı panel genişliğine yayılır

                _panel.AddItem(string.Empty, _baslatDugme).TextVisible = false;

                var secimGrup = _panel.AddGroup("Listeden Seçilen Kiralama");
                secimGrup.AddItem("Teslim Tarihi", _teslimTarihEdit);
                secimGrup.AddItem("Dönüş Km", _kilometreEdit);
                var teslimOzetOgesi = secimGrup.AddItem(string.Empty, _teslimOzet);
                teslimOzetOgesi.TextVisible = false;
                teslimOzetOgesi.SizeConstraintsType = SizeConstraintsType.Custom;
                teslimOzetOgesi.MinSize = new Size(0, 60);
                teslimOzetOgesi.MaxSize = new Size(0, 0);
                secimGrup.AddItem(string.Empty, _teslimDugme).TextVisible = false;
                secimGrup.AddItem(string.Empty, _iptalDugme).TextVisible = false;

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

                _grid.DataSource = _kiralamaServisi.Listele();
                GridYardimci.SutunlariSigdir(_gorunum);

                if (seciliId != null)
                {
                    int satir = _gorunum.LocateByValue("Id", seciliId.Value);
                    if (satir != GridControl.InvalidRowHandle)
                        _gorunum.FocusedRowHandle = satir;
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

            _iptalDugme.Enabled = aktif;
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
