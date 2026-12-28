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
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;   // köşelerin arkasında alttaki fotoğraf/panel görünsün
            Font = Tema.Yazi(9F, FontStyle.Bold);
        }

        /// <summary>Metni ve renkleri birlikte ayarlar; boyut yazıya göre yeniden hesaplanır.</summary>
        public void Ayarla(string metin, Color zemin, Color yazi)
        {
            Text = metin;
            _zemin = zemin;
            _yazi = yazi;
            YaziyaUydur();
            Invalidate();
        }

        private void YaziyaUydur()
        {
            Size boyut = TextRenderer.MeasureText(Text, Font);
            int sag = Right;
            Size = new Size(boyut.Width + Olcek.Px(22), boyut.Height + Olcek.Px(8));
            // Sağa yaslı rozet uzayınca sola doğru büyür, kartın dışına taşmaz
            if (IsHandleCreated && Anchor.HasFlag(AnchorStyles.Right) && !Anchor.HasFlag(AnchorStyles.Left)) Left = sag - Width;
        }

        // Boyut yazıdan geldiği için form ölçeklenince ikinci kez büyütülmez, yeniden hesaplanır
        protected override void ScaleControl(SizeF oran, BoundsSpecified alan)
        {
            base.ScaleControl(oran, alan);
            if (Text.Length > 0) YaziyaUydur();
        }

        // Zemini (saydam olduğu için alttaki kontrolü) WinForms OnPaintBackground'da çizer; burada yalnızca yuvarlak etiket çizilir
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var yol = CizimYardimci.YuvarlakDikdortgen(new RectangleF(0, 0, Width - 1, Height - 1), (Height - 1) / 2f);
            using (var f = new SolidBrush(_zemin))
                e.Graphics.FillPath(f, yol);
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, _yazi,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}
