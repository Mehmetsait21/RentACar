using System.Drawing;
using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;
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

        private LayoutControl _yerlesim = null!;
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

            _yerlesim = new LayoutControl { Dock = DockStyle.Fill };
            _yerlesim.BeginUpdate();
            try
            {
                // Her satır, kartları yan yana dizen kenarlıksız bir gruptur
                SatirEkle(_toplamArac, _musait, _kirada, _bakimda);
                SatirEkle(_aktifKiralama, _bugunTeslim, _tahsilat);
                _yerlesim.Root.AddItem(new EmptySpaceItem());   // artan boşluk en alta gitsin
            }
            finally
            {
                _yerlesim.EndUpdate();
            }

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

        private void SatirEkle(params OzetKarti[] kartlar)
        {
            var satir = _yerlesim.Root.AddGroup();
            satir.GroupBordersVisible = false;

            // Tablo düzeni: her kart kendi sütununa girer ve sütunlar eşit yüzde alır,
            // böylece satırdaki kartların genişliği her zaman aynı olur
            satir.LayoutMode = DevExpress.XtraLayout.Utils.LayoutMode.Table;
            satir.OptionsTableLayoutGroup.RowDefinitions.Add(
                new DevExpress.XtraLayout.RowDefinition { SizeType = SizeType.AutoSize });
            for (int i = 0; i < kartlar.Length; i++)
            {
                satir.OptionsTableLayoutGroup.ColumnDefinitions.Add(new DevExpress.XtraLayout.ColumnDefinition
                {
                    SizeType = SizeType.Percent,
                    Width = 100.0 / kartlar.Length
                });
            }

            for (int i = 0; i < kartlar.Length; i++)
            {
                var oge = new LayoutControlItem(_yerlesim, kartlar[i]) { TextVisible = false };
                oge.SizeConstraintsType = SizeConstraintsType.Custom;
                oge.MinSize = new Size(120, 130);
                oge.MaxSize = new Size(0, 150);   // yükseklik sınırlı, genişlik serbest
                oge.OptionsTableLayoutItem.ColumnIndex = i;
                oge.OptionsTableLayoutItem.RowIndex = 0;
                satir.AddItem(oge);
            }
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
