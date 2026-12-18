using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Kiralama sihirbazında yöneticinin hızlıca yeni müşteri eklemesi için küçük form.
    /// (Giriş hesabı açmaz; sadece müşteri kaydı oluşturur.)
    /// </summary>
    public class MusteriHizliForm : XtraForm
    {
        private readonly MusteriServisi _servis = new();
        private TextEdit _ad = null!, _soyad = null!, _tc = null!, _telefon = null!, _ehliyetNo = null!;
        private DateEdit _ehliyetTarihi = null!, _dogumTarihi = null!;

        /// <summary>Eklenen müşteri (iptal edilirse null).</summary>
        public Musteri? Musteri { get; private set; }

        public MusteriHizliForm()
        {
            Text = "Yeni Müşteri Ekle";
            Icon = UygulamaSimgesi.Al();
            ClientSize = new Size(460, 470);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;

            _ad = new TextEdit(); _soyad = new TextEdit();
            _tc = new TextEdit(); _tc.Properties.MaxLength = 11;
            _telefon = new TextEdit(); _telefon.Properties.MaxLength = 20;
            _ehliyetNo = new TextEdit(); _ehliyetNo.Properties.MaxLength = 20;
            _ehliyetTarihi = new DateEdit(); _ehliyetTarihi.Properties.MaxValue = DateTime.Today;
            _dogumTarihi = new DateEdit(); _dogumTarihi.Properties.MaxValue = DateTime.Today.AddYears(-18);

            var panel = new LayoutControl { Dock = DockStyle.Fill };
            panel.BeginUpdate();
            try
            {
                panel.AddItem("Ad", _ad); panel.AddItem("Soyad", _soyad);
                panel.AddItem("TC Kimlik No", _tc); panel.AddItem("Telefon", _telefon);
                panel.AddItem("Doğum Tarihi", _dogumTarihi);
                panel.AddItem("Ehliyet No", _ehliyetNo); panel.AddItem("Ehliyet Tarihi", _ehliyetTarihi);
            }
            finally { panel.EndUpdate(); }

            var kaydet = FormYardimci.Dugme("Müşteriyi Ekle", Simgeler.Baslat, Kaydet);
            kaydet.Dock = DockStyle.Fill;
            FormYardimci.DugmeyiOneCikar(kaydet);
            var vazgec = FormYardimci.Dugme("Vazgeç", Simgeler.Iptal, () => Close());
            vazgec.Dock = DockStyle.Left; vazgec.Width = 110;
            var alt = new Panel { Dock = DockStyle.Bottom, Height = 62, Padding = new Padding(16, 10, 16, 12) };
            alt.Controls.Add(kaydet);
            alt.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 10 });
            alt.Controls.Add(vazgec);

            Controls.Add(panel);
            Controls.Add(alt);
            AcceptButton = kaydet;
        }

        private void Kaydet()
        {
            try
            {
                if (_ehliyetTarihi.EditValue is not DateTime ehliyet || _dogumTarihi.EditValue is not DateTime dogum)
                    throw new IsKuraliException("Lütfen doğum ve ehliyet tarihlerini seçin.");

                // Property set blokları alanları doğrular (ArgumentException)
                var m = new Musteri
                {
                    Ad = _ad.Text, Soyad = _soyad.Text, TCKimlikNo = _tc.Text, Telefon = _telefon.Text,
                    EhliyetNo = _ehliyetNo.Text, EhliyetTarihi = ehliyet, DogumTarihi = dogum
                };
                _servis.Ekle(m);
                Musteri = m;
                DialogResult = DialogResult.OK;
            }
            catch (IsKuraliException ex) { FormYardimci.UyariGoster(ex.Message); }
            catch (ArgumentException ex) { FormYardimci.UyariGoster(ex.Message); }
            catch (Exception ex) { FormYardimci.HataGoster("Müşteri eklenirken bir hata oluştu:\n" + ex.Message); }
        }
    }
}
