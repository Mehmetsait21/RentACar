using System.Drawing;
using System.Drawing.Drawing2D;

namespace RentACar.UI
{
    /// <summary>
    /// Baş harflerden oluşan yuvarlak avatar (altın zemin, koyu harf).
    /// Menü altındaki kullanıcı alanında kullanılır.
    /// </summary>
    public class Avatar : Control
    {
        private string _harfler = "?";

        public Avatar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Size = new Size(44, 44);
        }

        /// <summary>Ad soyaddan en fazla iki baş harf üretir ("Ahmet Yılmaz" → "AY").</summary>
        public static string BasHarfler(string adSoyad)
        {
            var parcalar = (adSoyad ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parcalar.Length == 0) return "?";
            string ilk = parcalar[0].Substring(0, 1);
            string son = parcalar.Length > 1 ? parcalar[^1].Substring(0, 1) : string.Empty;
            return (ilk + son).ToUpper(new System.Globalization.CultureInfo("tr-TR"));
        }

        public void AdSoyadAyarla(string adSoyad)
        {
            _harfler = BasHarfler(adSoyad);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Parent?.BackColor ?? Tema.KoyuZemin);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            int cap = Math.Min(Width, Height) - 2;
            var alan = new Rectangle((Width - cap) / 2, (Height - cap) / 2, cap, cap);
            using (var fircha = new SolidBrush(Tema.Altin))
                e.Graphics.FillEllipse(fircha, alan);

            using var font = Tema.Baslik(Math.Max(1, Olcek.Mantiksal(cap)) * 0.34F);   // punto zaten ekran ölçeğiyle büyür
            using var yazi = new SolidBrush(Tema.AltinUstuYazi);
            var bicim = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            e.Graphics.DrawString(_harfler, font, yazi, alan, bicim);
        }
    }
}
