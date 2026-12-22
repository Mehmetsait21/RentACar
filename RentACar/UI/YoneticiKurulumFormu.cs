using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using RentACar.Business;

namespace RentACar.UI
{
    /// <summary>
    /// İlk kurulum: veritabanında hiç yönetici yoksa açılışta gösterilir.
    /// Kullanıcı adı ve parola (en az 8 karakter, iki kez) istenir; parola özetlenerek saklanır.
    /// </summary>
    public class YoneticiKurulumFormu : XtraForm
    {
        private readonly OturumServisi _servis = new();

        private TextEdit _kullaniciAdiEdit = null!;
        private TextEdit _parolaEdit = null!;
        private TextEdit _parolaTekrarEdit = null!;

        /// <summary>Oluşturulan yönetici oturumu (iptal edilirse null).</summary>
        public IOturum? Oturum { get; private set; }

        public YoneticiKurulumFormu()
        {
            Text = "İlk Kurulum";
            Icon = UygulamaSimgesi.Al();   // pencere ve görev çubuğu simgesi
            ClientSize = new Size(480, 520);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            ArayuzuOlustur();
        }

        private void ArayuzuOlustur()
        {
            // Üst başlık alanı
            var baslik = new LabelControl
            {
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.None,
                Height = 120,
                AllowHtmlString = true,
                Text = $"<size=22><b>TAYŞİ</b> <color={ColorTranslator.ToHtml(Tema.Altin)}>rent a car</color></size><br><br>" +
                       "<size=15><b>Yönetici Hesabı Oluştur</b></size><br>" +
                       $"<size=10><color={ColorTranslator.ToHtml(Tema.SolukYazi)}>Uygulamayı ilk kez açıyorsunuz. Devam etmek için bir yönetici hesabı oluşturun.</color></size>"
            };
            baslik.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            baslik.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            baslik.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            _kullaniciAdiEdit = new TextEdit();
            _kullaniciAdiEdit.Properties.NullValuePrompt = "Örn. yonetici";
            _kullaniciAdiEdit.Properties.NullValuePromptShowForEmptyValue = true;
            _kullaniciAdiEdit.Properties.MaxLength = 100;
            _parolaEdit = FormYardimci.ParolaEditoru("En az 8 karakter");
            _parolaTekrarEdit = FormYardimci.ParolaEditoru("Parolayı tekrar yazın");

            var panel = new LayoutControl { Dock = DockStyle.Fill };
            panel.BeginUpdate();
            try
            {
                panel.AddItem("Kullanıcı Adı", _kullaniciAdiEdit);
                panel.AddItem("Parola", _parolaEdit);
                panel.AddItem("Parola (Tekrar)", _parolaTekrarEdit);
            }
            finally
            {
                panel.EndUpdate();
            }

            var olustur = FormYardimci.Dugme("Hesabı Oluştur", Simgeler.Baslat, Olustur);
            olustur.Dock = DockStyle.Fill;
            FormYardimci.DugmeyiOneCikar(olustur);

            var iptal = FormYardimci.Dugme("Çıkış", Simgeler.Iptal, () => Close());
            iptal.Dock = DockStyle.Left;
            iptal.Width = 110;

            var alt = new Panel { Dock = DockStyle.Bottom, Height = 64, Padding = new Padding(16, 10, 16, 12) };
            var bosluk = new Panel { Dock = DockStyle.Left, Width = 10 };
            alt.Controls.Add(olustur);
            alt.Controls.Add(bosluk);
            alt.Controls.Add(iptal);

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
                Oturum = _servis.IlkYoneticiOlustur(_kullaniciAdiEdit.Text, _parolaEdit.Text, _parolaTekrarEdit.Text);
                DialogResult = DialogResult.OK;
            }
            catch (IsKuraliException ex)
            {
                FormYardimci.UyariGoster(ex.Message);   // ör. parola çok kısa, parolalar aynı değil
            }
            catch (ArgumentException ex)
            {
                FormYardimci.UyariGoster(ex.Message);   // ör. kullanıcı adı boş
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Yönetici hesabı oluşturulurken bir hata oluştu:\n" + ex.Message);
            }
        }
    }
}
