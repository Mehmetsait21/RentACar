using DevExpress.XtraGrid.Views.Grid;

namespace RentACar.UI
{
    /// <summary>Araç ve Kategori listelerinde ortak kullanılan grid ayarları.</summary>
    public static class GridYardimci
    {
        /// <summary>
        /// Gridi sadece okunur bir liste haline getirir:
        /// düzenleme panelden yapılır, tabloda hücre değiştirilemez.
        /// </summary>
        public static void OkunurListeYap(GridView gorunum)
        {
            gorunum.OptionsBehavior.AutoPopulateColumns = false;
            gorunum.OptionsBehavior.ReadOnly = true;                    // hücre düzenleme tamamen kapalı
            gorunum.OptionsBehavior.Editable = false;
            gorunum.OptionsDetail.EnableMasterViewMode = false;         // satır başındaki (+) işaretleri kapalı
            gorunum.OptionsSelection.EnableAppearanceFocusedCell = false; // hücre yerine tüm satır vurgulanır
            gorunum.OptionsSelection.EnableAppearanceFocusedRow = true;
            gorunum.OptionsView.ShowAutoFilterRow = true;               // otomatik filtre satırı
            gorunum.OptionsFind.AlwaysVisible = true;                   // arama paneli hep açık
            gorunum.OptionsView.ColumnAutoWidth = false;                // genişlik içeriğe göre ayarlanır
        }

        /// <summary>Sütun genişliklerini içeriğe göre otomatik ayarlar (veri yüklendikten sonra çağrılır).</summary>
        public static void SutunlariSigdir(GridView gorunum) => gorunum.BestFitColumns();
    }
}
