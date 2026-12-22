using Microsoft.Data.Sqlite;

namespace RentACar.DataAccess
{
    /// <summary>
    /// Uygulamanın yazdığı dosyaların yeri: %LocalAppData%\TaysiRentACar (veritabanı, ayar ve günlük).
    /// Neden? Kurulu uygulama Program Files klasörüne yazamaz; bu klasör ise her kullanıcının kendi yazma alanıdır.
    /// Masaüstü uygulaması ve web sitesi aynı veritabanını buradan kullanır.
    /// </summary>
    public static class UygulamaYollari
    {
        /// <summary>Veri klasörü. Deneme için TAYSI_VERI_KLASORU ortam değişkeniyle başka bir klasör verilebilir.</summary>
        public static string Klasor { get; } =
            Environment.GetEnvironmentVariable("TAYSI_VERI_KLASORU") is { Length: > 0 } ozel
                ? Path.GetFullPath(ozel)
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TaysiRentACar");

        public static string Veritabani => Path.Combine(Klasor, "rentacar.db");
        public static string TemaDosyasi => Path.Combine(Klasor, "tema-v2.txt");
        public static string GunlukKlasoru => Path.Combine(Klasor, "Gunluk");

        /// <summary>
        /// Klasörü oluşturur. Yeni konumda veritabanı yoksa eski konumlardan ilk bulunanı kopyalar.
        /// Eski dosya silinmez; yeni konumda veritabanı varsa üzerine asla yazılmaz.
        /// </summary>
        public static void VeritabaniniHazirla(params string[] eskiKonumlar) => VeritabaniniTasi(Veritabani, eskiKonumlar);

        /// <summary>Kopyalama işinin kendisi (testlerde başka klasörle denenebilsin diye ayrı). Kopyalandıysa true.</summary>
        public static bool VeritabaniniTasi(string hedef, IEnumerable<string> eskiKonumlar)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(hedef)!);
            if (File.Exists(hedef)) return false;
            string? eski = eskiKonumlar.FirstOrDefault(File.Exists);
            if (eski == null) return false;

            // Önce geçici ada kopyalanır: yarıda kalırsa bozuk bir dosya gerçek veritabanı sanılmaz.
            // SQLite'ın kendi yedekleme komutu, henüz ana dosyaya işlenmemiş kayıtları (-wal) da alır.
            string gecici = hedef + ".kopya";
            File.Delete(gecici);
            using (var kaynak = new SqliteConnection($"Data Source={eski};Mode=ReadOnly;Pooling=False"))
            using (var kopya = new SqliteConnection($"Data Source={gecici};Pooling=False"))
            {
                kaynak.Open();
                kopya.Open();
                kaynak.BackupDatabase(kopya);
            }
            File.Move(gecici, hedef);
            return true;
        }

        /// <summary>Eski klasördeki küçük ayar dosyasını (tema seçimi) yeni konuma kopyalar; yenisi varsa dokunmaz.</summary>
        public static void AyariTasi(string eski, string yeni)
        {
            if (File.Exists(yeni) || !File.Exists(eski)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(yeni)!);
            File.Copy(eski, yeni);
        }
    }
}
