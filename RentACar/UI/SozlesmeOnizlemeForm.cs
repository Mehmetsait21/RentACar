using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrinting.Preview;
using DevExpress.XtraReports.UI;
using RentACar.Business;

namespace RentACar.UI
{
    /// <summary>
    /// PDF sözleşmenin önizleme penceresi: sayfa ekranda görünür, "PDF Olarak Kaydet" ile dosyaya yazılır, istenirse yazdırılır.
    /// Kiralamalar detayı, Rezervasyonlarım ve sihirbazın başarı ekranı Ac metodunu kullanır.
    /// </summary>
    public sealed class SozlesmeOnizlemeForm : XtraForm
    {
        private readonly SozlesmeRaporu _rapor;
        private readonly string _rezervasyonNo;

        /// <summary>Sözleşmeyi hazırlar ve önizlemeyi açar; hata olursa Türkçe mesaj gösterir.</summary>
        public static void Ac(IWin32Window sahip, int kiralamaId)
        {
            try
            {
                using var form = new SozlesmeOnizlemeForm(new KiralamaServisi().SozlesmeBilgisiGetir(kiralamaId));
                form.ShowDialog(sahip);
            }
            catch (IsKuraliException ex) { FormYardimci.UyariGoster(ex.Message); }
            catch (Exception ex) { FormYardimci.HataGoster("Sözleşme hazırlanırken bir hata oluştu:\n" + ex.Message); }
        }

        public SozlesmeOnizlemeForm(SozlesmeBilgisi bilgi)
        {
            _rezervasyonNo = bilgi.RezervasyonNo;
            Text = $"Kiralama Sözleşmesi - {bilgi.RezervasyonNo}";
            Size = new Size(940, 860);
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;

            _rapor = new SozlesmeRaporu(bilgi);
            _rapor.CreateDocument();
            var gorunum = new DocumentViewer { Dock = DockStyle.Fill, DocumentSource = _rapor };

            var kaydet = FormYardimci.Dugme("PDF Olarak Kaydet", Simgeler.Kaydet, PdfKaydet);
            FormYardimci.DugmeyiOneCikar(kaydet);
            var yazdir = FormYardimci.Dugme("Yazdır", Simgeler.Yazdir, Yazdir);
            var kapat = FormYardimci.Dugme("Kapat", Simgeler.Iptal, Close);

            // Düğmeler sağa yaslı; Dock.Right olduğu için ilk eklenen en solda kalır
            var serit = new Panel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(16, 10, 16, 10) };
            foreach (var (dugme, genislik) in new[] { (kaydet, 210), (yazdir, 130), (kapat, 120) })
            {
                dugme.Dock = DockStyle.Right;
                dugme.Width = genislik;
                serit.Controls.Add(dugme);
                if (dugme != kapat) serit.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 10 });
            }

            Controls.Add(gorunum);
            Controls.Add(serit);
            Olcek.Uygula(this);
            PencereYerlesimi.EkranaSigdir(this);
            Shown += (s, e) => gorunum.ExecCommand(PrintingSystemCommand.ZoomToPageWidth);
        }

        private void PdfKaydet()
        {
            using var pencere = new XtraSaveFileDialog
            {
                Title = "Sözleşmeyi PDF Olarak Kaydet",
                Filter = "PDF dosyası (*.pdf)|*.pdf",
                DefaultExt = "pdf",
                FileName = $"Sozlesme-{_rezervasyonNo}.pdf"
            };
            if (pencere.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                _rapor.ExportToPdf(pencere.FileName);
                FormYardimci.BilgiGoster($"Sözleşme kaydedildi:\n{pencere.FileName}");
            }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
            {
                FormYardimci.UyariGoster("Dosya yazılamadı. PDF başka bir programda açıksa kapatın ya da başka bir klasör seçin.");
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("PDF kaydedilirken bir hata oluştu:\n" + ex.Message);
            }
        }

        private void Yazdir()
        {
            try { new ReportPrintTool(_rapor).PrintDialog(); }
            catch (Exception ex) { FormYardimci.HataGoster("Yazdırılırken bir hata oluştu:\n" + ex.Message); }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) _rapor.Dispose();   // görüntüleyici kapandıktan sonra
        }
    }
}
