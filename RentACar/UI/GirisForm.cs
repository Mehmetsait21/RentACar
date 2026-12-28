using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Giriş ekranı: solda büyük araç fotoğrafı ve marka yazıları, sağda koyu giriş kartı.
    /// "Müşteri" ve "Yönetici" sekmeleri, "Hesap Oluştur" ve "Misafir olarak devam et" seçenekleri vardır.
    /// Sonuçta bir IOturum üretir (iptal/kapatma = null).
    /// </summary>
    public class GirisForm : XtraForm
    {
        private readonly OturumServisi _servis = new();

        private CheckButton _musteriSekmesi = null!;
        private CheckButton _yoneticiSekmesi = null!;
        private LabelControl _kullaniciEtiketi = null!;
        private TextEdit _kullaniciEdit = null!;
        private TextEdit _parolaEdit = null!;
        private SimpleButton _hesapOlustur = null!;
        private Panel _kart = null!;
        private XtraScrollableControl _sag = null!;

        /// <summary>Giriş sonucu (müşteri, yönetici ya da misafir). Pencere kapatılırsa null.</summary>
        public IOturum? Oturum { get; private set; }

        public GirisForm()
        {
            Text = "TAYŞİ Rent a Car - Giriş";
            Icon = UygulamaSimgesi.Al();   // pencere ve görev çubuğu simgesi
            StartPosition = FormStartPosition.CenterScreen;

            ArayuzuOlustur();
            Olcek.Uygula(this);
            PencereYerlesimi.EkraniKapla(this, enKucuk: new Size(480, 480), normal: new Size(1200, 760));
            SekmeyiSec(musteri: true);
        }

        private void ArayuzuOlustur()
        {
            // ---- Sol: fotoğraf ve marka yazıları
            var foto = new HeroPaneli { Dock = DockStyle.Fill, KoseYaricapi = 0, DegradeSagda = true, AltKaraltma = true };
            foto.Foto = VitrinFotografi();

            var logo = new LabelControl
            {
                Location = new Point(48, 40),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(500, 56),
                AllowHtmlString = true,
                Text = $"<size=26><b>TAYŞİ</b> <color={ColorTranslator.ToHtml(Tema.Altin)}>rent a car</color></size>"
            };
            logo.Appearance.BackColor = Color.Transparent;

            var slogan = new LabelControl
            {
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(620, 150),
                AllowHtmlString = true,
                Anchor = AnchorStyles.Left | AnchorStyles.Bottom,
                Text = $"<size=30><b>Premium Araç Kiralama</b></size><br>" +
                       "<size=13><color=#D0D0D5>Size en uygun aracı birkaç adımda kiralayın.</color></size>"
            };
            slogan.Appearance.BackColor = Color.Transparent;
            slogan.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;   // dar fotoğrafta alt satıra iner, kesilmez
            slogan.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Bottom;
            foto.Resize += (s, e) =>
            {
                int kenar = Olcek.Px(48), genislik = Math.Max(1, foto.Width - 2 * kenar);
                logo.Width = Math.Min(Olcek.Px(500), genislik);
                slogan.SetBounds(kenar, foto.Height - slogan.Height - kenar, Math.Min(Olcek.Px(620), genislik), slogan.Height);
            };
            slogan.Location = new Point(48, 600);

            foto.Controls.Add(logo);
            foto.Controls.Add(slogan);

            // ---- Sağ: giriş kartı (dikeyde ortalanır)
            // Ekran kısaysa kart kaydırılır; pencere darsa fotoğraf gizlenir ve kart tüm genişliği alır
            _sag = new XtraScrollableControl { Dock = DockStyle.Right, Width = 540, BackColor = Tema.KoyuZemin };
            _kart = new Panel { Size = new Size(420, 560), BackColor = Tema.KoyuZemin };
            _sag.Controls.Add(_kart);
            _sag.Resize += (s, e) => _kart.Location = new Point(
                Math.Max(0, (_sag.ClientSize.Width - _kart.Width) / 2),
                Math.Max(Olcek.Px(10), (_sag.ClientSize.Height - _kart.Height) / 2) + _sag.AutoScrollPosition.Y);
            Resize += (s, e) =>
            {
                bool dar = ClientSize.Width < Olcek.Px(900);
                if (dar == (_sag.Dock == DockStyle.Fill)) return;
                foto.Visible = !dar;
                _sag.Dock = dar ? DockStyle.Fill : DockStyle.Right;
                if (!dar) _sag.Width = Olcek.Px(540);
            };

            KartiDoldur();

            // Fill olan önce, kenara yaslanan sonra eklenir
            Controls.Add(foto);
            Controls.Add(_sag);
        }

        private void KartiDoldur()
        {
            int y = 0;
            var karsilama = new LabelControl
            {
                Location = new Point(0, y),
                Size = new Size(420, 64),
                AutoSizeMode = LabelAutoSizeMode.None,
                AllowHtmlString = true,
                Text = "<size=22><b>Hoş geldiniz</b></size><br>" +
                       $"<size=10><color={ColorTranslator.ToHtml(Tema.SolukYazi)}>Devam etmek için giriş yapın.</color></size>"
            };
            _kart.Controls.Add(karsilama);
            y += 78;

            // Sekmeler: Müşteri / Yönetici
            _musteriSekmesi = SekmeDugmesi("Müşteri", 0, y, () => SekmeyiSec(true));
            _yoneticiSekmesi = SekmeDugmesi("Yönetici", 210, y, () => SekmeyiSec(false));
            _kart.Controls.Add(_musteriSekmesi);
            _kart.Controls.Add(_yoneticiSekmesi);
            y += 64;

            _kullaniciEtiketi = Etiket("E-posta", y);
            _kart.Controls.Add(_kullaniciEtiketi);
            y += 22;
            _kullaniciEdit = new TextEdit { Location = new Point(0, y), Size = new Size(420, 40) };
            _kullaniciEdit.Properties.MaxLength = 100;
            _kullaniciEdit.Properties.Appearance.Font = Tema.Yazi(11F);
            _kart.Controls.Add(_kullaniciEdit);
            y += 54;

            _kart.Controls.Add(Etiket("Parola", y));
            y += 22;
            _parolaEdit = FormYardimci.ParolaEditoru("Parolanız");
            _parolaEdit.Location = new Point(0, y);
            _parolaEdit.Size = new Size(420, 40);
            _parolaEdit.Properties.Appearance.Font = Tema.Yazi(11F);
            _kart.Controls.Add(_parolaEdit);
            y += 64;

            var oturumAc = FormYardimci.Dugme("Oturum Aç", Simgeler.Kirala, OturumAc);
            oturumAc.Location = new Point(0, y);
            oturumAc.Size = new Size(420, 48);
            FormYardimci.DugmeyiOneCikar(oturumAc);
            _kart.Controls.Add(oturumAc);
            AcceptButton = oturumAc;
            y += 62;

            _hesapOlustur = FormYardimci.Dugme("Hesap Oluştur", Simgeler.Yeni, HesapOlustur);
            _hesapOlustur.Location = new Point(0, y);
            _hesapOlustur.Size = new Size(420, 44);
            _kart.Controls.Add(_hesapOlustur);
            y += 66;

            var misafir = new HyperlinkLabelControl
            {
                Text = "Misafir olarak devam et",
                Location = new Point(0, y),
                AutoSizeMode = LabelAutoSizeMode.None,
                Size = new Size(420, 24)
            };
            misafir.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            misafir.Appearance.Font = Tema.Yazi(10.5F);
            misafir.Click += (s, e) =>
            {
                Oturum = _servis.MisafirOturumuAc();
                DialogResult = DialogResult.OK;
            };
            _kart.Controls.Add(misafir);
        }

        private static LabelControl Etiket(string metin, int y)
        {
            var etiket = new LabelControl { Text = metin, Location = new Point(0, y) };
            etiket.Appearance.Font = Tema.Yazi(9.5F);
            etiket.Appearance.ForeColor = Tema.SolukYazi;
            return etiket;
        }

        private static CheckButton SekmeDugmesi(string yazi, int x, int y, Action secildi)
        {
            var dugme = new CheckButton { Text = yazi, GroupIndex = 7, Location = new Point(x, y), Size = new Size(210, 42) };
            dugme.Appearance.Font = Tema.Yazi(10.5F, FontStyle.Bold);
            dugme.CheckedChanged += (s, e) => { if (dugme.Checked) secildi(); };
            return dugme;
        }

        // Seçili sekmeye göre etiket ve "Hesap Oluştur" görünürlüğü değişir (yönetici hesabı uygulama içinden açılmaz)
        private void SekmeyiSec(bool musteri)
        {
            if (musteri) _musteriSekmesi.Checked = true; else _yoneticiSekmesi.Checked = true;
            _kullaniciEtiketi.Text = musteri ? "E-posta" : "Kullanıcı Adı";
            _hesapOlustur.Visible = musteri;
            _kullaniciEdit.Properties.NullValuePrompt = musteri ? "ornek@eposta.com" : "Yönetici kullanıcı adı";
            _kullaniciEdit.Properties.NullValuePromptShowForEmptyValue = true;
            _kullaniciEdit.Focus();
        }

        private void OturumAc()
        {
            try
            {
                var rol = _musteriSekmesi.Checked ? KullaniciRolu.Musteri : KullaniciRolu.Yonetici;
                Oturum = _servis.GirisYap(_kullaniciEdit.Text, _parolaEdit.Text, rol);
                DialogResult = DialogResult.OK;
            }
            catch (IsKuraliException ex)
            {
                FormYardimci.UyariGoster(ex.Message);   // hatalı kullanıcı adı / parola, boş alan vb.
                _parolaEdit.Text = string.Empty;
                _parolaEdit.Focus();
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Giriş yapılırken bir hata oluştu:\n" + ex.Message);
            }
        }

        private void HesapOlustur()
        {
            try
            {
                using var kayit = new MusteriKayitFormu();
                if (kayit.ShowDialog(this) == DialogResult.OK && kayit.Oturum != null)
                {
                    Oturum = kayit.Oturum;   // hesap açıldıysa doğrudan giriş yapılmış olur
                    DialogResult = DialogResult.OK;
                }
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Hesap oluşturma ekranı açılırken bir hata oluştu:\n" + ex.Message);
            }
        }

        // Arka plan: fotoğrafı olan en pahalı araç (hero ile aynı mantık); hata olursa fotoğrafsız açılır
        private Image? VitrinFotografi()
        {
            try
            {
                var arac = new AracServisi().Listele()
                    .Where(a => AracFotografi.Var(a.Plaka))
                    .OrderByDescending(a => a.GunlukUcret)
                    .FirstOrDefault();
                return arac != null ? AracFotografi.Getir(arac.Plaka) : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
