using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>Listede gösterilen tek satır (ekrana özel, hazır metinlerle).</summary>
    public sealed class SonKiralamaSatiri
    {
        public Image Foto { get; init; } = null!;
        public string Arac { get; init; } = string.Empty;
        public string Musteri { get; init; } = string.Empty;
        public string Tarihler { get; init; } = string.Empty;
        public decimal Tutar { get; init; }
        public GorunurDurum Durum { get; init; }
    }

    /// <summary>
    /// Ana Sayfa'nın altındaki "Son Kiralamalar" listesi: küçük araç fotoğrafı, müşteri, tarih aralığı,
    /// tutar ve renkli durum rozeti. GridControl kullanılır; salt okunurdur.
    /// </summary>
    public class SonKiralamalarListesi
    {
        private GridControl _grid = null!;
        private GridView _gorunum = null!;

        public Control Olustur()
        {
            _grid = new GridControl { Dock = DockStyle.Fill };
            _gorunum = new GridView(_grid);
            _grid.MainView = _gorunum;
            _grid.ViewCollection.Add(_gorunum);

            // Sadece gösterim: düzenleme, filtre, arama ve seçim vurgusu kapalı
            _gorunum.OptionsBehavior.AutoPopulateColumns = false;
            _gorunum.OptionsBehavior.Editable = false;
            _gorunum.OptionsBehavior.ReadOnly = true;
            _gorunum.OptionsSelection.EnableAppearanceFocusedRow = false;
            _gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
            _gorunum.OptionsView.ShowGroupPanel = false;
            _gorunum.OptionsView.ShowIndicator = false;
            _gorunum.OptionsView.ColumnAutoWidth = true;
            _gorunum.OptionsCustomization.AllowSort = false;
            _gorunum.OptionsCustomization.AllowFilter = false;
            _gorunum.OptionsCustomization.AllowColumnMoving = false;
            _gorunum.RowHeight = 60;

            // Fotoğraf sütunu: resim kutusu
            var foto = FormYardimci.SutunEkle(_gorunum, nameof(SonKiralamaSatiri.Foto), "", 90);
            var resimKutusu = new RepositoryItemPictureEdit { SizeMode = DevExpress.XtraEditors.Controls.PictureSizeMode.Zoom, ShowMenu = false };
            _grid.RepositoryItems.Add(resimKutusu);
            foto.ColumnEdit = resimKutusu;
            foto.MinWidth = foto.MaxWidth = 100;

            var arac = FormYardimci.SutunEkle(_gorunum, nameof(SonKiralamaSatiri.Arac), "Araç", 180);
            var musteri = FormYardimci.SutunEkle(_gorunum, nameof(SonKiralamaSatiri.Musteri), "Müşteri", 180);
            var tarih = FormYardimci.SutunEkle(_gorunum, nameof(SonKiralamaSatiri.Tarihler), "Tarih Aralığı", 200);
            var tutar = FormYardimci.SutunEkle(_gorunum, nameof(SonKiralamaSatiri.Tutar), "Tutar", 120);
            var durum = FormYardimci.SutunEkle(_gorunum, nameof(SonKiralamaSatiri.Durum), "Durum", 120);

            tutar.DisplayFormat.FormatType = FormatType.Numeric;
            tutar.DisplayFormat.FormatString = "#,##0 ₺";
            tutar.AppearanceCell.TextOptions.HAlignment = HorzAlignment.Far;
            tutar.AppearanceHeader.TextOptions.HAlignment = HorzAlignment.Far;
            arac.AppearanceCell.Font = Tema.Yazi(10.5F, FontStyle.Bold);
            foreach (var sutun in new[] { arac, musteri, tarih, tutar, durum })
                sutun.AppearanceCell.TextOptions.VAlignment = VertAlignment.Center;
            tutar.AppearanceCell.ForeColor = Tema.Altin;

            _gorunum.CustomDrawCell += DurumRozetiCiz;
            return _grid;
        }

        /// <summary>Son kiralamaları listeye yazar.</summary>
        public void Yaz(IEnumerable<Kiralama> kiralamalar)
        {
            _grid.DataSource = kiralamalar.Select(k => new SonKiralamaSatiri
            {
                Foto = AracFotografi.Getir(k.Arac.Plaka),
                Arac = $"{k.Arac.Marka} {k.Arac.Model}",
                Musteri = $"{k.Musteri.Ad} {k.Musteri.Soyad}",
                Tarihler = $"{k.BaslangicTarihi:dd.MM.yyyy} – {k.BitisTarihi:dd.MM.yyyy}",
                Tutar = k.ToplamUcret,
                Durum = KiralamaServisi.GorunurDurumuHesapla(k, DateTime.Today)   // Kullanımda / Gecikmiş / Teslim Bekliyor ...
            }).ToList();
        }

        // Durum sütunu: düz yazı yerine renkli, yuvarlak köşeli rozet çizilir
        private void DurumRozetiCiz(object? sender, RowCellCustomDrawEventArgs e)
        {
            if (e.Column.FieldName != nameof(SonKiralamaSatiri.Durum) || e.CellValue is not GorunurDurum durum)
                return;

            e.DisplayText = string.Empty;   // hücrenin kendi yazısı rozetin altında ikinci kez görünmesin
            e.DefaultDraw();                // hücre zemini normal çizilir, rozet üstüne eklenir
            e.Handled = true;

            // Kiralamalar sayfasıyla aynı ad ve renkler
            Color renk = DurumGorunumu.Renk(durum);
            string metin = DurumGorunumu.KisaMetin(durum);

            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var yazi = Tema.Yazi(9.5F, FontStyle.Bold);
            SizeF olcu = g.MeasureString(metin, yazi);
            int genislik = (int)olcu.Width + Olcek.Px(26), yukseklik = Olcek.Px(26);
            var rozet = new RectangleF(
                e.Bounds.Left + Olcek.Px(8), e.Bounds.Top + (e.Bounds.Height - yukseklik) / 2f, genislik, yukseklik);

            using var yol = CizimYardimci.YuvarlakDikdortgen(rozet, yukseklik / 2f);
            using var zemin = new SolidBrush(Color.FromArgb(48, renk));
            using var kenar = new Pen(renk, 1.1f);
            using var firca = new SolidBrush(renk);
            g.FillPath(zemin, yol);
            g.DrawPath(kenar, yol);
            g.DrawString(metin, yazi, firca, rozet.Left + Olcek.Px(13), rozet.Top + (yukseklik - olcu.Height) / 2f);
        }
    }
}
