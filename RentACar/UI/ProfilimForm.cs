using System.Drawing;
using System.Globalization;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Müşterinin kendi sayfası: üstte avatar, ad, üyelik tarihi ve kiralama özeti; altta
    /// "Kişisel Bilgiler", "Ehliyet Bilgileri" ve "Parolamı Değiştir" kartları.
    /// TC kimlik no ve e-posta (giriş adı) değiştirilemez; doğum tarihi kayıtlıysa kilitlidir.
    /// </summary>
    public class ProfilimForm : XtraForm, ISayfa
    {
        private static readonly CultureInfo Tr = new("tr-TR");
        private static int Kenar => Olcek.Px(24);
        private static int Aralik => Olcek.Px(18);

        private readonly MusteriServisi _servis = new();
        private readonly OturumServisi _oturumServisi = new();
        private readonly IOturum _oturum;
        private readonly MusteriAlanlari _alanlar;

        private readonly XtraScrollableControl _kaydirma = new() { Dock = DockStyle.Fill };
        private readonly Panel _icerik = new() { Location = Point.Empty };
        private readonly SecimKarti _ozet = new() { Height = 148, Cursor = Cursors.Default };
        private readonly Avatar _avatar = new() { Size = new Size(104, 104), Location = new Point(24, 22), BackColor = Tema.PanelZemin };
        private readonly LabelControl _adYazisi = new() { AutoSizeMode = LabelAutoSizeMode.None, Location = new Point(150, 34), Size = new Size(420, 42) };
        private readonly LabelControl _uyelikYazisi = new() { AutoSizeMode = LabelAutoSizeMode.None, Location = new Point(150, 78), Size = new Size(420, 26) };
        private readonly LabelControl _kiralamaYazisi = SayiYazisi();
        private readonly LabelControl _harcamaYazisi = SayiYazisi();

        private readonly GroupControl _kisisel, _ehliyet, _parola;
        private TextEdit _eskiParola = null!, _yeniParola = null!, _yeniParolaTekrar = null!;

        public ProfilimForm(IOturum oturum)
        {
            _oturum = oturum;
            _alanlar = new MusteriAlanlari(this);
            Text = "Profilim";

            var baslik = new LabelControl
            {
                Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 64,
                Padding = new Padding(24, 0, 0, 0), Text = "Profilim"
            };
            baslik.Appearance.Font = Tema.Baslik(20F);
            baslik.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            OzetKartiniKur();
            _kisisel = KisiselKarti();
            _ehliyet = EhliyetKarti();
            _parola = ParolaKarti();
            _icerik.Controls.AddRange(new Control[] { _ozet, _kisisel, _ehliyet, _parola });

            // Kartların yüksekliği içeriklerinden hesaplanır (Yerlestir); sabit/kısıtlı boyut kullanılmaz
            _kaydirma.Controls.Add(_icerik);
            _kaydirma.Resize += (s, e) => Yerlestir();

            Controls.Add(_kaydirma);
            Controls.Add(baslik);
            Olcek.Uygula(this);
        }

        // Sayfa her gösterildiğinde (ilk açılış dahil) bilgiler yeniden okunur
        public void SayfaGosterildi() => Yukle();

        // ---------------------------------------------------------------- Yerleşim

        // Geniş pencerede kişisel bilgiler solda, ehliyet ve parola sağda; dar pencerede hepsi alt alta
        private void Yerlestir()
        {
            int genislik = Math.Min(_kaydirma.ClientSize.Width, Olcek.Px(1240));   // çok geniş ekranda alanlar aşırı uzamaz
            if (genislik < 300) return;
            int w = genislik - 2 * Kenar;
            bool ikiSutun = w >= Olcek.Px(860);
            int kart = ikiSutun ? (w - Aralik) / 2 : w;

            _icerik.SuspendLayout();
            _ozet.SetBounds(Kenar, Olcek.Px(4), w, _ozet.Height);
            int sagX = _ozet.Width - Olcek.Px(200), ustY = Olcek.Px(36), sayiW = Olcek.Px(184), sayiH = Olcek.Px(78);
            _harcamaYazisi.SetBounds(sagX, ustY, sayiW, sayiH);
            _kiralamaYazisi.SetBounds(sagX - Olcek.Px(190), ustY, sayiW, sayiH);
            _adYazisi.Width = _uyelikYazisi.Width = Math.Max(Olcek.Px(120), _kiralamaYazisi.Left - _adYazisi.Left - Olcek.Px(8));

            int y = _ozet.Bottom + Aralik;
            _kisisel.SetBounds(Kenar, y, kart, KartYuksekligi(_kisisel, kart));
            int x = ikiSutun ? Kenar + kart + Aralik : Kenar;
            int y2 = ikiSutun ? y : _kisisel.Bottom + Aralik;
            _ehliyet.SetBounds(x, y2, kart, KartYuksekligi(_ehliyet, kart));
            _parola.SetBounds(x, _ehliyet.Bottom + Aralik, kart, KartYuksekligi(_parola, kart));

            _icerik.Size = new Size(genislik, Math.Max(_kisisel.Bottom, _parola.Bottom) + Kenar);
            _icerik.ResumeLayout(true);
        }

        // Karttaki LayoutControl'ün istediği yükseklik + başlık payı
        private static int KartYuksekligi(GroupControl kart, int genislik)
        {
            var duzen = (LayoutControl)kart.Controls[0];
            return duzen.Root.MinSize.Height + (kart.Height - kart.DisplayRectangle.Height) + Olcek.Px(8);
        }

        // ---------------------------------------------------------------- Üst özet

        private void OzetKartiniKur()
        {
            _adYazisi.Appearance.Font = Tema.Baslik(20F);
            _adYazisi.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;
            _uyelikYazisi.Appearance.Font = Tema.Yazi(10.5F);
            _uyelikYazisi.Appearance.ForeColor = Tema.SolukYazi;
            foreach (Control c in new Control[] { _avatar, _adYazisi, _uyelikYazisi, _kiralamaYazisi, _harcamaYazisi })
            {
                if (c is LabelControl l) l.Appearance.BackColor = Tema.PanelZemin;
                _ozet.Controls.Add(c);
            }
        }

        private static LabelControl SayiYazisi()
        {
            var yazi = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true, Size = new Size(184, 78) };
            yazi.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            yazi.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            return yazi;
        }

        private static string SayiMetni(string deger, string etiket) =>
            $"<size=18><b><color={ColorTranslator.ToHtml(Tema.Altin)}>{deger}</color></b></size><br>" +
            $"<size=9.5><color={ColorTranslator.ToHtml(Tema.SolukYazi)}>{etiket}</color></size>";

        // ---------------------------------------------------------------- Kartlar

        private GroupControl KisiselKarti()
        {
            _alanlar.Tc.Properties.ReadOnly = true;
            _alanlar.Eposta.Properties.ReadOnly = true;
            return Kart("Kişisel Bilgiler", "Bilgilerimi Kaydet", Simgeler.Kaydet, Kaydet,
                ("Ad", _alanlar.Ad), ("Soyad", _alanlar.Soyad), ("TC Kimlik No", _alanlar.Tc), ("Doğum Tarihi", _alanlar.DogumTarihi),
                ("Telefon", _alanlar.Telefon), ("E-posta (giriş adınız)", _alanlar.Eposta));
        }

        private GroupControl EhliyetKarti() =>
            Kart("Ehliyet Bilgileri", "Ehliyetimi Kaydet", Simgeler.Kaydet, Kaydet,
                ("Ehliyet No", _alanlar.EhliyetNo), ("Ehliyet Tarihi", _alanlar.EhliyetTarihi));

        private GroupControl ParolaKarti()
        {
            _eskiParola = FormYardimci.ParolaEditoru("Eski parolanız");
            _yeniParola = FormYardimci.ParolaEditoru("En az 8 karakter");
            _yeniParolaTekrar = FormYardimci.ParolaEditoru("Yeni parolayı tekrar yazın");
            return Kart("Parolamı Değiştir", "Parolamı Değiştir", Simgeler.Guncelle, ParolaDegistir,
                ("Eski Parola", _eskiParola), ("Yeni Parola", _yeniParola), ("Yeni Parola (Tekrar)", _yeniParolaTekrar));
        }

        private static GroupControl Kart(string baslik, string dugmeYazisi, string simge, Action tikla, params (string Etiket, Control Alan)[] alanlar)
        {
            var grup = new GroupControl { Text = baslik, Size = new Size(560, 200) };
            var duzen = new LayoutControl { Dock = DockStyle.Fill };
            duzen.BeginUpdate();
            try
            {
                foreach (var (etiket, alan) in alanlar) duzen.AddItem(etiket, alan);
                var dugme = FormYardimci.Dugme(dugmeYazisi, simge, tikla);
                FormYardimci.DugmeyiOneCikar(dugme);
                dugme.MinimumSize = new Size(0, 38);
                duzen.AddItem(string.Empty, dugme).TextVisible = false;
            }
            finally { duzen.EndUpdate(); }
            grup.Controls.Add(duzen);
            return grup;
        }

        // ---------------------------------------------------------------- Veri

        private void Yukle()
        {
            try
            {
                if (_oturum.MusteriId is not int id) return;
                MusteriOzeti ozet = _servis.OzetGetir(id);
                Musteri m = ozet.Musteri;
                _alanlar.Doldur(m);
                _alanlar.DogumTarihi.Properties.ReadOnly = m.DogumTarihi != null;   // boşsa bir kez tamamlanabilir

                _avatar.AdSoyadAyarla(m.AdSoyad);
                _adYazisi.Text = m.AdSoyad;
                _uyelikYazisi.Text = $"Üyelik tarihi: {m.OlusturmaTarihi.ToString("d MMMM yyyy", Tr)}";
                _kiralamaYazisi.Text = SayiMetni(ozet.KiralamaSayisi.ToString(), "Toplam kiralama");
                _harcamaYazisi.Text = SayiMetni(ozet.ToplamHarcama.ToString("N0", Tr) + " ₺", "Toplam harcama");
                Yerlestir();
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
                // Hatalar alanların yanında görünür; kayıtlı müşteri ancak tüm alanlar geçerliyse değişir
                if (_alanlar.Dogrula() is not { } taslak) return;

                Musteri m = _servis.Getir(id) ?? throw new IsKuraliException("Müşteri kaydınız bulunamadı.");
                MusteriAlanlari.Aktar(taslak, m);
                _servis.Guncelle(m);
                Yukle();
                FormYardimci.BilgiGoster("Bilgileriniz güncellendi.");
            }
            catch (IsKuraliException ex) { FormYardimci.UyariGoster(ex.Message); }
            catch (Exception ex) { FormYardimci.HataGoster("Bilgiler kaydedilirken bir hata oluştu:\n" + ex.Message); }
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
