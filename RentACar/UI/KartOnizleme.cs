using System.Drawing;
using System.Drawing.Drawing2D;

namespace RentACar.UI
{
    /// <summary>Kart ekranındaki görsel kart: alanlara yazıldıkça numara, ad ve tarih üzerinde belirir. CVV hiç gösterilmez.</summary>
    public sealed class KartOnizleme : Control
    {
        private const int KartGenislik = 330, KartYukseklik = 196;
        private string _numara = "", _ad = "", _tarih = "";

        public KartOnizleme()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = false;
        }

        public void Goster(string numara, string ad, string tarih)
        {
            (_numara, _ad, _tarih) = (numara, ad, tarih);
            Invalidate();
        }

        /// <summary>Yazılmamış haneleri nokta ile tamamlar: "4242 42" → "4242 42•• •••• ••••".</summary>
        private static string NumaraMetni(string numara)
        {
            string rakam = numara.Replace(" ", "").PadRight(16, '•');
            return string.Join("  ", Enumerable.Range(0, 4).Select(i => rakam.Substring(i * 4, 4)));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            // Kart ortalanır; çizim 96 DPI ölçüsüyle yapılır, ölçek tek yerde uygulanır
            float olcek = Math.Min(Olcek.Px(100) / 100f, Math.Min(Width / (float)KartGenislik, Height / (float)KartYukseklik));
            g.TranslateTransform((Width - KartGenislik * olcek) / 2, (Height - KartYukseklik * olcek) / 2);
            g.ScaleTransform(olcek, olcek);

            var alan = new RectangleF(1, 1, KartGenislik - 2, KartYukseklik - 2);
            using GraphicsPath yol = CizimYardimci.YuvarlakDikdortgen(alan, 16);
            using (var zemin = new LinearGradientBrush(alan, Color.FromArgb(58, 54, 46), Color.FromArgb(26, 26, 30), 35f))
                g.FillPath(zemin, yol);
            using (var cerceve = new Pen(Tema.Altin, 1.5f))
                g.DrawPath(cerceve, yol);

            using var altin = new SolidBrush(Tema.Altin);
            using var beyaz = new SolidBrush(Tema.AcikYazi);
            using var soluk = new SolidBrush(Tema.SolukYazi);
            // Yazı boyutları piksel: ölçek yukarıda verildiği için punto kullanılırsa DPI iki kez uygulanırdı
            using var baslik = new Font(Tema.BaslikYaziTipiAdi, 17, FontStyle.Bold, GraphicsUnit.Pixel);
            using var numara = new Font("Consolas", 21, FontStyle.Bold, GraphicsUnit.Pixel);
            using var kucuk = new Font(Tema.YaziTipiAdi, 10, FontStyle.Regular, GraphicsUnit.Pixel);
            using var deger = new Font(Tema.YaziTipiAdi, 14, FontStyle.Bold, GraphicsUnit.Pixel);
            using var sag = new StringFormat { Alignment = StringAlignment.Far };
            using var tekSatir = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter };

            g.DrawString("DEMO KART", baslik, altin, new RectangleF(20, 18, KartGenislik - 40, 24), sag);
            using (GraphicsPath cip = CizimYardimci.YuvarlakDikdortgen(new RectangleF(22, 44, 40, 29), 5))
            using (var cizgi = new Pen(Color.FromArgb(120, 90, 40), 1))
            {
                g.FillPath(altin, cip);
                g.DrawLine(cizgi, 22, 58, 62, 58);
                g.DrawLine(cizgi, 42, 44, 42, 73);
            }
            g.DrawString(NumaraMetni(_numara), numara, beyaz, 17, 92);
            g.DrawString("KART SAHİBİ", kucuk, soluk, 20, 136);
            g.DrawString(_ad.Length == 0 ? "AD SOYAD" : _ad, deger, _ad.Length == 0 ? soluk : beyaz, new RectangleF(19, 150, 200, 22), tekSatir);
            g.DrawString("SON KUL.", kucuk, soluk, 240, 136);
            g.DrawString(_tarih.Length == 0 ? "AA/YY" : _tarih, deger, _tarih.Length == 0 ? soluk : beyaz, 239, 150);
        }
    }
}
