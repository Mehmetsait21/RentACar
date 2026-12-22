using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using DevExpress.Utils.Svg;

namespace RentACar.UI
{
    /// <summary>
    /// Plakaya göre araç fotoğrafı getirir. Fotoğraflar derleme çıktısındaki "Fotograflar"
    /// klasöründedir ve plakaya göre adlandırılır: "34 ABC 101" -> 34-ABC-101.jpg.
    /// Fotoğraf yoksa marka renklerinde bir yer tutucu resim döner.
    /// </summary>
    public static class AracFotografi
    {
        private static readonly string Klasor = Path.Combine(AppContext.BaseDirectory, "Fotograflar");

        // Aynı resim tekrar tekrar diskten okunmasın. Dönen resimler ortaktır, Dispose edilmemelidir.
        private static readonly Dictionary<string, Image> Onbellek = new();
        private static Image? _yerTutucu;

        /// <summary>Plakanın fotoğrafını, yoksa yer tutucuyu döndürür. Hiçbir zaman null dönmez.</summary>
        public static Image Getir(string? plaka)
        {
            if (string.IsNullOrWhiteSpace(plaka))
                return YerTutucu;

            string anahtar = plaka.Trim().Replace(' ', '-').ToUpperInvariant();
            if (Onbellek.TryGetValue(anahtar, out var resim))
                return resim;

            try
            {
                string dosya = Path.Combine(Klasor, anahtar + ".jpg");
                if (!File.Exists(dosya))
                    return YerTutucu;

                // Dosya kilitli kalmasın: önce belleğe okunur, resmin kopyası alınır
                using var akis = new MemoryStream(File.ReadAllBytes(dosya));
                using var okunan = Image.FromStream(akis);
                return Onbellek[anahtar] = new Bitmap(okunan);
            }
            catch (Exception)
            {
                // Bozuk ya da okunamayan dosya ekranı bozmasın
                return YerTutucu;
            }
        }

        /// <summary>Liste satırları için küçültülmüş fotoğraf (240x150): her satırda büyük resim çizilmesin diye bir kez küçültülür.</summary>
        public static Image Kucuk(string? plaka)
        {
            string anahtar = "kucuk:" + plaka;
            if (Onbellek.TryGetValue(anahtar, out var resim)) return resim;
            var kucuk = new Bitmap(240, 150);
            using (var g = Graphics.FromImage(kucuk))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.DrawImage(Getir(plaka), 0, 0, kucuk.Width, kucuk.Height);
            }
            return Onbellek[anahtar] = kucuk;
        }

        /// <summary>Kampanya görselini (Fotograflar\Kampanyalar altında) getirir; yoksa yer tutucu döner.</summary>
        public static Image KampanyaGorseli(string? dosyaAdi)
        {
            if (string.IsNullOrWhiteSpace(dosyaAdi)) return YerTutucu;
            string anahtar = "kampanya:" + dosyaAdi;
            if (Onbellek.TryGetValue(anahtar, out var resim))
                return resim;
            try
            {
                string dosya = Path.Combine(Klasor, "Kampanyalar", dosyaAdi);
                if (!File.Exists(dosya)) return YerTutucu;
                using var akis = new MemoryStream(File.ReadAllBytes(dosya));
                using var okunan = Image.FromStream(akis);
                return Onbellek[anahtar] = new Bitmap(okunan);
            }
            catch (Exception)
            {
                return YerTutucu;
            }
        }

        /// <summary>Plakanın gerçek fotoğrafı var mı? (yer tutucu sayılmaz)</summary>
        public static bool Var(string? plaka)
        {
            if (string.IsNullOrWhiteSpace(plaka)) return false;
            string anahtar = plaka.Trim().Replace(' ', '-').ToUpperInvariant();
            return File.Exists(Path.Combine(Klasor, anahtar + ".jpg"));
        }

        private static Image YerTutucu => _yerTutucu ??= YerTutucuCiz();

        // Koyu zemin, ortada altın renkli araç simgesi ve kısa bir yazı
        private static Image YerTutucuCiz()
        {
            var resim = new Bitmap(800, 500);
            using var g = Graphics.FromImage(resim);
            var alan = new Rectangle(0, 0, resim.Width, resim.Height);

            using (var zemin = new LinearGradientBrush(alan, Tema.PanelZemin, Tema.KoyuZemin, 90f))
                g.FillRectangle(zemin, alan);

            SvgImage? simge = Simgeler.Al(Simgeler.Logo);
            if (simge != null)
            {
                using var cizim = SvgBitmap.Create(Simgeler.Boya(simge, Tema.Altin)).Render(new Size(180, 180), null);
                g.DrawImage(cizim, (resim.Width - cizim.Width) / 2, 110);
            }

            using var yazi = Tema.Yazi(22F);
            using var firca = new SolidBrush(Tema.SolukYazi);
            using var ortala = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString("Fotoğraf yakında", yazi, firca, new RectangleF(0, 340, resim.Width, 60), ortala);
            return resim;
        }
    }
}