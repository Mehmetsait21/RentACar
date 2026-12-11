using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Localization;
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

            // Modern DevExpress teması (WXI) tüm formlara uygulanır
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI);

            // Grid yazıları (arama, filtre, menü...) Türkçe görünsün
            GridLocalizer.Active = new TurkceGridLocalizer();

            // Veritabanını hazırla; hata olursa kullanıcıya Türkçe mesaj göster ve kapat
            try
            {
                VeritabaniBaslatici.Baslat();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show(
                    "Veritabanı hazırlanırken bir hata oluştu:\n" + ex.Message,
                    "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Application.Run(new AnaForm());
        }
    }
}
