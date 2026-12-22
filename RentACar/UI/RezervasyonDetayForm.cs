using System.Drawing;
using System.Globalization;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using RentACar.Business.FiyatHesaplama;

namespace RentACar.UI
{
    /// <summary>Rezervasyonun tam fiyat dökümü: kalem kalem tutarlar, toplam, ödenen ve kalan.</summary>
    public class RezervasyonDetayForm : XtraForm
    {
        private static readonly CultureInfo Tr = new("tr-TR");
        private static string Para(decimal t) => (t < 0 ? "−" : "") + Math.Abs(t).ToString("N0", Tr) + " ₺";

        public RezervasyonDetayForm(RezervasyonSatiri satir, FiyatDokumu dokum)
        {
            Text = "Rezervasyon Detayı";
            Size = new Size(560, 620);
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = MaximizeBox = false;

            var k = satir.Kiralama;
            var ust = new LabelControl
            {
                Dock = DockStyle.Top, Height = 130, AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true, Padding = new Padding(16, 12, 16, 0),
                Text = $"<size=16><b>{satir.Baslik}</b></size><br>" +
                       $"<color={ColorTranslator.ToHtml(Tema.SolukYazi)}>{satir.RezNoMetni}<br>{satir.TarihMetni}<br>{satir.SubeMetni}<br>{satir.GuvenceMetni}</color>"
            };

            // Kalemler tablosu
            var grid = new GridControl { Dock = DockStyle.Fill };
            var gorunum = new GridView(grid) { OptionsView = { ShowGroupPanel = false, ShowIndicator = false }, OptionsBehavior = { Editable = false } };
            grid.MainView = gorunum;
            var satirlar = dokum.Kalemler.Select(x => new { Kalem = x.Ad, Tutar = Para(x.Tutar) }).ToList();
            // Sütunlar açıkça tanımlanır: grid henüz forma eklenmediği için otomatik sütun oluşmaz (PopulateColumns boş kalırdı)
            gorunum.OptionsBehavior.AutoPopulateColumns = false;
            FormYardimci.SutunEkle(gorunum, "Kalem", "Kalem", 340);
            var tutar = FormYardimci.SutunEkle(gorunum, "Tutar", "Tutar", 140);
            tutar.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
            grid.DataSource = satirlar;
            gorunum.OptionsView.ShowColumnHeaders = false;

            var alt = new LabelControl
            {
                Dock = DockStyle.Bottom, Height = 110, AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true, Padding = new Padding(16, 8, 16, 8),
                Text = $"<size=11>Toplam: <b>{satir.TutarMetni}</b><br>Ödenen: <b>{satir.OdenenMetni}</b><br>Kalan borç: <b>{satir.KalanMetni}</b></size>" +
                       (satir.OdemeNotu.Length > 0 ? $"<br><color={ColorTranslator.ToHtml(Tema.Uyari)}>{satir.OdemeNotu}</color>" : "")
            };
            var kapat = FormYardimci.Dugme("Kapat", Simgeler.Iptal, Close);
            kapat.Dock = DockStyle.Bottom; kapat.Height = 40;

            Controls.Add(grid);
            Controls.Add(alt);
            Controls.Add(kapat);
            Controls.Add(ust);
            Olcek.Uygula(this);
            PencereYerlesimi.EkranaSigdir(this);
        }
    }
}
