using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using DevExpress.XtraWaitForm;
using RentACar.Business;
using RentACar.Business.Oneri;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Yapay zekâ destekli "Araç Asistanı": kullanıcı ihtiyacını yazar, tarih seçer ve öneri alır.
    /// Form hangi motorun çalıştığını bilmez; sadece IAracOneriServisi arayüzünü kullanır.
    /// </summary>
    public class AracAsistaniForm : XtraForm
    {
        private readonly AracServisi _aracServisi = new();
        private readonly IAracOneriServisi _oneriServisi = OneriServisiFabrikasi.Olustur();

        // Form kapanırsa bekleyen internet isteği iptal edilir
        private readonly CancellationTokenSource _iptal = new();

        private MemoEdit _istekEdit = null!;
        private DateEdit _baslangicEdit = null!;
        private DateEdit _bitisEdit = null!;
        private SimpleButton _onerDugme = null!;
        private SimpleButton _kiralaDugme = null!;
        private ProgressPanel _bekleme = null!;
        private LayoutControlItem _beklemeOgesi = null!;
        private GridControl _grid = null!;
        private GridView _gorunum = null!;
        private LabelControl _motorYazisi = null!;

        // Sonuçların hangi tarihler için alındığı (Kiralama formuna aynı tarihler gider)
        private OneriIstegi? _sonIstek;

        // Gridde gösterilen satır
        private sealed record OneriSatiri(int AracId, string Arac, string Gerekce, decimal ToplamUcret);

        /// <summary>"Bu Aracı Kirala" denince ana forma haber verilir: araç, alış ve dönüş tarihi.</summary>
        public event Action<int, DateTime, DateTime>? KiralaIstendi;

        public AracAsistaniForm()
        {
            Text = "Araç Asistanı";
            Size = new Size(1100, 700);

            ArayuzuOlustur();
            FormClosed += (s, e) => _iptal.Cancel();
        }

        // ---------------------------------------------------------------- Arayüz

        private void ArayuzuOlustur()
        {
            _istekEdit = new MemoEdit();
            _istekEdit.Properties.NullValuePrompt =
                "Örnek: 4 kişiyiz, 3 valizimiz var, otomatik vites ve dizel olsun, bütçemiz 10.000 TL.";
            _istekEdit.Properties.ShowNullValuePromptWhenFocused = true;
            _istekEdit.Properties.MaxLength = OneriServisiSecici.EnFazlaMetinUzunlugu;

            _baslangicEdit = TarihEditoru(DateTime.Today);
            _bitisEdit = TarihEditoru(DateTime.Today.AddDays(3));
            _baslangicEdit.EditValueChanged += (s, e) =>
            {
                _bitisEdit.Properties.MinValue = _baslangicEdit.DateTime;
                if (_bitisEdit.DateTime < _baslangicEdit.DateTime)
                    _bitisEdit.DateTime = _baslangicEdit.DateTime;
            };

            _onerDugme = FormYardimci.Dugme("Öner", Simgeler.Asistan, OnerTiklandi);
            FormYardimci.DugmeyiOneCikar(_onerDugme);
            _kiralaDugme = FormYardimci.Dugme("Bu Aracı Kirala", Simgeler.Kiralama, BuAraciKirala);
            _kiralaDugme.Enabled = false;

            _bekleme = new ProgressPanel
            {
                Caption = "Lütfen bekleyin",
                Description = "Size uygun araçlar aranıyor..."
            };

            GridiOlustur();

            _motorYazisi = new LabelControl { Text = "Motor: henüz öneri alınmadı" };
            // Google'ın hata mesajı uzun olabilir; kesilmesin diye alt satıra geçer
            _motorYazisi.AutoSizeMode = LabelAutoSizeMode.Vertical;
            _motorYazisi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

            var panel = new LayoutControl { Dock = DockStyle.Fill };
            panel.BeginUpdate();
            try
            {
                var istekOgesi = panel.AddItem("İhtiyacınız", _istekEdit);
                istekOgesi.TextLocation = Locations.Top;
                SabitYukseklik(istekOgesi, 100);

                panel.AddItem("Alış tarihi", _baslangicEdit);
                panel.AddItem("Dönüş tarihi", _bitisEdit);
                panel.AddItem(string.Empty, _onerDugme).TextVisible = false;

                _beklemeOgesi = panel.AddItem(string.Empty, _bekleme);
                _beklemeOgesi.TextVisible = false;
                SabitYukseklik(_beklemeOgesi, 60);
                _beklemeOgesi.Visibility = DevExpress.XtraLayout.Utils.LayoutVisibility.Never;

                var gridOgesi = panel.AddItem("Öneriler", _grid);
                gridOgesi.TextLocation = Locations.Top;

                panel.AddItem(string.Empty, _kiralaDugme).TextVisible = false;
                panel.AddItem(string.Empty, _motorYazisi).TextVisible = false;
            }
            finally
            {
                panel.EndUpdate();
            }

            Controls.Add(panel);
        }

        private static void SabitYukseklik(LayoutControlItem oge, int yukseklik)
        {
            oge.SizeConstraintsType = SizeConstraintsType.Custom;
            oge.MinSize = new Size(200, yukseklik);
            oge.MaxSize = new Size(0, yukseklik);   // genişlik serbest
        }

        private static DateEdit TarihEditoru(DateTime varsayilan)
        {
            var edit = new DateEdit { DateTime = varsayilan };
            edit.Properties.MinValue = DateTime.Today;   // geçmiş tarih seçilemez
            edit.Properties.Mask.EditMask = "dd.MM.yyyy";
            edit.Properties.Mask.UseMaskAsDisplayFormat = true;
            return edit;
        }

        private void GridiOlustur()
        {
            _grid = new GridControl();
            _gorunum = new GridView(_grid);
            _grid.MainView = _gorunum;
            _grid.ViewCollection.Add(_gorunum);

            GridYardimci.OkunurListeYap(_gorunum);
            _gorunum.OptionsFind.AlwaysVisible = false;
            _gorunum.OptionsView.RowAutoHeight = true;   // uzun gerekçe alt satıra geçsin
            _gorunum.OptionsView.ColumnAutoWidth = true;

            FormYardimci.SutunEkle(_gorunum, "AracId", "Id", gorunur: false);
            FormYardimci.SutunEkle(_gorunum, "Arac", "Araç", 220);
            var gerekceSutunu = FormYardimci.SutunEkle(_gorunum, "Gerekce", "Gerekçe", 560);
            var ucretSutunu = FormYardimci.SutunEkle(_gorunum, "ToplamUcret", "Tahmini Toplam", 140);
            ucretSutunu.DisplayFormat.FormatType = FormatType.Numeric;
            ucretSutunu.DisplayFormat.FormatString = "#,##0.00 ₺";

            var cokSatirli = new RepositoryItemMemoEdit { WordWrap = true };
            _grid.RepositoryItems.Add(cokSatirli);
            gerekceSutunu.ColumnEdit = cokSatirli;

            _gorunum.FocusedRowChanged += (s, e) => KiralaDugmesiniGuncelle();
            _gorunum.DoubleClick += (s, e) => BuAraciKirala();
        }

        // ---------------------------------------------------------------- İşlemler

        private async void OnerTiklandi() => await OnerAsync();

        // async/await: cevap beklenirken arayüz donmaz
        private async Task OnerAsync()
        {
            try
            {
                var istek = new OneriIstegi(_istekEdit.Text.Trim(), _baslangicEdit.DateTime.Date, _bitisEdit.DateTime.Date);

                // Araçlar beklemeye geçmeden önce okunur (ortak DbContext arka planda kullanılmaz).
                // Şu an kirada olan araç Kiralama formunda seçilemeyeceği için listeye alınmaz.
                var araclar = _aracServisi.MusaitAraclariListele(istek.Baslangic, istek.Bitis)
                    .Where(a => a.Durum == AracDurumu.Musait)
                    .ToList();

                BeklemeyiGoster(true);
                SonuclariTemizle();

                OneriSonucu sonuc = await _oneriServisi.OnerAsync(istek, araclar, _iptal.Token);
                if (IsDisposed) return;

                _sonIstek = istek;
                _grid.DataSource = sonuc.Oneriler
                    .Select(o => new OneriSatiri(o.Arac.Id, o.Arac.ToString(), o.Gerekce, o.ToplamUcret))
                    .ToList();

                _motorYazisi.Text = $"Motor: {sonuc.MotorAdi}" + (sonuc.Not == null ? string.Empty : $"  ({sonuc.Not})");
                KiralaDugmesiniGuncelle();

                if (sonuc.Oneriler.Count == 0)
                    FormYardimci.BilgiGoster("Bu istek ve tarihler için uygun araç bulunamadı.");
            }
            catch (OperationCanceledException)
            {
                // Form kapatıldı; gösterilecek bir şey yok
            }
            catch (IsKuraliException ex)
            {
                FormYardimci.UyariGoster(ex.Message);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Öneri alınırken bir hata oluştu:\n" + ex.Message);
            }
            finally
            {
                if (!IsDisposed)
                    BeklemeyiGoster(false);
            }
        }

        // Beklerken yükleniyor göstergesi çıkar ve alanlar kilitlenir
        private void BeklemeyiGoster(bool bekliyor)
        {
            _beklemeOgesi.Visibility = bekliyor
                ? DevExpress.XtraLayout.Utils.LayoutVisibility.Always
                : DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
            _onerDugme.Enabled = !bekliyor;
            _istekEdit.Enabled = !bekliyor;
            _baslangicEdit.Enabled = !bekliyor;
            _bitisEdit.Enabled = !bekliyor;
        }

        private void SonuclariTemizle()
        {
            _sonIstek = null;
            _grid.DataSource = null;
            _motorYazisi.Text = "Motor: öneri hazırlanıyor...";
            KiralaDugmesiniGuncelle();
        }

        private void KiralaDugmesiniGuncelle() =>
            _kiralaDugme.Enabled = _gorunum.GetFocusedRow() is OneriSatiri;

        private void BuAraciKirala()
        {
            if (_sonIstek != null && _gorunum.GetFocusedRow() is OneriSatiri satir)
                KiralaIstendi?.Invoke(satir.AracId, _sonIstek.Baslangic, _sonIstek.Bitis);
        }
    }
}
