using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraLayout;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Kategori listesi (ad + araç sayısı) ve düzenleme paneli.
    /// Veritabanına doğrudan erişmez; sadece KategoriServisi'ni kullanır.
    /// </summary>
    public class KategoriForm : XtraForm
    {
        private readonly KategoriServisi _kategoriServisi = new();

        private GridControl _grid = null!;
        private GridView _gorunum = null!;

        private LayoutControl _panel = null!;
        private TextEdit _adEdit = null!;
        private SimpleButton _yeniDugme = null!;
        private SimpleButton _ekleDugme = null!;
        private SimpleButton _guncelleDugme = null!;
        private SimpleButton _silDugme = null!;

        // Listeden seçili kategorinin Id'si; null ise yeni kayıt giriliyor
        private int? _seciliId;

        public KategoriForm()
        {
            Text = "Kategoriler";
            Size = new Size(900, 600);

            ArayuzuOlustur();
            ListeyiYenile(null);
        }

        // ---------------------------------------------------------------- Arayüz

        private void ArayuzuOlustur()
        {
            // Liste
            _grid = new GridControl { Dock = DockStyle.Fill };
            _gorunum = new GridView(_grid);
            _grid.MainView = _gorunum;
            _grid.ViewCollection.Add(_gorunum);

            // Salt okunur liste: düzenleme sağ paneldeki alandan yapılır
            GridYardimci.OkunurListeYap(_gorunum);
            _gorunum.OptionsFind.FindNullPrompt = "Kategori ara...";

            _gorunum.Columns.AddField("Id");   // gizli; satırı bulmak için gerekli
            _gorunum.Columns.AddVisible("Ad", "Kategori Adı");
            _gorunum.Columns.AddVisible("AracSayisi", "Araç Sayısı");

            _gorunum.FocusedRowChanged += (s, e) => SeciliSatiriPaneleDoldur();

            // Düzenleme paneli
            _panel = new LayoutControl { Dock = DockStyle.Right, Width = 320 };
            _adEdit = new TextEdit();
            _adEdit.Properties.MaxLength = 50;

            _yeniDugme = Dugme("Yeni", Simgeler.Yeni, YeniKayit);
            _ekleDugme = Dugme("Ekle", Simgeler.Ekle, Ekle);
            _guncelleDugme = Dugme("Güncelle", Simgeler.Guncelle, Guncelle);
            _silDugme = Dugme("Sil", Simgeler.Sil, Sil);
            DugmeyiOneCikar(_ekleDugme);
            DugmeyiOneCikar(_guncelleDugme);

            _panel.BeginUpdate();
            try
            {
                _panel.AddItem("Kategori Adı", _adEdit);
                foreach (var dugme in new[] { _yeniDugme, _ekleDugme, _guncelleDugme, _silDugme })
                    _panel.AddItem(string.Empty, dugme).TextVisible = false;
            }
            finally
            {
                _panel.EndUpdate();
            }

            // Fill olan grid önce, sağa yaslı panel sonra eklenir
            Controls.Add(_grid);
            Controls.Add(_panel);

            // Alt formlar Araçlar ekranında kategori ekleyip silebilir; dönünce listeyi tazele
            Activated += (s, e) =>
            {
                string yazilan = _adEdit.Text;   // kullanıcının yazdığı ad kaybolmasın
                ListeyiYenile(_seciliId);
                _adEdit.Text = yazilan;
            };
        }

        private static SimpleButton Dugme(string yazi, string simge, Action tiklandiginda)
        {
            var dugme = new SimpleButton { Text = yazi };
            dugme.ImageOptions.SvgImage = Simgeler.Al(simge);
            dugme.ImageOptions.SvgImageSize = new Size(20, 20);
            dugme.Click += (s, e) => tiklandiginda();
            return dugme;
        }

        // Ana işlem düğmelerini (Ekle/Güncelle) renkli ve kalın yazıyla öne çıkarır
        private static void DugmeyiOneCikar(SimpleButton dugme)
        {
            dugme.Appearance.BackColor = Color.SeaGreen;
            dugme.Appearance.ForeColor = Color.White;
            dugme.Appearance.Font = new Font(dugme.Font, FontStyle.Bold);
            dugme.Appearance.Options.UseBackColor = true;
            dugme.Appearance.Options.UseForeColor = true;
            dugme.Appearance.Options.UseFont = true;
        }

        // ---------------------------------------------------------------- Liste ve panel

        /// <summary>Listeyi servisten çeker; verilen Id'li satırı seçer (null ise yeni kayıt moduna geçer).</summary>
        private void ListeyiYenile(int? odaklanacakId)
        {
            try
            {
                _grid.DataSource = _kategoriServisi.OzetListele();
                GridYardimci.SutunlariSigdir(_gorunum);   // sütun genişlikleri içeriğe göre ayarlanır
            }
            catch (Exception ex)
            {
                HataGoster("Kategoriler yüklenirken bir hata oluştu:\n" + ex.Message);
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

            YeniKayit();
        }

        private void SeciliSatiriPaneleDoldur()
        {
            if (_gorunum.GetFocusedRow() is not KategoriOzeti ozet)
                return;

            _seciliId = ozet.Id;
            _adEdit.Text = ozet.Ad;
            ButonDurumunuAyarla();
        }

        private void YeniKayit()
        {
            _gorunum.FocusedRowHandle = GridControl.InvalidRowHandle;
            _seciliId = null;
            _adEdit.Text = string.Empty;
            ButonDurumunuAyarla();
            _adEdit.Focus();
        }

        // Yeni kayıtta sadece "Ekle", seçili kayıtta "Güncelle" ve "Sil" açık olur
        private void ButonDurumunuAyarla()
        {
            bool secili = _seciliId != null;
            _ekleDugme.Enabled = !secili;
            _guncelleDugme.Enabled = secili;
            _silDugme.Enabled = secili;
        }

        // ---------------------------------------------------------------- Ekle / Güncelle / Sil

        private void Ekle()
        {
            try
            {
                // Ad boşsa setter ArgumentException fırlatır
                var kategori = new Kategori { Ad = _adEdit.Text };
                _kategoriServisi.Ekle(kategori);

                ListeyiYenile(kategori.Id);
                XtraMessageBox.Show("Kategori eklendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                HataGoster("Kategori eklenirken beklenmeyen bir hata oluştu:\n" + ex.Message);
            }
        }

        private void Guncelle()
        {
            if (_seciliId == null)
            {
                UyariGoster("Güncellemek için listeden bir kategori seçin.");
                return;
            }

            try
            {
                // Önce geçici nesneyle doğrula; gerçek kayda hatalı değer yazılmasın
                string yeniAd = new Kategori { Ad = _adEdit.Text }.Ad;

                Kategori mevcut = _kategoriServisi.Getir(_seciliId.Value)
                    ?? throw new IsKuraliException("Kategori bulunamadı. Liste yenilenecek.");
                mevcut.Ad = yeniAd;
                _kategoriServisi.Guncelle(mevcut);

                ListeyiYenile(mevcut.Id);
                XtraMessageBox.Show("Kategori güncellendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (IsKuraliException ex)
            {
                UyariGoster(ex.Message);
                ListeyiYenile(_seciliId);   // geri alınan kaydı listede doğru göster
            }
            catch (ArgumentException ex)
            {
                UyariGoster(ex.Message);
            }
            catch (Exception ex)
            {
                HataGoster("Kategori güncellenirken beklenmeyen bir hata oluştu:\n" + ex.Message);
            }
        }

        private void Sil()
        {
            if (_seciliId == null)
            {
                UyariGoster("Silmek için listeden bir kategori seçin.");
                return;
            }

            var onay = XtraMessageBox.Show(
                "Seçili kategori silinecek. Emin misiniz?", "Silme Onayı",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (onay != DialogResult.Yes)
                return;

            try
            {
                _kategoriServisi.Sil(_seciliId.Value);   // araç bağlıysa IsKuraliException fırlatır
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
                HataGoster("Kategori silinirken beklenmeyen bir hata oluştu:\n" + ex.Message);
            }
        }

        // ---------------------------------------------------------------- Mesajlar

        private static void UyariGoster(string mesaj) =>
            XtraMessageBox.Show(mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        private static void HataGoster(string mesaj) =>
            XtraMessageBox.Show(mesaj, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
