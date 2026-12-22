using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// "Öne Çıkan Araçlar" şeridindeki küçük kart: fotoğraf üstünde ad, kategori ve günlük fiyat.
    /// Tıklanınca araç detay sayfası açılır (tüm alt yazılar da tıklamayı kartına iletir).
    /// </summary>
    public class MiniAracKarti : HeroPaneli
    {
        public event Action<int>? Tiklandi;

        public MiniAracKarti(Arac arac)
        {
            KoseYaricapi = 14;
            SolKaraltma = false;
            AltKaraltma = true;
            Foto = AracFotografi.Getir(arac.Plaka);
            Cursor = Cursors.Hand;
            Margin = new Padding(0, 0, 14, 0);

            var kategori = new Rozet { Location = new Point(12, 12) };
            kategori.Ayarla(arac.Kategori.Ad, Color.FromArgb(200, 20, 20, 24), Tema.AcikYazi);

            var ad = Yazi(Tema.Baslik(13F), Tema.AcikYazi);
            ad.Text = $"{arac.Marka} {arac.Model}";
            var fiyat = Yazi(Tema.Baslik(12F), Tema.Altin);
            fiyat.Text = arac.GunlukUcret.ToString("N0", new System.Globalization.CultureInfo("tr-TR")) + " ₺ / gün";
            ad.Location = new Point(14, 0);
            fiyat.Location = new Point(14, 0);
            // Uzun adlar dar kartta kesilmesin: sığmazsa punto küçülür
            var adYazisi = ad.Appearance.Font;
            Resize += (s, e) =>
            {
                int gereken = TextRenderer.MeasureText(ad.Text, adYazisi).Width + Olcek.Px(8);
                float oran = Math.Min(1F, Math.Max(1, Width - Olcek.Px(28)) / (float)gereken);
                ad.Appearance.Font = Tema.Baslik(Math.Max(9F, 13F * oran));
            };

            // Alt yazılar kartın altına hizalanır
            Resize += (s, e) =>
            {
                fiyat.Location = new Point(Olcek.Px(14), Height - fiyat.Height - Olcek.Px(10));
                ad.Location = new Point(Olcek.Px(14), fiyat.Top - ad.Height);
                ad.Width = fiyat.Width = Width - Olcek.Px(28);
            };

            Click += (s, e) => Tiklandi?.Invoke(arac.Id);
            foreach (Control c in new Control[] { kategori, ad, fiyat })
            {
                c.Click += (s, e) => Tiklandi?.Invoke(arac.Id);
                Controls.Add(c);
            }
        }

        private static LabelControl Yazi(Font font, Color renk)
        {
            var y = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(200, 26), Cursor = Cursors.Hand };
            y.Appearance.Font = font;
            y.Appearance.ForeColor = renk;
            y.Appearance.BackColor = Color.Transparent;
            y.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            return y;
        }
    }
}
