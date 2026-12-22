using DevExpress.XtraEditors;
using DevExpress.XtraSplashScreen;
using RentACar.Business;

namespace RentACar
{
    /// <summary>
    /// Genel hata yakalayıcı: hiçbir try/catch'in yakalamadığı hatalar buraya düşer.
    /// Kullanıcı teknik ayrıntı yerine kibar bir mesaj görür; ayrıntı günlük dosyasına yazılır.
    /// </summary>
    internal static class HataYakalayici
    {
        private static bool _mesajAcik;

        public static void Baslat()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            // 1) Arayüzdeki hatalar (düğme tıklaması gibi): mesajdan sonra uygulama çalışmaya devam eder
            Application.ThreadException += (s, e) => Bildir("Arayüz", e.Exception, kapanacak: false);

            // 2) Diğer iş parçacıklarındaki hatalar: .NET bundan sonra uygulamayı kapatır
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                Bildir("Uygulama", e.ExceptionObject as Exception ?? new Exception("Bilinmeyen hata"), kapanacak: true);

            // 3) Sonucu beklenmeyen arka plan görevleri: kullanıcıyı etkilemez, yalnızca günlüğe yazılır
            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                Gunluk.HataYaz("Arka plan görevi", e.Exception);
                e.SetObserved();
            };
        }

        private static void Bildir(string kaynak, Exception hata, bool kapanacak)
        {
            string? dosya = Gunluk.HataYaz(kaynak, hata);
            if (_mesajAcik) return;   // aynı hata art arda gelirse ekran mesajla dolmasın

            _mesajAcik = true;
            try
            {
                if (SplashScreenManager.Default != null) SplashScreenManager.CloseForm(false);   // mesaj açılış ekranının arkasında kalmasın
                XtraMessageBox.Show(
                    "Üzgünüz, beklenmeyen bir sorun oluştu.\n\n" +
                    (kapanacak ? "Uygulama kapanacak. Lütfen yeniden açın; kaydedilmiş bilgileriniz güvende."
                               : "Çalışmaya devam edebilirsiniz. Sorun sürerse uygulamayı kapatıp yeniden açın.") +
                    (dosya != null ? "\n\nAyrıntılar günlük dosyasına yazıldı:\n" + dosya : ""),
                    "Beklenmeyen Sorun", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception)
            {
                // Mesaj gösterilemese de hata günlüğe yazılmıştır
            }
            finally { _mesajAcik = false; }
        }
    }
}
