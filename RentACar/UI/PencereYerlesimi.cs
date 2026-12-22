using System.Drawing;
using System.Runtime.InteropServices;

namespace RentACar.UI
{
    /// <summary>
    /// Pencerelerin ekrana sığması için ortak kurallar. Ekranın görev çubuğu dışında kalan kısmına
    /// "çalışma alanı" denir; hiçbir pencere bundan büyük açılmaz.
    /// </summary>
    public static class PencereYerlesimi
    {
        /// <summary>Küçük pencereler: çalışma alanından büyükse küçülür (içerik kaydırılır), dışarı taşıyorsa içeri alınır.</summary>
        public static void EkranaSigdir(Form pencere)
        {
            pencere.Load += (s, e) =>
            {
                Rectangle alan = Screen.FromControl(pencere.Owner ?? pencere).WorkingArea;
                pencere.Size = new Size(Math.Min(pencere.Width, alan.Width), Math.Min(pencere.Height, alan.Height));
            };
            pencere.Shown += (s, e) =>
            {
                Rectangle alan = Screen.FromControl(pencere).WorkingArea;
                pencere.Location = new Point(
                    Math.Max(alan.Left, Math.Min(pencere.Left, alan.Right - pencere.Width)),
                    Math.Max(alan.Top, Math.Min(pencere.Top, alan.Bottom - pencere.Height)));
            };
        }

        /// <summary>
        /// Büyük pencereler (giriş ve ana pencere): ekranı kaplayarak açılır, geri küçültülünce ekrana ortalanır.
        /// En küçük boyut ekranın çalışma alanını asla aşmaz; en büyük boyut sınırlanmaz. Ölçüler 96 DPI'ya göredir.
        /// </summary>
        public static void EkraniKapla(Form pencere, Size enKucuk, Size normal)
        {
            pencere.WindowState = FormWindowState.Maximized;
            bool buyuktu = false;
            Rectangle sonAlan = Rectangle.Empty;

            void Ayarla()
            {
                if (!pencere.IsHandleCreated || pencere.WindowState == FormWindowState.Minimized) return;
                Rectangle alan = Screen.FromControl(pencere).WorkingArea;
                bool buyuk = pencere.WindowState == FormWindowState.Maximized;
                bool degisti = alan != sonAlan;
                if (degisti)   // ilk açılış, başka ekrana taşınma ya da çözünürlük değişimi
                {
                    sonAlan = alan;
                    pencere.MinimumSize = new Size(Math.Min(Olcek.Px(enKucuk.Width), alan.Width), Math.Min(Olcek.Px(enKucuk.Height), alan.Height));
                }
                if (buyuk && (degisti || !buyuktu)) NormalKonumuOrtala(pencere, alan, normal);
                buyuktu = buyuk;
            }

            pencere.Shown += (s, e) => Ayarla();
            pencere.SizeChanged += (s, e) => { if (pencere.Visible) Ayarla(); };
            pencere.ResizeEnd += (s, e) => Ayarla();
        }

        // Pencere büyükken "geri küçültülünce nerede duracağı" Windows'a önceden söylenir.
        // Böylece hem küçült düğmesi hem başlıktan sürükleme doğal çalışır.
        private static void NormalKonumuOrtala(Form pencere, Rectangle alan, Size normal)
        {
            int w = Math.Max(pencere.MinimumSize.Width, Math.Min(Olcek.Px(normal.Width), alan.Width * 9 / 10));
            int h = Math.Max(pencere.MinimumSize.Height, Math.Min(Olcek.Px(normal.Height), alan.Height * 9 / 10));
            Rectangle ekran = Screen.FromControl(pencere).Bounds;

            // MinimumSize atanınca WinForms en küçük boyutu "geri dönülecek boyut" sanıyor; doğrusu bildirilir
            pencere.Size = new Size(w, h);

            var yer = new PencereKonumu { Uzunluk = Marshal.SizeOf<PencereKonumu>() };
            if (!GetWindowPlacement(pencere.Handle, ref yer)) return;
            // Bu işlev konumu görev çubuğu hariç alana göre ister; bu yüzden çalışma alanının kayması düşülür
            yer.Sol = alan.Left + (alan.Width - w) / 2 - (alan.Left - ekran.Left);
            yer.Ust = alan.Top + (alan.Height - h) / 2 - (alan.Top - ekran.Top);
            yer.Sag = yer.Sol + w;
            yer.Alt = yer.Ust + h;
            SetWindowPlacement(pencere.Handle, ref yer);
        }

        // Windows'un WINDOWPLACEMENT yapısı
        [StructLayout(LayoutKind.Sequential)]
        private struct PencereKonumu
        {
            public int Uzunluk, Bayraklar, Gosterim;
            public Point EnKucukKonum, EnBuyukKonum;
            public int Sol, Ust, Sag, Alt;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetWindowPlacement(IntPtr pencere, ref PencereKonumu konum);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPlacement(IntPtr pencere, ref PencereKonumu konum);
    }
}
