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
            HataYakalayici.Baslat();   // en başta: açılıştaki hatalar da yakalansın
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
            bool yoneticiYok;
            try
            {
                // Veritabanı kullanıcının veri klasöründedir; eskiden .exe'nin yanındaydı, varsa oradan kopyalanır
                UygulamaYollari.VeritabaniniHazirla(System.IO.Path.Combine(AppContext.BaseDirectory, "rentacar.db"));
                VeritabaniBaslatici.Baslat();
                yoneticiYok = !new OturumServisi().YoneticiVarMi();
            }
            catch (Exception ex)
            {
                Gunluk.HataYaz("Açılış", ex);
                SplashScreenManager.CloseForm(false);
                XtraMessageBox.Show(
                    "Veritabanı hazırlanırken bir hata oluştu:\n" + ex.Message,
                    "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Açılış ekranı bir anda kaybolmasın: en az 2 saniye görünsün, sonra kapanır
            int kalan = 2000 - (int)sure.ElapsedMilliseconds;
            if (kalan > 0) Thread.Sleep(kalan);
            SplashScreenManager.CloseForm(false);

            // İlk kurulum: hiç yönetici hesabı yoksa önce onu oluşturtuyoruz
            if (yoneticiYok)
            {
                using var kurulum = new YoneticiKurulumFormu();
                if (kurulum.ShowDialog() != DialogResult.OK)
                    return;   // kurulum yapılmadan uygulama kapanır
            }

            // Giriş ekranı (müşteri / yönetici / misafir)
            // Çıkış Yap denince ana pencere kapanır ve giriş ekranı yeniden açılır; pencere X ile kapatılırsa uygulama biter
            while (true)
            {
                using var giris = new GirisForm();
                if (giris.ShowDialog() != DialogResult.OK || giris.Oturum == null)
                    break;

                var anaForm = new AnaForm(giris.Oturum);
                Application.Run(anaForm);
                if (!anaForm.CikisYapildi)
                    break;
            }
        }
    }
}
