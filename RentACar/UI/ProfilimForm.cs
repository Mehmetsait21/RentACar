using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Müşterinin kendi sayfası: bilgilerini görüntüler/düzenler ve parolasını değiştirir.
    /// TC kimlik no ve e-posta (giriş adı) değiştirilemez; diğer alanlar Musteri entity'sinin doğrulamalarından geçer.
    /// </summary>
    public class ProfilimForm : XtraForm, ISayfa
    {
        private readonly MusteriServisi _servis = new();
        private readonly OturumServisi _oturumServisi = new();
        private readonly IOturum _oturum;

        private TextEdit _tc = null!;
        private TextEdit _eposta = null!;
        private TextEdit _ad = null!;
        private TextEdit _soyad = null!;
        private TextEdit _telefon = null!;
        private TextEdit _ehliyetNo = null!;
        private DateEdit _ehliyetTarihi = null!;
        private TextEdit _eskiParola = null!;
        private TextEdit _yeniParola = null!;
        private TextEdit _yeniParolaTekrar = null!;

        public ProfilimForm(IOturum oturum)
        {
            _oturum = oturum;
            Text = "Profilim";

            var baslik = new LabelControl
            {
                Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 64,
                Padding = new Padding(24, 0, 0, 0), Text = "Profilim"
            };
            baslik.Appearance.Font = Tema.Baslik(20F);
            baslik.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

            var kaydirma = new XtraScrollableControl { Dock = DockStyle.Fill, AutoScroll = true };
            // Dock=Top bölümler ters sırayla dizilir; toplam yükseklik kaydırma için bildirilir
            kaydirma.Controls.Add(Bolum(ParolaGrubu(), 330));
            kaydirma.Controls.Add(Bolum(BilgiGrubu(), 470));
            kaydirma.AutoScrollMinSize = new Size(0, 330 + 470);

            Controls.Add(kaydirma);
            Controls.Add(baslik);
            Yukle();
        }

        private static Panel Bolum(Control icerik, int yukseklik)
        {
            var kap = new Panel { Dock = DockStyle.Top, Height = yukseklik, Padding = new Padding(24, 6, 24, 12), MaximumSize = new Size(900, 0) };
            icerik.Dock = DockStyle.Fill;
            kap.Controls.Add(icerik);
            return kap;
        }

        public void SayfaGosterildi() => Yukle();

        // ---------------------------------------------------------------- Bilgiler

        private Control BilgiGrubu()
        {
            _tc = Salt(); _eposta = Salt();
            _ad = new TextEdit(); _soyad = new TextEdit();
            _telefon = new TextEdit(); _telefon.Properties.MaxLength = 20;
            _ehliyetNo = new TextEdit(); _ehliyetNo.Properties.MaxLength = 20;
            _ehliyetTarihi = new DateEdit();
            _ehliyetTarihi.Properties.MaxValue = DateTime.Today;

            var grup = new GroupControl { Text = "Kişisel Bilgilerim" };
            var panel = new LayoutControl { Dock = DockStyle.Fill };
            panel.BeginUpdate();
            try
            {
                panel.AddItem("TC Kimlik No", _tc);
                panel.AddItem("E-posta (giriş adınız)", _eposta);
                panel.AddItem("Ad", _ad);
                panel.AddItem("Soyad", _soyad);
                panel.AddItem("Telefon", _telefon);
                panel.AddItem("Ehliyet No", _ehliyetNo);
                panel.AddItem("Ehliyet Tarihi", _ehliyetTarihi);
                var kaydet = FormYardimci.Dugme("Bilgilerimi Kaydet", Simgeler.Kaydet, Kaydet);
                FormYardimci.DugmeyiOneCikar(kaydet);
                panel.AddItem(string.Empty, kaydet).TextVisible = false;
            }
            finally
            {
                panel.EndUpdate();
            }
            grup.Controls.Add(panel);
            return grup;
        }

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
                _tc.Text = m.TCKimlikNo;
                _eposta.Text = m.Eposta ?? string.Empty;
                _ad.Text = m.Ad;
                _soyad.Text = m.Soyad;
                _telefon.Text = m.Telefon;
                _ehliyetNo.Text = m.EhliyetNo;
                _ehliyetTarihi.EditValue = m.EhliyetTarihi;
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
                if (_ehliyetTarihi.EditValue is not DateTime ehliyetTarihi)
                    throw new IsKuraliException("Lütfen ehliyet tarihinizi seçin.");

                // Property set blokları alanları doğrular; hatalı değerde ArgumentException fırlatılır
                m.Ad = _ad.Text;
                m.Soyad = _soyad.Text;
                m.Telefon = _telefon.Text;
                m.EhliyetNo = _ehliyetNo.Text;
                m.EhliyetTarihi = ehliyetTarihi;
                _servis.Guncelle(m);
                FormYardimci.BilgiGoster("Bilgileriniz güncellendi.");
            }
            catch (IsKuraliException ex) { FormYardimci.UyariGoster(ex.Message); Yukle(); }
            catch (ArgumentException ex) { FormYardimci.UyariGoster(ex.Message); Yukle(); }   // hatalı alan: eski değerler geri gelir
            catch (Exception ex) { FormYardimci.HataGoster("Bilgiler kaydedilirken bir hata oluştu:\n" + ex.Message); }
        }

        // ---------------------------------------------------------------- Parola

        private Control ParolaGrubu()
        {
            _eskiParola = FormYardimci.ParolaEditoru("Eski parolanız");
            _yeniParola = FormYardimci.ParolaEditoru("En az 8 karakter");
            _yeniParolaTekrar = FormYardimci.ParolaEditoru("Yeni parolayı tekrar yazın");

            var grup = new GroupControl { Text = "Parolamı Değiştir" };
            var panel = new LayoutControl { Dock = DockStyle.Fill };
            panel.BeginUpdate();
            try
            {
                panel.AddItem("Eski Parola", _eskiParola);
                panel.AddItem("Yeni Parola", _yeniParola);
                panel.AddItem("Yeni Parola (Tekrar)", _yeniParolaTekrar);
                var degistir = FormYardimci.Dugme("Parolamı Değiştir", Simgeler.Guncelle, ParolaDegistir);
                FormYardimci.DugmeyiOneCikar(degistir);
                panel.AddItem(string.Empty, degistir).TextVisible = false;
            }
            finally
            {
                panel.EndUpdate();
            }
            grup.Controls.Add(panel);
            return grup;
        }

        private void ParolaDegistir()
        {
            try
            {
                if (_oturum.MusteriId is not int id) return;
                _oturumServisi.ParolaDegistir(id, _eskiParola.Text, _yeniParola.Text, _yeniParolaTekrar.Text);
                _eskiParola.Text = _yeniParola.Text = _yeniParolaTekrar.Text = string.Empty;
                FormYardimci.BilgiGoster("Parolanız değiştirildi. Bir sonraki girişte yeni parolanızı kullanın.");
            }
            catch (IsKuraliException ex)
            {
                FormYardimci.UyariGoster(ex.Message);   // eski parola hatalı, kurallara uymayan yeni parola vb.
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Parola değiştirilirken bir hata oluştu:\n" + ex.Message);
            }
        }
    }
}
