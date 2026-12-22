using System.Data;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;

namespace RentACar.UI
{
    /// <summary>Excel'deki tek sütun: başlık, satırdan değeri okuyan işlev ve (isteğe bağlı) sayı/tarih biçimi.</summary>
    public sealed record ExcelSutunu<T>(string Baslik, Func<T, object?> Deger, string? Bicim = null);

    /// <summary>
    /// Listeyi .xlsx dosyasına aktarır. Ekrandaki liste kart biçiminde olduğu için görünmeyen bir GridView kurulur
    /// ve DevExpress'in kendi Excel aktarımı kullanılır; tarih ve tutarlar Excel'de gerçek tarih/sayı olarak kalır.
    /// </summary>
    public static class ExcelAktarici
    {
        public static void Kaydet<T>(string dosya, IEnumerable<T> satirlar, IReadOnlyList<ExcelSutunu<T>> sutunlar)
        {
            var liste = satirlar.ToList();
            using var tablo = new DataTable();
            foreach (var s in sutunlar)
            {
                // Sütun türü ilk dolu değerden anlaşılır (tarih, sayı ya da metin)
                Type tur = liste.Select(s.Deger).FirstOrDefault(d => d != null)?.GetType() ?? typeof(string);
                tablo.Columns.Add(s.Baslik, tur);
            }
            foreach (T satir in liste)
                tablo.Rows.Add(sutunlar.Select(s => s.Deger(satir) ?? DBNull.Value).ToArray());

            using var grid = new GridControl { BindingContext = new BindingContext() };   // forma eklenmeden veri bağlanabilsin
            var gorunum = new GridView(grid);
            grid.MainView = gorunum;
            grid.DataSource = tablo;
            grid.ForceInitialize();
            gorunum.PopulateColumns();
            gorunum.OptionsView.ShowGroupPanel = false;
            gorunum.OptionsView.ColumnAutoWidth = false;
            for (int i = 0; i < sutunlar.Count; i++)
            {
                if (sutunlar[i].Bicim is not { } bicim) continue;
                var sutun = gorunum.Columns[i];
                sutun.DisplayFormat.FormatType = tablo.Columns[i].DataType == typeof(DateTime) ? FormatType.DateTime : FormatType.Numeric;
                sutun.DisplayFormat.FormatString = bicim;
            }
            gorunum.BestFitColumns();
            gorunum.ExportToXlsx(dosya);
        }

        /// <summary>Dosya adını sorar ve aktarır. Dosya Excel'de açıksa anlaşılır bir uyarı gösterir.</summary>
        public static void SorVeKaydet<T>(IWin32Window sahip, string dosyaAdi, IReadOnlyList<T> satirlar, IReadOnlyList<ExcelSutunu<T>> sutunlar)
        {
            if (satirlar.Count == 0)
            {
                FormYardimci.UyariGoster("Aktarılacak kayıt yok.");
                return;
            }

            using var pencere = new XtraSaveFileDialog
            {
                Title = "Excel'e Aktar",
                Filter = "Excel dosyası (*.xlsx)|*.xlsx",
                DefaultExt = "xlsx",
                FileName = $"{dosyaAdi}-{DateTime.Today:yyyy-MM-dd}.xlsx"
            };
            if (pencere.ShowDialog(sahip) != DialogResult.OK) return;

            try
            {
                Kaydet(pencere.FileName, satirlar, sutunlar);
                FormYardimci.BilgiGoster($"{satirlar.Count} kayıt Excel dosyasına aktarıldı:\n{pencere.FileName}");
            }
            catch (System.IO.IOException)
            {
                FormYardimci.UyariGoster("Dosya yazılamadı. Dosya Excel'de açıksa kapatıp tekrar deneyin.");
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Excel'e aktarılırken bir hata oluştu:\n" + ex.Message);
            }
        }
    }
}
