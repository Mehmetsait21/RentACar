using System.Drawing;
using System.Drawing.Drawing2D;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace RentACar.UI
{
    /// <summary>Yuvarlatılmış köşeli dikdörtgen çizmek için ortak yardımcı.</summary>
    public static class CizimYardimci
    {
        public static GraphicsPath YuvarlakDikdortgen(RectangleF alan, float yaricap)
        {
            float d = yaricap * 2;
            var yol = new GraphicsPath();
            yol.AddArc(alan.X, alan.Y, d, d, 180, 90);
            yol.AddArc(alan.Right - d, alan.Y, d, d, 270, 90);
            yol.AddArc(alan.Right - d, alan.Bottom - d, d, d, 0, 90);
            yol.AddArc(alan.X, alan.Bottom - d, d, d, 90, 90);
            yol.CloseFigure();
            return yol;
        }
    }

    /// <summary>
    /// Ana Sayfa'nın üstündeki geniş alan: arka planda araç fotoğrafı, üstünde koyu degrade örtü.
    /// Kendi çizimini yapan bir kapsayıcıdır; üzerine DevExpress kontrolleri yerleştirilir.
    /// </summary>
    public class HeroPaneli : Panel
    {
        private Image? _foto;

        public HeroPaneli()
        {
            // Çift tamponlama: çizim titremesin; saydam çocuk kontroller bu çizimin üstünde görünür
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Tema.KoyuZemin;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Image? Foto
        {
            get => _foto;
            set { _foto = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            var alan = ClientRectangle;
            if (alan.Width < 2 || alan.Height < 2) return;

            using var yol = CizimYardimci.YuvarlakDikdortgen(new RectangleF(0.5f, 0.5f, alan.Width - 2, alan.Height - 2), 16);
            g.SetClip(yol);

            g.Clear(Tema.KoyuZemin);

            // Fotoğraf "cover" gibi yerleşir: alanı doldurur, taşan kısım kırpılır
            if (_foto != null)
            {
                float oran = Math.Max((float)alan.Width / _foto.Width, (float)alan.Height / _foto.Height);
                float w = _foto.Width * oran, h = _foto.Height * oran;
                g.DrawImage(_foto, (alan.Width - w) / 2, (alan.Height - h) / 2, w, h);
            }

            // Soldan sağa koyu degrade: yazılar okunur kalır, sağda fotoğraf görünür
            using var soldan = new LinearGradientBrush(alan, Color.FromArgb(235, 14, 14, 17), Color.FromArgb(70, 14, 14, 17), 0f);
            g.FillRectangle(soldan, alan);
            // Alttan yukarı hafif karartma
            using var alttan = new LinearGradientBrush(alan, Color.FromArgb(0, 0, 0, 0), Color.FromArgb(120, 0, 0, 0), 90f);
            g.FillRectangle(alttan, alan);

            g.ResetClip();
            using var kenar = new Pen(Color.FromArgb(70, Tema.Altin), 1.2f);
            g.DrawPath(kenar, yol);
        }
    }

    /// <summary>Hero'nun sağındaki yarı saydam, yuvarlak köşeli kutu (Hızlı Kiralama).</summary>
    public class CamKutu : Panel
    {
        public CamKutu()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var alan = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using var yol = CizimYardimci.YuvarlakDikdortgen(alan, 14);
            using var dolgu = new SolidBrush(Color.FromArgb(185, 20, 20, 24));   // yarı saydam koyu zemin
            using var kenar = new Pen(Color.FromArgb(110, Tema.Altin), 1.2f);
            g.FillPath(dolgu, yol);
            g.DrawPath(kenar, yol);
        }
    }
}
