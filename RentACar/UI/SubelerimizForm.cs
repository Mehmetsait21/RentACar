using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Tile;
using RentACar.Business.Vitrin;

namespace RentACar.UI
{
    /// <summary>
    /// Şubelerimiz sayfası: solda aranabilir şube listesi (TileView kartları), sağda seçili şubenin detay kartı.
    /// Veriyi SubeServisi verir (web sitesiyle aynı kaynak).
    /// </summary>
    public class SubelerimizForm : XtraForm
    {
        private const int ListeGenisligi = 480;

        private readonly SubeServisi _servis = new();
        private GridControl _grid = null!;
        private TileView _liste = null!;
        private TextEdit _arama = null!;

        // Sağ detay kartı
        private LabelControl _detayAd = null!;
        private Rozet _detayTur = null!;
        private LabelControl _detayBilgi = null!;
        private SimpleButton _adresKopyala = null!;
        private SimpleButton _telefonKopyala = null!;
        private XtraScrollableControl _detayIcerik = null!;
        private LabelControl _bos = null!;

        public SubelerimizForm()
        {
            Text = "Şubelerimiz";
            ArayuzuOlustur();
            Olcek.Uygula(this);
            Ara();
        }

        private void ArayuzuOlustur()
        {
            var baslik = new LabelControl
            {
                Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 64,
                Padding = new Padding(24, 0, 0, 0), Text = "Şubelerimiz"
            };
            baslik.Appearance.Font = Tema.Baslik(20F);
            baslik.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            // ---- Sol: şehir arama + liste
            _arama = new TextEdit { Dock = DockStyle.Fill };
            _arama.Properties.NullValuePrompt = "Şehir veya şube ara...";
            _arama.Properties.NullValuePromptShowForEmptyValue = true;
            _arama.Properties.ShowNullValuePromptWhenFocused = true;
            _arama.Properties.Appearance.Font = Tema.Yazi(10.5F);
            _arama.EditValueChanged += (s, e) => Ara();
            var aramaKap = new Panel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(0, 4, 0, 6) };
            aramaKap.Controls.Add(_arama);

            _grid = new GridControl { Dock = DockStyle.Fill };
            _liste = new TileView(_grid);
            _liste.OptionsTiles.HighlightFocusedTileStyle = HighlightFocusedTileStyle.None;   // köşeli odak çerçevesi çizilmez; seçili kartı şablondaki altın çerçeve gösterir
            _liste.OptionsTiles.ItemSize = new Size(ListeGenisligi - 40, 150);
            _liste.OptionsTiles.IndentBetweenItems = 10;
            _liste.OptionsTiles.Padding = new Padding(0, 4, 0, 4);
            _liste.OptionsTiles.Orientation = Orientation.Vertical;
            _liste.OptionsTiles.ColumnCount = 1;
            _liste.OptionsTiles.RowCount = 0;
            _liste.OptionsTiles.ItemPadding = new Padding(0);
            foreach (string alan in new[] { nameof(Sube.Ad), nameof(Sube.Tur), nameof(Sube.Adres), nameof(Sube.CalismaSaatleri), nameof(Sube.Telefon) })
                _liste.Columns.AddField(alan);
            foreach (var g in new[] { _liste.Appearance.ItemNormal, _liste.Appearance.ItemFocused, _liste.Appearance.ItemSelected, _liste.Appearance.ItemHovered, _liste.Appearance.ItemPressed })
            {
                g.BackColor = Color.Transparent; g.BorderColor = Color.Transparent;
                g.Options.UseBackColor = true; g.Options.UseBorderColor = true;
            }
            _liste.TileHtmlTemplate.Template = @"
<div id='kart' class='kart'>
  <div class='ust'><span class='ad'>${Ad}</span></div>
  <div class='turSatiri'><div id='tur' class='tur'>${Tur}</div></div>
  <div class='adres'>${Adres}</div>
  <div class='saat'>${CalismaSaatleri}</div>
  <div class='tel'>${Telefon}</div>
</div>";
            _liste.TileHtmlTemplate.Styles = ListeStili(ListeGenisligi - 40);
            _liste.OptionsHtmlTemplate.ItemAutoHeight = false;
            _liste.ItemCustomize += (s, e) =>
            {
                var kart = e.HtmlElement.FindElementById("kart");
                if (kart != null)
                    kart.ClassName = e.RowHandle == _liste.FocusedRowHandle ? "kart secili" : "kart";
                if (_liste.GetRow(e.RowHandle) is Sube sube && e.HtmlElement.FindElementById("tur") is { } tur)
                    tur.ClassName = sube.Tur == "Havalimanı" ? "tur havalimani" : "tur";
            };
            _liste.FocusedRowChanged += (s, e) => DetayiGoster(_liste.GetFocusedRow() as Sube);
            _grid.ViewCollection.Add(_liste);
            _grid.MainView = _liste;

            var sol = new Panel { Dock = DockStyle.Left, Width = ListeGenisligi, Padding = new Padding(24, 0, 0, 12) };
            // Liste pencerenin %40'ı kadardır (sınırlar içinde); kart genişliği de ona uyar
            Resize += (s, e) => sol.Width = Math.Clamp(ClientSize.Width * 2 / 5, Olcek.Px(350), Olcek.Px(600));
            _grid.SizeChanged += (s, e) =>
            {
                int w = Olcek.Mantiksal(_grid.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
                if (w < 200 || w == _liste.OptionsTiles.ItemSize.Width) return;
                _liste.OptionsTiles.ItemSize = new Size(w, 150);
                _liste.TileHtmlTemplate.Styles = ListeStili(w);
            };
            sol.Controls.Add(_grid);
            sol.Controls.Add(aramaKap);

            // ---- Sağ: detay kartı
            var sag = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 50, 24, 24) };
            // Çok geniş ekranda detay kartı en fazla 900 px olur; satırlar aşırı uzamaz
            sag.Resize += (s, e) => sag.Padding = new Padding(sag.Padding.Left, sag.Padding.Top,
                Math.Max(Olcek.Px(24), sag.Width - sag.Padding.Left - Olcek.Px(900)), sag.Padding.Bottom);
            var kartPanel = new PanelControl { Dock = DockStyle.Fill, BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder };
            kartPanel.Appearance.BackColor = Color.FromArgb(38, 38, 42);
            kartPanel.Appearance.Options.UseBackColor = true;

            _detayIcerik = new XtraScrollableControl { Dock = DockStyle.Fill, Padding = new Padding(32, 28, 32, 24), BackColor = Color.FromArgb(38, 38, 42) };
            _detayAd = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 48 };
            _detayAd.Appearance.Font = Tema.Baslik(22F);
            _detayAd.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            _detayAd.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            var turKap = new Panel { Dock = DockStyle.Top, Height = 40, BackColor = Color.FromArgb(38, 38, 42) };
            _detayTur = new Rozet { Location = new Point(0, 6) };
            turKap.Controls.Add(_detayTur);

            _detayBilgi = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 250, AllowHtmlString = true };
            _detayBilgi.Appearance.TextOptions.VAlignment = VertAlignment.Top;
            _detayBilgi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            _adresKopyala = FormYardimci.Dugme("Adresi Kopyala", Simgeler.Sube, () => Kopyala(_secili?.Adres, "Adres"));
            _telefonKopyala = FormYardimci.Dugme("Telefonu Kopyala", Simgeler.Kullanici, () => Kopyala(_secili?.Telefon, "Telefon"));
            var dugmeler = new FlowLayoutPanel { BackColor = Color.FromArgb(38, 38, 42) };
            _adresKopyala.Size = new Size(170, 40);
            _telefonKopyala.Size = new Size(190, 40);
            dugmeler.Controls.Add(_adresKopyala);
            dugmeler.Controls.Add(_telefonKopyala);

            // Top olanlar ters sırayla dizilir: en altta görünecek önce eklenir
            _detayIcerik.Controls.Add(new IkiYanliSatir(dugmeler));   // sığmazsa ikinci düğme alt satıra iner
            _detayIcerik.Controls.Add(_detayBilgi);
            _detayIcerik.Controls.Add(turKap);
            _detayIcerik.Controls.Add(_detayAd);
            kartPanel.Controls.Add(_detayIcerik);

            // Hiç şube bulunamayınca gösterilen yazı
            _bos = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, Text = "Aramanıza uygun şube bulunamadı.", Visible = false };
            _bos.Appearance.ForeColor = Tema.SolukYazi;
            _bos.Appearance.Font = Tema.Yazi(12F);
            _bos.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            _bos.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            kartPanel.Controls.Add(_bos);
            sag.Controls.Add(kartPanel);

            // Fill olan önce, kenara yaslananlar sonra eklenir
            Controls.Add(sag);
            Controls.Add(sol);
            Controls.Add(baslik);
        }

        // width/height iç boşluğu (padding) ve kenarlığı içermez; kart sığsın diye 2×16 + 2×12 px elle düşülür
        private static string ListeStili(int genislik) => @"
.kart { width: " + (genislik - 36) + @"px; height: 122px; border-radius: 12px; background-color: #26262a; border: 2px solid #3c3c42; padding: 12px 16px; }
.secili { border: 2px solid #c9a45c; background-color: #2e2c28; }
.ad { font-size: 12pt; font-weight: bold; color: #ffffff; }
.turSatiri { display: flex; margin-top: 4px; }
.tur { padding: 2px 10px; border-radius: 10px; background-color: #3a3a40; color: #dddddd; font-size: 8.5pt; font-weight: bold; }
.havalimani { background-color: #c9a45c; color: #1c160a; }
.adres { margin-top: 6px; font-size: 9pt; color: #c8c8cd; }
.saat { margin-top: 4px; font-size: 9pt; color: #a0a0a5; }
.tel { margin-top: 4px; font-size: 9.5pt; font-weight: bold; color: #c9a45c; }
";

        private Sube? _secili;

        private void Ara()
        {
            try
            {
                var sonuc = _servis.Ara(_arama?.Text).ToList();
                _grid.DataSource = sonuc;
                _bos.Visible = sonuc.Count == 0;
                _detayIcerik.Visible = sonuc.Count > 0;
                DetayiGoster(sonuc.FirstOrDefault());
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Şubeler yüklenirken bir hata oluştu:\n" + ex.Message);
            }
        }

        private void DetayiGoster(Sube? sube)
        {
            _secili = sube;
            if (sube == null) return;

            _detayAd.Text = sube.Ad;
            _detayTur.Ayarla(sube.Tur, sube.Tur == "Havalimanı" ? Tema.Altin : Color.FromArgb(70, 70, 78),
                sube.Tur == "Havalimanı" ? Tema.AltinUstuYazi : Tema.AcikYazi);

            string soluk = ColorTranslator.ToHtml(Tema.SolukYazi);
            string altin = ColorTranslator.ToHtml(Tema.Altin);
            // Metin olduğu gibi yazılır: HtmlEncode Türkçe harfleri "&#214;" yapar, LabelControl bunu geri çevirmez
            string Kutu(string baslik, string metin) =>
                $"<size=9><b><color={altin}>{baslik}</color></b></size><br><size=12>{metin}</size><br><br>";
            _detayBilgi.Text = Kutu("ŞEHİR", sube.Sehir) + Kutu("ADRES", sube.Adres) +
                               Kutu("ÇALIŞMA SAATLERİ", sube.CalismaSaatleri) + Kutu("TELEFON", sube.Telefon);
        }

        // Panoya kopyalama: pano başka uygulama tarafından kilitliyse kullanıcıya Türkçe uyarı verilir
        private static void Kopyala(string? metin, string ad)
        {
            if (string.IsNullOrEmpty(metin)) return;
            try
            {
                Clipboard.SetText(metin);
                FormYardimci.BilgiGoster(ad + " panoya kopyalandı.");
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                FormYardimci.UyariGoster(ad + " panoya kopyalanamadı.");
            }
        }
    }
}
