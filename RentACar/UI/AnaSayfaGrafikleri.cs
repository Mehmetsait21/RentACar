using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Ana Sayfa'daki iki DevExpress ChartControl grafiği: "Filo Durumu" halka grafiği ve
    /// "Kategoriye Göre Gelir" çubuk grafiği. Renkler koyu temaya ve altın vurguya göre seçilmiştir.
    /// </summary>
    public class AnaSayfaGrafikleri
    {
        private readonly ChartControl _filoGrafigi = Grafik();
        private readonly ChartControl _gelirGrafigi = Grafik();

        /// <summary>Başlıklı iki grafik kutusunu yan yana (eşit genişlikte) döndürür.</summary>
        public Control Olustur()
        {
            var satir = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
            satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            satir.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var sol = Kutu("Filo Durumu", _filoGrafigi);
            var sag = Kutu("Kategoriye Göre Gelir", _gelirGrafigi);
            sol.Margin = new Padding(0, 0, 8, 0);
            sag.Margin = new Padding(8, 0, 0, 0);
            satir.Controls.Add(sol, 0, 0);
            satir.Controls.Add(sag, 1, 0);
            return satir;
        }

        /// <summary>Halka grafiğini günceller: durum adı ve araç sayısı.</summary>
        public void FiloyuYaz(int musait, int kirada, int bakimda)
        {
            var seri = new Series("Filo", ViewType.Doughnut);
            seri.Points.Add(new SeriesPoint("Müsait", musait) { Color = Tema.Basarili });
            seri.Points.Add(new SeriesPoint("Kirada", kirada) { Color = Tema.Uyari });
            seri.Points.Add(new SeriesPoint("Bakımda", bakimda) { Color = Tema.Tehlike });
            seri.Label.TextPattern = "{V}";
            seri.LegendTextPattern = "{A}";
            ((DoughnutSeriesView)seri.View).HoleRadiusPercent = 62;

            _filoGrafigi.Series.Clear();
            _filoGrafigi.Series.Add(seri);
            _filoGrafigi.Legend.Visibility = DefaultBoolean.True;
            _filoGrafigi.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Right;
            _filoGrafigi.Legend.AlignmentVertical = LegendAlignmentVertical.Center;
            _filoGrafigi.Legend.BackColor = Color.Transparent;
            _filoGrafigi.Legend.Border.Visibility = DefaultBoolean.False;
            _filoGrafigi.Legend.TextColor = Tema.AcikYazi;
            _filoGrafigi.Legend.Font = Tema.Yazi(11F);
        }

        /// <summary>Çubuk grafiğini günceller: her kategori için tahsil edilen tutar.</summary>
        public void GeliriYaz(IEnumerable<(string Kategori, decimal Tutar)> gelirler)
        {
            var seri = new Series("Gelir", ViewType.Bar) { ArgumentScaleType = ScaleType.Qualitative };
            foreach (var (kategori, tutar) in gelirler)
                seri.Points.Add(new SeriesPoint(kategori, (double)tutar));

            ((BarSeriesView)seri.View).Color = Tema.Altin;       // altın vurgu
            ((BarSeriesView)seri.View).BarWidth = 0.55;
            seri.Label.TextPattern = "{V:N0} ₺";
            seri.Label.TextColor = Tema.AcikYazi;
            seri.LabelsVisibility = DefaultBoolean.True;

            _gelirGrafigi.Series.Clear();
            _gelirGrafigi.Series.Add(seri);
            _gelirGrafigi.Legend.Visibility = DefaultBoolean.False;

            if (_gelirGrafigi.Diagram is XYDiagram diyagram)
            {
                diyagram.AxisY.Label.TextPattern = "{V:N0}";
                diyagram.AxisY.GridLines.Color = Color.FromArgb(60, 255, 255, 255);
                diyagram.AxisX.Label.TextColor = Tema.SolukYazi;
                diyagram.AxisY.Label.TextColor = Tema.SolukYazi;
            }
        }

        private static ChartControl Grafik()
        {
            var grafik = new ChartControl { Dock = DockStyle.Fill };
            grafik.BorderOptions.Visibility = DefaultBoolean.False;
            grafik.BackColor = Color.Transparent;
            return grafik;
        }

        // Başlıklı kutu: GroupControl'ün başlığı grafiğin üstünde yazılır
        private static GroupControl Kutu(string baslik, Control icerik)
        {
            var kutu = new GroupControl { Text = baslik, Dock = DockStyle.Fill };
            kutu.AppearanceCaption.Font = Tema.Baslik(12F);
            kutu.AppearanceCaption.ForeColor = Tema.AcikYazi;
            kutu.Controls.Add(icerik);
            return kutu;
        }
    }
}
