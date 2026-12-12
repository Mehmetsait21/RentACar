using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Mask;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Müşteri listesi (GridControl) ve düzenleme paneli (LayoutControl).
    /// Bu form veritabanına doğrudan erişmez; sadece MusteriServisi'ni kullanır.
    /// </summary>
    public class MusteriForm : XtraForm
    {
        // Servis: tüm iş kuralları ve veri işlemleri burada yapılır
        private readonly MusteriServisi _musteriServisi = new();

        // Liste
        private GridControl _grid = null!;
        private GridView _gorunum = null!;

        // Düzenleme paneli
        private LayoutControl _panel = null!;
        private TextEdit _tcEdit = null!;
        private TextEdit _adEdit = null!;
        private TextEdit _soyadEdit = null!;
        private TextEdit _telefonEdit = null!;
        private TextEdit _epostaEdit = null!;
        private TextEdit _ehliyetNoEdit = null!;
        private DateEdit _ehliyetTarihiEdit = null!;
        private SimpleButton _yeniDugme = null!;
        private SimpleButton _kaydetDugme = null!;
        private SimpleButton _silDugme = null!;
        private SimpleButton _temizleDugme = null!;

        // Listeden seçili müşterinin Id'si; null ise "yeni kayıt" modundayız
        private int? _seciliId;

        public MusteriForm()
        {
            Text = "Müşteriler";
            Size = new Size(1280, 720);

            ArayuzuOlustur();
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
        }

        private void GridiOlustur()
        {
            _grid = new GridControl { Dock = DockStyle.Fill };
            _gorunum = new GridView(_grid);
            _grid.MainView = _gorunum;
            _grid.ViewCollection.Add(_gorunum);

            // Salt okunur liste: düzenleme sağ paneldeki alanlardan yapılır
            GridYardimci.OkunurListeYap(_gorunum);
            _gorunum.OptionsFind.FindNullPrompt = "Müşteri ara...";

            FormYardimci.SutunEkle(_gorunum, "Id", "Id", gorunur: false);
            FormYardimci.SutunEkle(_gorunum, "TCKimlikNo", "TC Kimlik No", 110);
            FormYardimci.SutunEkle(_gorunum, "AdSoyad", "Ad Soyad", 160);
            FormYardimci.SutunEkle(_gorunum, "Telefon", "Telefon", 120);
            FormYardimci.SutunEkle(_gorunum, "Eposta", "E-posta", 170);
            FormYardimci.SutunEkle(_gorunum, "EhliyetNo", "Ehliyet No", 110);
            var tarihSutunu = FormYardimci.SutunEkle(_gorunum, "EhliyetTarihi", "Ehliyet Tarihi", 110);
            tarihSutunu.DisplayFormat.FormatType = FormatType.DateTime;
            tarihSutunu.DisplayFormat.FormatString = "dd.MM.yyyy";

            // Satır seçilince bilgiler panele dolsun
            _gorunum.FocusedRowChanged += (s, e) => SeciliSatiriPaneleDoldur();
        }

        private void PaneliOlustur()
        {
            _panel = new LayoutControl { Dock = DockStyle.Right, Width = 340 };

            // TC: 11 rakam, harf girilemez
            _tcEdit = new TextEdit();
            _tcEdit.Properties.Mask.MaskType = MaskType.Simple;
            _tcEdit.Properties.Mask.EditMask = "00000000000";
            _tcEdit.Properties.Mask.SaveLiteral = false;

            // Telefon: 10 haneli, başında 0 yazılmaz (ör. (532) 123 45 67)
            _telefonEdit = new TextEdit();
            _telefonEdit.Properties.Mask.MaskType = MaskType.Simple;
            _telefonEdit.Properties.Mask.EditMask = "(000) 000 00 00";
            _telefonEdit.Properties.Mask.SaveLiteral = false;
            _telefonEdit.Properties.Mask.UseMaskAsDisplayFormat = true;

            _adEdit = new TextEdit();
            _soyadEdit = new TextEdit();
            _epostaEdit = new TextEdit();
            _ehliyetNoEdit = new TextEdit();

            _ehliyetTarihiEdit = new DateEdit();
            _ehliyetTarihiEdit.Properties.MaxValue = DateTime.Today;   // gelecek tarih seçilemez
            _ehliyetTarihiEdit.Properties.NullText = "Tarih seçin...";
            _ehliyetTarihiEdit.Properties.Mask.EditMask = "dd.MM.yyyy";
            _ehliyetTarihiEdit.Properties.Mask.UseMaskAsDisplayFormat = true;

            _panel.BeginUpdate();
            try
            {
                _panel.AddItem("TC Kimlik No", _tcEdit);
                _panel.AddItem("Ad", _adEdit);
                _panel.AddItem("Soyad", _soyadEdit);
                _panel.AddItem("Telefon", _telefonEdit);
                _panel.AddItem("E-posta", _epostaEdit);
                _panel.AddItem("Ehliyet No", _ehliyetNoEdit);
                _panel.AddItem("Ehliyet Tarihi", _ehliyetTarihiEdit);

                // Düğmeler: 2x2 düzen
                _yeniDugme = FormYardimci.Dugme("Yeni", Simgeler.Yeni, YeniKayit);
                _kaydetDugme = FormYardimci.Dugme("Kaydet", Simgeler.Kaydet, Kaydet);
                _silDugme = FormYardimci.Dugme("Sil", Simgeler.Sil, Sil);
                _temizleDugme = FormYardimci.Dugme("Temizle", Simgeler.Temizle, Temizle);
                FormYardimci.DugmeyiOneCikar(_kaydetDugme);

                foreach (var dugme in new[] { _yeniDugme, _kaydetDugme, _silDugme, _temizleDugme })
                    _panel.AddItem(string.Empty, dugme).TextVisible = false;
            }
            finally
            {
                _panel.EndUpdate();
            }
        }

        // ---------------------------------------------------------------- Veri yükleme

        /// <summary>Listeyi servisten yeniden çeker; verilen Id'li satırı seçer (null ise yeni kayıt moduna geçer).</summary>
        private void ListeyiYenile(int? odaklanacakId)
        {
            try
            {
                _grid.DataSource = _musteriServisi.Listele();
                GridYardimci.SutunlariSigdir(_gorunum);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Müşteriler yüklenirken bir hata oluştu:\n" + ex.Message);
                return;
            }

            if (odaklanacakId != null)
            {
                int satir = _gorunum.LocateByValue("Id", odaklanacakId.Value);
                if (satir != GridControl.InvalidRowHandle)
                {
                    _gorunum.FocusedRowHandle = satir;
                    SeciliSatiriPaneleDoldur();
                    return;
                }
            }

            _gorunum.FocusedRowHandle = GridControl.InvalidRowHandle;
            PaneliBosalt();
        }

        // ---------------------------------------------------------------- Panel işlemleri

        private void SeciliSatiriPaneleDoldur()
        {
            if (_gorunum.GetFocusedRow() is not Musteri m)
                return;

            _seciliId = m.Id;
            _tcEdit.EditValue = m.TCKimlikNo;
            _adEdit.Text = m.Ad;
            _soyadEdit.Text = m.Soyad;
            _telefonEdit.EditValue = TelefonRakamlari(m.Telefon);
            _epostaEdit.Text = m.Eposta ?? string.Empty;
            _ehliyetNoEdit.Text = m.EhliyetNo;
            _ehliyetTarihiEdit.EditValue = m.EhliyetTarihi;
        }

        private void PaneliBosalt()
        {
            _seciliId = null;
            _tcEdit.EditValue = null;
            _adEdit.Text = string.Empty;
            _soyadEdit.Text = string.Empty;
            _telefonEdit.EditValue = null;
            _epostaEdit.Text = string.Empty;
            _ehliyetNoEdit.Text = string.Empty;
            _ehliyetTarihiEdit.EditValue = null;
        }

        private void YeniKayit()
        {
            _gorunum.FocusedRowHandle = GridControl.InvalidRowHandle;
            PaneliBosalt();
            _tcEdit.Focus();
        }

        // Temizle: paneli boşaltır ve listedeki arama/filtreleri de sıfırlar
        private void Temizle()
        {
            _gorunum.ClearColumnsFilter();
            _gorunum.FindFilterText = string.Empty;
            YeniKayit();
        }

        // Kayıtlı telefondan sadece rakamları alır; maske 10 hane beklediği için baştaki 0 atılır
        private static string TelefonRakamlari(string telefon)
        {
            string rakamlar = new string(telefon.Where(char.IsDigit).ToArray());
            return rakamlar.Length == 11 && rakamlar[0] == '0' ? rakamlar[1..] : rakamlar;
        }

        // Maskeden gelen rakamları "(532) 123 45 67" biçimine çevirir; eksikse olduğu gibi bırakır
        // (böylece Telefon property'si "10 veya 11 haneli olmalı" uyarısını verir)
        private string PaneldekiTelefon()
        {
            string rakamlar = _telefonEdit.EditValue?.ToString() ?? string.Empty;
            return rakamlar.Length == 10
                ? $"({rakamlar[..3]}) {rakamlar.Substring(3, 3)} {rakamlar.Substring(6, 2)} {rakamlar.Substring(8, 2)}"
                : rakamlar;
        }

        // ---------------------------------------------------------------- Kaydet / Sil

        /// <summary>
        /// Paneldeki değerlerden geçici bir Musteri nesnesi oluşturur.
        /// Entity'nin property set blokları doğrulama yapar; hatalıysa ArgumentException fırlatır.
        /// </summary>
        private Musteri PaneldenMusteriOlustur()
        {
            if (_ehliyetTarihiEdit.EditValue is not DateTime ehliyetTarihi)
                throw new ArgumentException("Ehliyet tarihi seçilmelidir.");

            return new Musteri
            {
                TCKimlikNo = _tcEdit.EditValue?.ToString() ?? string.Empty,
                Ad = _adEdit.Text,
                Soyad = _soyadEdit.Text,
                Telefon = PaneldekiTelefon(),
                Eposta = _epostaEdit.Text,
                EhliyetNo = _ehliyetNoEdit.Text,
                EhliyetTarihi = ehliyetTarihi
            };
        }

        private void Kaydet()
        {
            try
            {
                Musteri girilen = PaneldenMusteriOlustur();   // alanlar burada doğrulanır
                int kayitliId;

                if (_seciliId == null)
                {
                    _musteriServisi.Ekle(girilen);
                    kayitliId = girilen.Id;
                }
                else
                {
                    Musteri mevcut = _musteriServisi.Getir(_seciliId.Value)
                        ?? throw new IsKuraliException("Müşteri bulunamadı. Liste yenilenecek.");

                    // Doğrulanmış değerler mevcut kayda aktarılır
                    mevcut.TCKimlikNo = girilen.TCKimlikNo;
                    mevcut.Ad = girilen.Ad;
                    mevcut.Soyad = girilen.Soyad;
                    mevcut.Telefon = girilen.Telefon;
                    mevcut.Eposta = girilen.Eposta;
                    mevcut.EhliyetNo = girilen.EhliyetNo;
                    mevcut.EhliyetTarihi = girilen.EhliyetTarihi;

                    _musteriServisi.Guncelle(mevcut);
                    kayitliId = mevcut.Id;
                }

                ListeyiYenile(kayitliId);
                FormYardimci.BilgiGoster("Müşteri kaydedildi.");
            }
            catch (IsKuraliException ex)
            {
                // İş kuralı ihlali (ör. aynı TC ile başka müşteri var)
                FormYardimci.UyariGoster(ex.Message);
                ListeyiYenile(_seciliId);   // geri alınan kaydı listede doğru göster
            }
            catch (ArgumentException ex)
            {
                // Entity doğrulaması (ör. 11 haneli olmayan TC, geçersiz e-posta)
                FormYardimci.UyariGoster(ex.Message);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Müşteri kaydedilirken beklenmeyen bir hata oluştu:\n" + ex.Message);
            }
        }

        private void Sil()
        {
            if (_seciliId == null)
            {
                FormYardimci.UyariGoster("Silmek için listeden bir müşteri seçin.");
                return;
            }

            var onay = XtraMessageBox.Show(
                "Seçili müşteri silinecek. Emin misiniz?", "Silme Onayı",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (onay != DialogResult.Yes)
                return;

            try
            {
                _musteriServisi.Sil(_seciliId.Value);
                ListeyiYenile(null);
            }
            catch (IsKuraliException ex)
            {
                // Ör. aktif kiralaması olan müşteri silinemez
                FormYardimci.UyariGoster(ex.Message);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Müşteri silinirken beklenmeyen bir hata oluştu:\n" + ex.Message);
            }
        }
    }
}
