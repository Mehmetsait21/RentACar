using System.Drawing;
using System.Drawing.Drawing2D;

namespace RentACar.UI
{
    /// <summary>
    /// Asistan sohbetindeki balon ve hazır istek çipi. Yazı aynı yöntemle (TextRenderer) hem ölçülür hem çizilir;
    /// bu yüzden balon yazıya tam oturur: dört köşesi de görünür, altında boşluk kalmaz.
    /// </summary>
    public sealed class SohbetBalonu : Control
    {
        private const TextFormatFlags Bicim = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

        private readonly Color _zemin, _kenar, _yazi;
        private readonly Color? _ustundeZemin;
        private readonly Size _icBosluk;
        private bool _ustunde;

        /// <param name="ustundeZemin">Verilirse balon tıklanabilir bir çiptir: el imleci ve üzerine gelme rengi olur.</param>
        public SohbetBalonu(string metin, float punto, Color zemin, Color kenar, Color yazi, Size icBosluk, Color? ustundeZemin = null)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = Tema.Yazi(punto);
            Text = metin;
            (_zemin, _kenar, _yazi, _ustundeZemin) = (zemin, kenar, yazi, ustundeZemin);
            _icBosluk = new Size(Olcek.Px(icBosluk.Width), Olcek.Px(icBosluk.Height));
            if (ustundeZemin != null) Cursor = Cursors.Hand;
        }

        /// <summary>Verilen en fazla genişlikte balonun tam boyutu: yazı + iç boşluk.</summary>
        public Size BoyutHesapla(int enFazlaGenislik)
        {
            Size yazi = TextRenderer.MeasureText(Text, Font, new Size(enFazlaGenislik - 2 * _icBosluk.Width, int.MaxValue), Bicim);
            return new Size(yazi.Width + 2 * _icBosluk.Width, yazi.Height + 2 * _icBosluk.Height);
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnMouseEnter(EventArgs e) { _ustunde = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _ustunde = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? Tema.KoyuZemin);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float yaricap = Math.Min(Olcek.Px(18), (Height - 1) / 2f);
            // 1 px içeriden çizilir: kenarlığın sağ ve alt çizgisi denetimin dışında kalmaz
            using GraphicsPath yol = CizimYardimci.YuvarlakDikdortgen(new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), yaricap);
            using (var f = new SolidBrush(_ustunde && _ustundeZemin is { } u ? u : _zemin)) e.Graphics.FillPath(f, yol);
            using (var k = new Pen(_kenar)) e.Graphics.DrawPath(k, yol);
            TextRenderer.DrawText(e.Graphics, Text, Font, Rectangle.Inflate(ClientRectangle, -_icBosluk.Width, -_icBosluk.Height), _yazi, Bicim);
        }
    }
}
