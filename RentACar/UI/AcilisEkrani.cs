using System.Drawing;
using System.Drawing.Drawing2D;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraSplashScreen;

namespace RentACar.UI
{
    /// <summary>
    /// Uygulama açılırken (veritabanı hazırlanırken) görünen karşılama ekranı.
    /// DevExpress SplashScreen ayrı bir iş parçacığında çalışır; bu yüzden ilerleme
    /// çubuğu, ana iş sürerken de hareket etmeye devam eder.
    /// </summary>
    public class AcilisEkrani : SplashScreen
    {
        private const int Genislik = 760;
        private const int FotografYuksekligi = 340;
        private const int AltYukseklik = 160;

        // Açılış ekranında gösterilecek aracın plakası
        private const string FotografPlakasi = "35 TUV 707";

        public AcilisEkrani()
        {
            ClientSize = new Size(Genislik, FotografYuksekligi + AltYukseklik);
            StartPosition = FormStartPosition.CenterScreen;

            var fotograf = new PictureEdit { Dock = DockStyle.Fill };
            fotograf.Properties.SizeMode = PictureSizeMode.Stretch;   // resim zaten orana göre kırpıldı
            fotograf.Properties.BorderStyle = BorderStyles.NoBorder;
            fotograf.Properties.ShowMenu = false;
            fotograf.Image = Kirp(AracFotografi.Getir(FotografPlakasi), Genislik, FotografYuksekligi);

            var logo = Yazi($"<color={ColorTranslator.ToHtml(Tema.AcikYazi)}><b>TAYŞİ</b></color> " +
                            $"<color={ColorTranslator.ToHtml(Tema.Altin)}>rent a car</color>",
                            Tema.Baslik(28F, FontStyle.Regular), Tema.AcikYazi, 74);
            var altBaslik = Yazi("Premium Araç Kiralama", Tema.Yazi(12F), Tema.SolukYazi, 30);

            var ilerleme = new MarqueeProgressBarControl { Dock = DockStyle.Bottom, Height = 6 };
            ilerleme.Properties.BorderStyle = BorderStyles.NoBorder;
            ilerleme.Properties.Appearance.BackColor = Tema.KoyuZemin;
            ilerleme.Properties.StartColor = Tema.Altin;
            ilerleme.Properties.EndColor = Tema.Altin;
            ilerleme.Properties.LookAndFeel.UseDefaultLookAndFeel = false;   // altın rengi temadan etkilenmesin
            ilerleme.Properties.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;

            var altPanel = new PanelControl
            {
                Dock = DockStyle.Bottom,
                Height = AltYukseklik,
                BorderStyle = BorderStyles.NoBorder,
                Padding = new Padding(0, 14, 0, 0)
            };
            altPanel.Appearance.BackColor = Tema.KoyuZemin;
            altPanel.Appearance.Options.UseBackColor = true;
            altPanel.LookAndFeel.UseDefaultLookAndFeel = false;
            altPanel.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;

            // Üste yaslananlar ters sırayla eklenir: son eklenen en üstte durur
            altPanel.Controls.Add(altBaslik);
            altPanel.Controls.Add(logo);
            altPanel.Controls.Add(ilerleme);

            Controls.Add(fotograf);
            Controls.Add(altPanel);
            Olcek.Uygula(this);
            PencereYerlesimi.EkranaSigdir(this);
        }

        private static LabelControl Yazi(string metin, Font font, Color renk, int yukseklik)
        {
            var etiket = new LabelControl
            {
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.None,
                Height = yukseklik,
                AllowHtmlString = true,
                Text = metin
            };
            etiket.Appearance.Font = font;
            etiket.Appearance.ForeColor = renk;
            etiket.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            etiket.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            return etiket;
        }

        // Resmi, oranını bozmadan hedef alanı dolduracak şekilde ortadan kırpar
        private static Image Kirp(Image kaynak, int genislik, int yukseklik)
        {
            var sonuc = new Bitmap(genislik * 2, yukseklik * 2);   // yüksek DPI ekranlarda net görünsün
            float olcek = Math.Max((float)sonuc.Width / kaynak.Width, (float)sonuc.Height / kaynak.Height);
            float g = kaynak.Width * olcek, y = kaynak.Height * olcek;

            using var cizim = Graphics.FromImage(sonuc);
            cizim.InterpolationMode = InterpolationMode.HighQualityBicubic;
            cizim.DrawImage(kaynak, (sonuc.Width - g) / 2, (sonuc.Height - y) / 2, g, y);
            return sonuc;
        }
    }
}