using System.Drawing;
using System.Drawing.Drawing2D;

namespace RentACar.UI
{
    /// <summary>
    /// Tıklanarak seçilen yuvarlak köşeli kart (güvence paketi, ek hizmet gibi).
    /// Seçiliyken altın çerçeve çizer. Üzerindeki etiketler tıklamayı karta iletir.
    /// </summary>
    public class SecimKarti : Panel
    {
        private bool _secili;

        public SecimKarti()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Tema.KoyuZemin;
            Cursor = Cursors.Hand;
        }

        [System.ComponentModel.Browsable(false), System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool Secili
        {
            get => _secili;
            set { _secili = value; Invalidate(); }
        }

        /// <summary>Karta ve içindeki tüm kontrollere tıklama olayını bağlar (etiketlere tıklanınca da seçilsin diye).</summary>
        public void TiklamaBagla(Action tiklandi)
        {
            void Bagla(Control c)
            {
                c.Click += (s, e) => tiklandi();
                c.Cursor = Cursors.Hand;
                foreach (Control alt in c.Controls) Bagla(alt);
            }
            Bagla(this);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent?.BackColor ?? Tema.KoyuZemin);

            using var yol = CizimYardimci.YuvarlakDikdortgen(new RectangleF(1.5f, 1.5f, Width - 3, Height - 3), Olcek.Px(14));
            using (var zemin = new SolidBrush(_secili ? Color.FromArgb(46, 44, 40) : Color.FromArgb(38, 38, 42)))
                g.FillPath(zemin, yol);
            using var kalem = new Pen(_secili ? Tema.Altin : Color.FromArgb(60, 60, 66), _secili ? 2.5f : 1.5f);
            g.DrawPath(kalem, yol);
        }
    }
}
