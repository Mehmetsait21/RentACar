using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Localization;
using DevExpress.XtraSplashScreen;
using RentACar.Business;
using RentACar.DataAccess;
using RentACar.UI;

namespace RentACar
{
    internal static class Program
    {
        /// <summary>
        /// Uygulamanın giriş noktası.
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            // Kayıtlı tema yüklenir; yoksa WXI koyu tema tüm formlara uygulanır
            TemaYoneticisi.Yukle();
            Tema.Uygula();   // altın vurgu rengi ve modern yazı tipi

            // Grid yazıları (arama, filtre, menü...) Türkçe görünsün
            GridLocalizer.Active = new TurkceGridLocalizer();

            // Açılış ekranı ayrı iş parçacığında gösterilir
            var sure = System.Diagnostics.Stopwatch.StartNew();
            SplashScreenManager.ShowForm(typeof(AcilisEkrani));

            // Veritabanını hazırla; hata olursa kullanıcıya Türkçe mesaj göster ve kapat
            try
            {
                VeritabaniBaslatici.Baslat();
            }
            catch (Exception ex)
            {
                SplashScreenManager.CloseForm(false);
                XtraMessageBox.Show(
                    "Veritabanı hazırlanırken bir hata oluştu:\n" + ex.Message,
                    "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // İlk kurulum: hiç yönetici hesabı yoksa önce onu oluşturtuyoruz
            bool acilisEkraniAcik = true;
            try
            {
                if (!new OturumServisi().YoneticiVarMi())
                {
                    SplashScreenManager.CloseForm(false);
                    acilisEkraniAcik = false;
                    using var kurulum = new YoneticiKurulumFormu();
                    if (kurulum.ShowDialog() != DialogResult.OK)
                        return;   // kurulum yapılmadan uygulama kapanır
                }
            }
            catch (Exception ex)
            {
                if (acilisEkraniAcik) SplashScreenManager.CloseForm(false);
                XtraMessageBox.Show("Kurulum kontrolü yapılırken bir hata oluştu:\n" + ex.Message,
                    "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var anaForm = new AnaForm();

            // Açılış ekranı bir anda kaybolmasın: en az 2 saniye görünsün
            int kalan = 2000 - (int)sure.ElapsedMilliseconds;
            if (kalan > 0) Thread.Sleep(kalan);

            // Ana pencere ekrana gelince açılış ekranı kapanır
            anaForm.Shown += (s, e) =>
            {
                if (acilisEkraniAcik) SplashScreenManager.CloseForm(false);
                anaForm.Activate();
            };
            Application.Run(anaForm);
        }
    }
}
