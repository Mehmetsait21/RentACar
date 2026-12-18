using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using RentACar.Business.Vitrin;

namespace RentACar.UI
{
    /// <summary>
    /// Büyük görselli kampanya kartı: araç fotoğrafı + koyu degrade, başlık, kısa açıklama,
    /// indirim rozeti, geçerlilik tarihi ve "Kodu Kopyala" düğmesi. Masaüstündeki kampanya sayfaları bu kartı kullanır.
    /// </summary>
    public class KampanyaKarti : HeroPaneli
    {
        public const int Yukseklik = 320;

        private readonly SimpleButton _kopyala;
        private readonly System.Windows.Forms.Timer _geriAl = new() { Interval = 2000 };

        public KampanyaKarti(Kampanya kampanya)
        {
            Height = Yukseklik;
            KoseYaricapi = 16;
            SolKaraltma = false;
            AltKaraltma = true;
            Foto = AracFotografi.Getir(kampanya.AracPlakasi);
            Margin = new Padding(0, 0, 18, 18);

            // Üstte: tür etiketi (sol) ve indirim rozeti (sağ)
            var tur = new Rozet { Location = new Point(16, 16) };
            tur.Ayarla(kampanya.Tur.ToUpper(new System.Globalization.CultureInfo("tr-TR")), Color.FromArgb(200, 20, 20, 24), Tema.AcikYazi);
            var oran = new Rozet { Anchor = AnchorStyles.Top | AnchorStyles.Right };
            oran.Font = Tema.Baslik(13F);
            oran.Ayarla(kampanya.RozetMetni, Tema.Altin, Tema.AltinUstuYazi);
            oran.Location = new Point(Width - oran.Width - 16, 14);

            var baslik = Yazi(Tema.Baslik(17F), Tema.AcikYazi, 150, 32);
            baslik.Text = kampanya.Baslik;
            var ozet = Yazi(Tema.Yazi(10F), Color.FromArgb(215, 215, 220), 184, 46);
            ozet.Text = kampanya.Ozet;
            ozet.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            ozet.Appearance.TextOptions.VAlignment = VertAlignment.Top;
            var gecerlilik = Yazi(Tema.Yazi(9F), Tema.SolukYazi, 234, 22);
            gecerlilik.Text = "Geçerlilik: " + kampanya.Gecerlilik;

            // Altta: kod yazısı ve Kodu Kopyala düğmesi
            var kod = Yazi(Tema.Baslik(11F), Tema.Altin, 272, 30);
            kod.Text = kampanya.Kod;
            kod.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            kod.Width = 160;

            _kopyala = new SimpleButton { Text = "Kodu Kopyala", Size = new Size(140, 34), Anchor = AnchorStyles.Right | AnchorStyles.Bottom };
            // Simge bulunamazsa düğme simgesiz çalışır (DugmeyiOneCikar simgeyi koyu boyar)
            _kopyala.ImageOptions.SvgImage = Simgeler.Al("svgimages/edit/copy.svg");
            _kopyala.ImageOptions.SvgImageSize = new Size(16, 16);
            FormYardimci.DugmeyiOneCikar(_kopyala);
            _kopyala.Location = new Point(Width - _kopyala.Width - 16, Yukseklik - 48);
            _kopyala.Click += (s, e) => KoduKopyala(kampanya.Kod);

            _geriAl.Tick += (s, e) => { _geriAl.Stop(); _kopyala.Text = "Kodu Kopyala"; };
            Disposed += (s, e) => _geriAl.Dispose();

            foreach (Control c in new Control[] { tur, oran, baslik, ozet, gecerlilik, kod, _kopyala })
                Controls.Add(c);
        }

        private static LabelControl Yazi(Font font, Color renk, int y, int yukseklik)
        {
            var yazi = new LabelControl
            {
                AutoSizeMode = LabelAutoSizeMode.None,
                Location = new Point(18, y),
                Size = new Size(300, yukseklik),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            yazi.Appearance.Font = font;
            yazi.Appearance.ForeColor = renk;
            yazi.Appearance.BackColor = Color.Transparent;
            yazi.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            return yazi;
        }

        // Kod panoya kopyalanır; düğme kısa süre "Kopyalandı" der. Pano başka uygulama tarafından kilitliyse uyarı verilir.
        private void KoduKopyala(string kod)
        {
            try
            {
                Clipboard.SetText(kod);
                _kopyala.Text = "Kopyalandı";
                _geriAl.Stop();
                _geriAl.Start();
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                FormYardimci.UyariGoster("Kod panoya kopyalanamadı. Lütfen kodu elle yazın: " + kod);
            }
        }
    }
}
