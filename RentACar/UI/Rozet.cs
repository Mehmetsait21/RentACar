using System.Drawing;
using System.Drawing.Drawing2D;

namespace RentACar.UI
{
    /// <summary>
    /// Yuvarlak köşeli küçük etiket (rozet): indirim oranı, "Havalimanı", rezervasyon durumu gibi kısa yazılar için.
    /// Boyutunu yazıya göre kendisi ayarlar.
    /// </summary>
    public class Rozet : Control
    {
        private Color _zemin = Tema.Altin;
        private Color _yazi = Tema.AltinUstuYazi;

        public Rozet()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Font = Tema.Yazi(9F, FontStyle.Bold);
        }

        /// <summary>Metni ve renkleri birlikte ayarlar; boyut yazıya göre yeniden hesaplanır.</summary>
        public void Ayarla(string metin, Color zemin, Color yazi)
        {
            Text = metin;
            _zemin = zemin;
            _yazi = yazi;
            Size boyut = TextRenderer.MeasureText(metin, Font);
            Size = new Size(boyut.Width + 22, boyut.Height + 8);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? Tema.KoyuZemin);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var yol = CizimYardimci.YuvarlakDikdortgen(new RectangleF(0, 0, Width - 1, Height - 1), (Height - 1) / 2f);
            using (var f = new SolidBrush(_zemin))
                e.Graphics.FillPath(f, yol);
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, _yazi,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}
