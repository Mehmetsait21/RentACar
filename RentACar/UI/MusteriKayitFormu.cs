using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraLayout;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Müşteri hesabı oluşturma formu: kişisel bilgiler, ehliyet bilgileri ve parola.
    /// Musteri ve Kullanici kayıtları OturumServisi tarafından birlikte (transaction ile) oluşturulur.
    /// </summary>
    public class MusteriKayitFormu : XtraForm
    {
        private readonly OturumServisi _servis = new();

        private TextEdit _adEdit = null!;
        private TextEdit _soyadEdit = null!;
        private TextEdit _tcEdit = null!;
        private TextEdit _telefonEdit = null!;
        private TextEdit _epostaEdit = null!;
        private TextEdit _ehliyetNoEdit = null!;
        private DateEdit _ehliyetTarihiEdit = null!;
        private TextEdit _parolaEdit = null!;
        private TextEdit _parolaTekrarEdit = null!;

        /// <summary>Hesap oluşturulunca açılan oturum (iptal edilirse null).</summary>
        public IOturum? Oturum { get; private set; }

        public MusteriKayitFormu()
        {
            Text = "Hesap Oluştur";
            Icon = UygulamaSimgesi.Al();   // pencere ve görev çubuğu simgesi
            ClientSize = new Size(480, 690);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;

            ArayuzuOlustur();
        }

        private void ArayuzuOlustur()
        {
            var baslik = new LabelControl
            {
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.None,
                Height = 78,
                AllowHtmlString = true,
                Text = "<size=17><b>Müşteri Hesabı Oluştur</b></size><br>" +
                       $"<size=10><color={ColorTranslator.ToHtml(Tema.SolukYazi)}>Bilgileriniz araç kiralarken kullanılır.</color></size>"
            };
            baslik.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            baslik.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

            _adEdit = new TextEdit();
            _soyadEdit = new TextEdit();
            _tcEdit = new TextEdit();
            _tcEdit.Properties.MaxLength = 11;
            _tcEdit.Properties.Mask.MaskType = DevExpress.XtraEditors.Mask.MaskType.RegEx;
            _tcEdit.Properties.Mask.EditMask = "\\d{0,11}";   // sadece rakam
            _telefonEdit = new TextEdit();
            _telefonEdit.Properties.NullValuePrompt = "05xx xxx xx xx";
            _telefonEdit.Properties.NullValuePromptShowForEmptyValue = true;
            _telefonEdit.Properties.MaxLength = 20;
            _epostaEdit = new TextEdit();
            _epostaEdit.Properties.NullValuePrompt = "Giriş yaparken kullanacaksınız";
            _epostaEdit.Properties.NullValuePromptShowForEmptyValue = true;
            _epostaEdit.Properties.MaxLength = 100;
            _ehliyetNoEdit = new TextEdit();
            _ehliyetNoEdit.Properties.MaxLength = 20;
            _ehliyetTarihiEdit = new DateEdit { EditValue = null };
            _ehliyetTarihiEdit.Properties.MaxValue = DateTime.Today;
            _ehliyetTarihiEdit.Properties.NullText = "Ehliyet alış tarihi";
            _parolaEdit = FormYardimci.ParolaEditoru("En az 8 karakter");
            _parolaTekrarEdit = FormYardimci.ParolaEditoru("Parolayı tekrar yazın");

            var panel = new LayoutControl { Dock = DockStyle.Fill };
            panel.BeginUpdate();
            try
            {
                panel.AddItem("Ad", _adEdit);
                panel.AddItem("Soyad", _soyadEdit);
                panel.AddItem("TC Kimlik No", _tcEdit);
                panel.AddItem("Telefon", _telefonEdit);
                panel.AddItem("E-posta", _epostaEdit);
                panel.AddItem("Ehliyet No", _ehliyetNoEdit);
                panel.AddItem("Ehliyet Tarihi", _ehliyetTarihiEdit);
                panel.AddItem("Parola", _parolaEdit);
                panel.AddItem("Parola (Tekrar)", _parolaTekrarEdit);
            }
            finally
            {
                panel.EndUpdate();
            }

            var olustur = FormYardimci.Dugme("Hesap Oluştur", Simgeler.Baslat, Olustur);
            olustur.Dock = DockStyle.Fill;
            FormYardimci.DugmeyiOneCikar(olustur);

            var vazgec = FormYardimci.Dugme("Vazgeç", Simgeler.Iptal, () => Close());
            vazgec.Dock = DockStyle.Left;
            vazgec.Width = 110;

            var alt = new Panel { Dock = DockStyle.Bottom, Height = 64, Padding = new Padding(16, 10, 16, 12) };
            var bosluk = new Panel { Dock = DockStyle.Left, Width = 10 };
            alt.Controls.Add(olustur);
            alt.Controls.Add(bosluk);
            alt.Controls.Add(vazgec);

            // Fill olan önce, kenara yaslananlar sonra eklenir
            Controls.Add(panel);
            Controls.Add(baslik);
            Controls.Add(alt);
            AcceptButton = olustur;
            Olcek.Uygula(this);
            PencereYerlesimi.EkranaSigdir(this);
        }

        private void Olustur()
        {
            try
            {
                if (_ehliyetTarihiEdit.EditValue is not DateTime ehliyetTarihi)
                    throw new IsKuraliException("Lütfen ehliyet tarihinizi seçin.");

                // Property set blokları alanları doğrular (boş ad, hatalı TC, geçersiz e-posta vb. ArgumentException fırlatır)
                var musteri = new Musteri
                {
                    Ad = _adEdit.Text,
                    Soyad = _soyadEdit.Text,
                    TCKimlikNo = _tcEdit.Text,
                    Telefon = _telefonEdit.Text,
                    Eposta = _epostaEdit.Text,
                    EhliyetNo = _ehliyetNoEdit.Text,
                    EhliyetTarihi = ehliyetTarihi
                };

                Oturum = _servis.MusteriKaydet(musteri, _parolaEdit.Text, _parolaTekrarEdit.Text);
                FormYardimci.BilgiGoster("Hesabınız oluşturuldu. Hoş geldiniz!");
                DialogResult = DialogResult.OK;
            }
            catch (IsKuraliException ex)
            {
                FormYardimci.UyariGoster(ex.Message);   // ör. e-posta kayıtlı, parolalar farklı
            }
            catch (ArgumentException ex)
            {
                FormYardimci.UyariGoster(ex.Message);   // alan doğrulama hataları
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Hesap oluşturulurken bir hata oluştu:\n" + ex.Message);
            }
        }
    }
}
