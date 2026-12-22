using System.IO;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using RentACar.DataAccess;

namespace RentACar.UI
{
    /// <summary>
    /// Kullanıcının seçtiği DevExpress temasını (skin + renk paleti) dosyaya yazar ve açılışta geri yükler.
    /// Neden dosya? Ayarlar kullanıcıya özeldir; veritabanına ya da repoya girmesine gerek yoktur.
    /// </summary>
    public static class TemaYoneticisi
    {
        // Varsayılan: marka teması (WXI koyu palet)
        private const string VarsayilanTema = Tema.SkinAdi;
        private const string VarsayilanPalet = Tema.PaletAdi;

        // %LocalAppData%\TaysiRentACar\tema-v2.txt  (1. satır: tema, 2. satır: palet)
        // Neden yeni ad? Eski sürümden kalan "tema.txt" açık tema içeriyordu ve koyu varsayılanı eziyordu.
        // Yeni dosya adıyla ilk açılış her zaman koyu + altın olur; kullanıcı Görünüm'den değiştirirse bu dosyaya yazılır.
        private static readonly string DosyaYolu = UygulamaYollari.TemaDosyasi;

        // Önceki sürümün ayar klasörü: seçim kaybolmasın diye ilk açılışta buradan kopyalanır
        private static readonly string EskiDosyaYolu = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RentACar", "tema-v2.txt");

        /// <summary>Kayıtlı temayı uygular; dosya yoksa ya da bozuksa varsayılan koyu tema gelir.</summary>
        public static void Yukle()
        {
            string tema = VarsayilanTema, palet = VarsayilanPalet;
            try
            {
                UygulamaYollari.AyariTasi(EskiDosyaYolu, DosyaYolu);
                if (File.Exists(DosyaYolu))
                {
                    var satirlar = File.ReadAllLines(DosyaYolu);
                    if (satirlar.Length > 0 && !string.IsNullOrWhiteSpace(satirlar[0]))
                    {
                        tema = satirlar[0].Trim();
                        palet = satirlar.Length > 1 ? satirlar[1].Trim() : "";
                    }
                }
                Uygula(tema, palet);
            }
            catch
            {
                // Dosya okunamadı ya da tema artık yok: sessizce varsayılana dön
                Uygula(VarsayilanTema, VarsayilanPalet);
            }
        }

        /// <summary>Şu an seçili temayı dosyaya yazar (tema değişince çağrılır).</summary>
        public static void Kaydet()
        {
            try
            {
                var look = UserLookAndFeel.Default;
                Directory.CreateDirectory(Path.GetDirectoryName(DosyaYolu)!);
                File.WriteAllLines(DosyaYolu, new[] { look.ActiveSkinName, look.ActiveSvgPaletteName ?? "" });
            }
            catch
            {
                // Tema kaydedilemese de uygulama çalışmaya devam eder
            }
        }

        private static void Uygula(string tema, string palet)
        {
            if (string.IsNullOrEmpty(palet))
                UserLookAndFeel.Default.SetSkinStyle(tema);
            else
                UserLookAndFeel.Default.SetSkinStyle(tema, palet);
        }
    }
}
