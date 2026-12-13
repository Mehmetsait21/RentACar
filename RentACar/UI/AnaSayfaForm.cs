using System.Drawing;
using System.Globalization;
using DevExpress.XtraEditors;
using RentACar.Business;

namespace RentACar.UI
{
    /// <summary>
    /// Uygulama açılınca görünen özet sayfası: kartlar halinde araç, kiralama ve tahsilat rakamları.
    /// Veriyi sadece AnaSayfaServisi'nden alır; veritabanına doğrudan erişmez.
    /// </summary>
    public class AnaSayfaForm : XtraForm
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        private readonly AnaSayfaServisi _servis = new();

        private TableLayoutPanel _yerlesim = null!;
        private OzetKarti _toplamArac = null!;
        private OzetKarti _musait = null!;
        private OzetKarti _kirada = null!;
        private OzetKarti _bakimda = null!;
        private OzetKarti _aktifKiralama = null!;
        private OzetKarti _bugunTeslim = null!;
        private OzetKarti _tahsilat = null!;

        public AnaSayfaForm()
        {
            Text = "Ana Sayfa";
            Size = new Size(1100, 600);

            ArayuzuOlustur();
            Yenile();
        }

        private void ArayuzuOlustur()
        {
            _toplamArac = new OzetKarti("Toplam Araç", Color.SteelBlue);
            _musait = new OzetKarti("Müsait Araç", Color.SeaGreen);
            _kirada = new OzetKarti("Kirada Araç", Color.DarkOrange);
            _bakimda = new OzetKarti("Bakımdaki Araç", Color.IndianRed);
            _aktifKiralama = new OzetKarti("Aktif Kiralama", Color.SteelBlue);
            _bugunTeslim = new OzetKarti("Bugün Teslim Edilecek", Color.DarkOrange);
            _tahsilat = new OzetKarti("Toplam Tahsilat", Color.SeaGreen);

            var baslik = new LabelControl
            {
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.None,
                Height = 56,
                Text = "Genel Durum",
                Padding = new Padding(16, 0, 0, 0)
            };
            baslik.Appearance.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            baslik.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

            // Dış tablo: 2 satır, her biri yüksekliğin yarısı; pencere büyüyünce orantılı büyür
            _yerlesim = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(12)
            };
            _yerlesim.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            _yerlesim.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            _yerlesim.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            _yerlesim.Controls.Add(SatirOlustur(_toplamArac, _musait, _kirada, _bakimda), 0, 0);   // üst satır: 4 sütun
            _yerlesim.Controls.Add(SatirOlustur(_aktifKiralama, _bugunTeslim, _tahsilat), 0, 1);    // alt satır: 3 sütun

            // Fill olan önce, üste yaslanan başlık sonra eklenir
            Controls.Add(_yerlesim);
            Controls.Add(baslik);

            // Sekmeye dönünce veya başka formda kiralama/ödeme değişince rakamlar güncellenir.
            // Form kapanınca abonelik kaldırılır; yoksa kapalı form bellekte kalır.
            Activated += (s, e) => Yenile();
            FormBildirici.KiralamaDegisti += Yenile;
            FormBildirici.OdemeDegisti += Yenile;
            FormClosed += (s, e) =>
            {
                FormBildirici.KiralamaDegisti -= Yenile;
                FormBildirici.OdemeDegisti -= Yenile;
            };
        }

        /// <summary>
        /// Kartları tek satırda eşit genişlikli sütunlara yerleştirir
        /// (4 kart için her sütun %25, 3 kart için %33,3).
        /// </summary>
        private static TableLayoutPanel SatirOlustur(params OzetKarti[] kartlar)
        {
            var satir = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = kartlar.Length,
                RowCount = 1
            };
            satir.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            for (int i = 0; i < kartlar.Length; i++)
            {
                satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / kartlar.Length));
                kartlar[i].Dock = DockStyle.Fill;
                kartlar[i].Margin = new Padding(8);   // kartlar arası boşluk
                satir.Controls.Add(kartlar[i], i, 0);
            }
            return satir;
        }

        /// <summary>Rakamları servisten alıp kartlara yazar.</summary>
        private void Yenile()
        {
            try
            {
                AnaSayfaOzeti ozet = _servis.OzetGetir();

                _toplamArac.DegerYaz(ozet.ToplamArac.ToString());
                _musait.DegerYaz(ozet.MusaitArac.ToString());
                _kirada.DegerYaz(ozet.KiradaArac.ToString());
                _bakimda.DegerYaz(ozet.BakimdaArac.ToString());
                _aktifKiralama.DegerYaz(ozet.AktifKiralama.ToString());
                _bugunTeslim.DegerYaz(ozet.BugunTeslimEdilecek.ToString());
                _tahsilat.DegerYaz(ozet.ToplamTahsilat.ToString("N2", Tr) + " ₺");
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Ana Sayfa özeti yüklenirken bir hata oluştu:\n" + ex.Message);
            }
        }
    }
}
