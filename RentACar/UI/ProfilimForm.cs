using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Müşterinin kendi bilgileri. Kimlik, ehliyet ve e-posta (giriş adı) değiştirilemez;
    /// sadece telefon numarası güncellenebilir (doğrulama Musteri entity'sindedir).
    /// </summary>
    public class ProfilimForm : XtraForm, ISayfa
    {
        private readonly MusteriServisi _servis = new();
        private readonly IOturum _oturum;

        private TextEdit _adSoyad = null!;
        private TextEdit _tc = null!;
        private TextEdit _eposta = null!;
        private TextEdit _ehliyetNo = null!;
        private TextEdit _ehliyetTarihi = null!;
        private TextEdit _telefon = null!;

        public ProfilimForm(IOturum oturum)
        {
            _oturum = oturum;
            Text = "Profilim";

            _adSoyad = Salt(); _tc = Salt(); _eposta = Salt(); _ehliyetNo = Salt(); _ehliyetTarihi = Salt();
            _telefon = new TextEdit();
            _telefon.Properties.MaxLength = 20;

            var panel = new LayoutControl { Dock = DockStyle.Fill };
            panel.BeginUpdate();
            try
            {
                panel.AddItem("Ad Soyad", _adSoyad);
                panel.AddItem("TC Kimlik No", _tc);
                panel.AddItem("E-posta (giriş adınız)", _eposta);
                panel.AddItem("Ehliyet No", _ehliyetNo);
                panel.AddItem("Ehliyet Tarihi", _ehliyetTarihi);
                panel.AddItem("Telefon", _telefon);
                var kaydet = FormYardimci.Dugme("Telefonu Güncelle", Simgeler.Kaydet, Kaydet);
                FormYardimci.DugmeyiOneCikar(kaydet);
                panel.AddItem(string.Empty, kaydet).TextVisible = false;
            }
            finally
            {
                panel.EndUpdate();
            }

            var baslik = new LabelControl
            {
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.None,
                Height = 64,
                Padding = new Padding(20, 0, 0, 0),
                Text = "Profilim"
            };
            baslik.Appearance.Font = Tema.Baslik(20F);
            baslik.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

            var kap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 0, 20, 20), MaximumSize = new Size(700, 0) };
            kap.Controls.Add(panel);
            Controls.Add(kap);
            Controls.Add(baslik);

            Yukle();
        }

        public void SayfaGosterildi() => Yukle();

        private static TextEdit Salt()
        {
            var edit = new TextEdit();
            edit.Properties.ReadOnly = true;
            return edit;
        }

        private void Yukle()
        {
            try
            {
                if (_oturum.MusteriId is not int id) return;
                Musteri m = _servis.Getir(id) ?? throw new IsKuraliException("Müşteri kaydınız bulunamadı.");
                _adSoyad.Text = m.AdSoyad;
                _tc.Text = m.TCKimlikNo;
                _eposta.Text = m.Eposta ?? string.Empty;
                _ehliyetNo.Text = m.EhliyetNo;
                _ehliyetTarihi.Text = m.EhliyetTarihi.ToString("dd.MM.yyyy");
                _telefon.Text = m.Telefon;
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Profil bilgileri yüklenirken bir hata oluştu:\n" + ex.Message);
            }
        }

        private void Kaydet()
        {
            try
            {
                if (_oturum.MusteriId is not int id) return;
                Musteri m = _servis.Getir(id) ?? throw new IsKuraliException("Müşteri kaydınız bulunamadı.");
                m.Telefon = _telefon.Text;   // set bloğu telefonu doğrular
                _servis.Guncelle(m);
                FormYardimci.BilgiGoster("Telefon numaranız güncellendi.");
            }
            catch (IsKuraliException ex) { FormYardimci.UyariGoster(ex.Message); Yukle(); }
            catch (ArgumentException ex) { FormYardimci.UyariGoster(ex.Message); Yukle(); }
            catch (Exception ex) { FormYardimci.HataGoster("Telefon güncellenirken bir hata oluştu:\n" + ex.Message); }
        }
    }
}
