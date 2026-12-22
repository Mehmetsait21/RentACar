using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Yeni araç ekleme ve araç düzenleme penceresi (modal XtraForm). Silme de buradan yapılır.
    /// Doğrulama Arac entity'sinin property set blokları ve AracServisi'ndeki iş kurallarıyla yapılır;
    /// hatalar Türkçe olarak XtraMessageBox ile gösterilir.
    /// </summary>
    public class AracDuzenleFormu : XtraForm
    {
        private readonly AracServisi _aracServisi = new();
        private readonly KategoriServisi _kategoriServisi = new();

        // Düzenlenen aracın Id'si; null ise yeni araç ekleniyor
        private readonly int? _aracId;

        private PictureEdit _foto = null!;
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
        private SimpleButton _kaydetDugme = null!;
        private SimpleButton _silDugme = null!;
        private LayoutControlItem _uyariOgesi = null!;

        /// <summary>Kaydedilen (ya da düzenlenen) aracın Id'si; liste bu araca odaklanır.</summary>
        public int? KayitliId { get; private set; }

        /// <summary>Kayıt eklendi, güncellendi veya silindiyse true (liste yenilenmeli).</summary>
        public bool Degisti { get; private set; }

        public AracDuzenleFormu(int? aracId)
        {
            _aracId = aracId;

            Text = aracId == null ? "Yeni Araç" : "Araç Düzenle";
            ClientSize = new Size(460, 700);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;

            ArayuzuOlustur();
            Olcek.Uygula(this);
            PencereYerlesimi.EkranaSigdir(this);
            KategorileriYukle();

            if (aracId == null)
                YeniAracHazirla();
            else
                AraciYukle(aracId.Value);
        }

        // ---------------------------------------------------------------- Arayüz

        private void ArayuzuOlustur()
        {
            _foto = new PictureEdit { Height = 150 };
            _foto.Properties.SizeMode = PictureSizeMode.Zoom;
            _foto.Properties.ShowMenu = false;
            _foto.Properties.ReadOnly = true;
            _foto.Properties.NullText = " ";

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

            _yakitEdit = EnumEditoru(Enum.GetValues<YakitTipi>(), EnumYardimci.Metin);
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

            var panel = new LayoutControl { Dock = DockStyle.Fill };
            panel.BeginUpdate();
            try
            {
                var fotoOgesi = panel.AddItem(string.Empty, _foto);
                fotoOgesi.TextVisible = false;
                fotoOgesi.SizeConstraintsType = SizeConstraintsType.Custom;

                panel.AddItem("Plaka", _plakaEdit);
                panel.AddItem("Marka", _markaEdit);
                panel.AddItem("Model", _modelEdit);
                panel.AddItem("Yıl", _yilEdit);
                panel.AddItem("Kategori", _kategoriEdit);
                panel.AddItem("Yakıt", _yakitEdit);
                panel.AddItem("Vites", _vitesEdit);
                panel.AddItem("Durum", _durumEdit);
                panel.AddItem("Günlük Ücret (₺)", _ucretEdit);
                panel.AddItem("Kilometre", _kmEdit);

                // Kiradaki araç için bilgi yazısı (sadece o durumda görünür)
                var uyari = new LabelControl
                {
                    Text = "Bu araç şu an kirada. Teslim alınana kadar düzenlenemez ve silinemez.",
                    Appearance = { ForeColor = Tema.Uyari },
                    AutoSizeMode = LabelAutoSizeMode.Vertical
                };
                _uyariOgesi = panel.AddItem(string.Empty, uyari);
                _uyariOgesi.TextVisible = false;
                _uyariOgesi.Visibility = DevExpress.XtraLayout.Utils.LayoutVisibility.Never;
            }
            finally
            {
                panel.EndUpdate();
            }

            // Alt düğme şeridi: Sil (solda), Vazgeç ve Kaydet (sağda)
            var alt = new Panel { Dock = DockStyle.Bottom, Height = 64, Padding = new Padding(16, 10, 16, 12) };

            _kaydetDugme = FormYardimci.Dugme("Kaydet", Simgeler.Kaydet, Kaydet);
            _kaydetDugme.Dock = DockStyle.Right;
            _kaydetDugme.Width = 130;
            FormYardimci.DugmeyiOneCikar(_kaydetDugme);

            var vazgec = FormYardimci.Dugme("Vazgeç", Simgeler.Iptal, () => Close());
            vazgec.Dock = DockStyle.Right;
            vazgec.Width = 120;

            _silDugme = FormYardimci.Dugme("Sil", Simgeler.Sil, Sil);
            _silDugme.Dock = DockStyle.Left;
            _silDugme.Width = 110;
            _silDugme.Visible = _aracId != null;   // yeni araçta silinecek bir şey yok

            // Kenara yaslananlar: sağdakiler arasına boşluk için ayraç
            var ayrac = new Panel { Dock = DockStyle.Right, Width = 10 };
            alt.Controls.Add(_silDugme);
            alt.Controls.Add(vazgec);
            alt.Controls.Add(ayrac);
            alt.Controls.Add(_kaydetDugme);

            // Fill olan önce, kenara yaslanan sonra eklenir
            Controls.Add(panel);
            Controls.Add(alt);

            AcceptButton = _kaydetDugme;
        }

        private static SpinEdit SayiEditoru(decimal enAz, decimal enCok, bool ondalikli)
        {
            var edit = new SpinEdit();
            edit.Properties.MinValue = enAz;
            edit.Properties.MaxValue = enCok;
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

        // ---------------------------------------------------------------- Veri yükleme

        private void KategorileriYukle()
        {
            try
            {
                _kategoriEdit.Properties.DataSource = _kategoriServisi.Listele();
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Kategoriler yüklenirken bir hata oluştu:\n" + ex.Message);
            }
        }

        // Yeni araç: alanlar varsayılan değerlerle başlar
        private void YeniAracHazirla()
        {
            _yilEdit.Value = DateTime.Now.Year;
            _kategoriEdit.EditValue = null;
            _yakitEdit.EditValue = YakitTipi.Benzin;
            _vitesEdit.EditValue = VitesTipi.Manuel;
            _ucretEdit.Value = 0;
            _kmEdit.Value = 0;
            _durumEdit.EditValue = AracDurumu.Musait;
        }

        // Düzenleme: araç veritabanından okunup alanlara yazılır
        private void AraciYukle(int id)
        {
            try
            {
                Arac arac = _aracServisi.Getir(id) ?? throw new IsKuraliException("Araç bulunamadı.");

                _foto.Image = AracFotografi.Getir(arac.Plaka);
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
                // Kirada sadece bilgi olarak gösterilir, seçilemez
                var durumlar = kirada
                    ? Enum.GetValues<AracDurumu>()
                    : new[] { AracDurumu.Musait, AracDurumu.Bakimda };
                EnumYardimci.Doldur(_durumEdit.Properties, durumlar, EnumYardimci.Metin);
                _durumEdit.EditValue = arac.Durum;

                DuzenlemeKilidiniAyarla(kirada);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Araç bilgileri yüklenirken bir hata oluştu:\n" + ex.Message);
                BeginInvoke(() => Close());
            }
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

        // ---------------------------------------------------------------- Kaydet / Sil

        /// <summary>
        /// Paneldeki değerlerden yeni bir Arac nesnesi oluşturur.
        /// Entity'nin property set blokları doğrulama yapar; hatalıysa ArgumentException fırlatır.
        /// Veritabanındaki gerçek nesneye dokunmadan önce doğrulamak için geçici nesne kullanılır.
        /// </summary>
        private Arac FormdanAracOlustur()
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
                Arac girilen = FormdanAracOlustur();   // alanlar burada doğrulanır

                if (_aracId == null)
                {
                    _aracServisi.Ekle(girilen);
                    KayitliId = girilen.Id;
                }
                else
                {
                    Arac mevcut = _aracServisi.Getir(_aracId.Value)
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
                    KayitliId = mevcut.Id;
                }

                Degisti = true;
                XtraMessageBox.Show("Araç kaydedildi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Close();
            }
            catch (IsKuraliException ex)
            {
                // İş kuralı ihlali (ör. aynı plaka var): pencere açık kalır, kullanıcı düzeltir
                FormYardimci.UyariGoster(ex.Message);
            }
            catch (ArgumentException ex)
            {
                // Entity doğrulaması (ör. boş plaka, negatif ücret)
                FormYardimci.UyariGoster(ex.Message);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Araç kaydedilirken beklenmeyen bir hata oluştu:\n" + ex.Message);
            }
        }

        private void Sil()
        {
            if (_aracId == null)
                return;

            var onay = XtraMessageBox.Show(
                "Bu araç silinecek. Emin misiniz?", "Silme Onayı",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (onay != DialogResult.Yes)
                return;

            try
            {
                _aracServisi.Sil(_aracId.Value);
                KayitliId = null;
                Degisti = true;
                Close();
            }
            catch (IsKuraliException ex)
            {
                FormYardimci.UyariGoster(ex.Message);
            }
            catch (ArgumentException ex)
            {
                FormYardimci.UyariGoster(ex.Message);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Araç silinirken beklenmeyen bir hata oluştu:\n" + ex.Message);
            }
        }
    }
}
