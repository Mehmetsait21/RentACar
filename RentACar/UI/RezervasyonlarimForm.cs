using System.Drawing;
using System.Globalization;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Tile;
using RentACar.Business;
using RentACar.Business.Vitrin;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>Rezervasyon kartında gösterilen tek kayıt (ekrana özel, hazır metinlerle).</summary>
    public sealed class RezervasyonSatiri
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        public RezervasyonSatiri(Kiralama k, IEnumerable<string> ekHizmetler)
        {
            Kiralama = k;
            Foto = AracFotografi.Getir(k.Arac.Plaka);
            Baslik = $"{k.Arac.Marka} {k.Arac.Model}";
            Kategori = k.Arac.Kategori?.Ad ?? string.Empty;
            // Tarih ve gün sayısı TEK metin alanında: şablonda aynı satırda iki ${...} kullanmak "$" kalıntısı bırakıyordu
            TarihMetni = $"{k.BaslangicTarihi:d MMMM yyyy} – {k.BitisTarihi:d MMMM yyyy}  ·  {k.GunSayisi} gün";
            TutarMetni = k.ToplamUcret.ToString("N0", Tr) + " ₺";
            OdenenMetni = k.OdenenTutar.ToString("N0", Tr) + " ₺";
            KalanMetni = k.KalanBorc.ToString("N0", Tr) + " ₺";

            // Görünür durum tarihlerden hesaplanır (şema değişmedi)
            Durum = KiralamaServisi.GorunurDurumuHesapla(k, DateTime.Today);
            DurumMetni = DurumGorunumu.Metin(Durum);
            DurumSinifi = DurumGorunumu.CssSinifi(Durum);

            RezNoMetni = string.IsNullOrWhiteSpace(k.RezervasyonNo) ? "Rezervasyon no: —" : $"Rezervasyon no: {k.RezervasyonNo}";
            string alis = SubeServisi.AdGetir(k.AlisSubesi), iade = SubeServisi.AdGetir(k.IadeSubesi ?? k.AlisSubesi);
            SubeMetni = alis == iade ? $"Alış ve iade: {alis}" : $"Alış: {alis}  ·  İade: {iade}";
            GuvenceMetni = $"Güvence: {k.GuvencePaketi?.Ad ?? "Yok"}";
            var ekler = ekHizmetler.ToList();
            EkHizmetMetni = ekler.Count == 0 ? "Ek hizmet: yok" : $"Ek hizmet: {string.Join(", ", ekler)}";
            GeriSayimMetni = KiralamaServisi.GeriSayimMetni(k, DateTime.Today) ?? string.Empty;
            // Ödeme alınmamış ve rezervasyon geçerliyse bilgi notu
            OdemeNotu = k.KalanBorc > 0 && Durum is GorunurDurum.TeslimBekliyor or GorunurDurum.Kullanimda
                ? "Ödeme teslimde şubede alınır" : string.Empty;
        }

        public Kiralama Kiralama { get; }
        public GorunurDurum Durum { get; }
        public Image Foto { get; }
        public string Baslik { get; }
        public string Kategori { get; }
        public string TarihMetni { get; }
        public string TutarMetni { get; }
        public string OdenenMetni { get; }
        public string KalanMetni { get; }
        public string DurumMetni { get; }
        public string DurumSinifi { get; }
        public string RezNoMetni { get; }
        public string SubeMetni { get; }
        public string GuvenceMetni { get; }
        public string EkHizmetMetni { get; }
        public string GeriSayimMetni { get; }
        public string OdemeNotu { get; }

        /// <summary>Yalnızca başlamamış (teslim bekleyen) onaylı rezervasyon iptal edilebilir.</summary>
        public bool IptalEdilebilir => Durum == GorunurDurum.TeslimBekliyor;
    }

    /// <summary>
    /// Müşterinin "Rezervasyonlarım" sayfası: yalnızca KENDİ kiralamaları, fotoğraflı kartlar ve
    /// "Aktif / Geçmiş / İptal" sekmeleriyle. Hiç rezervasyon yoksa boş durum ekranı gösterilir.
    /// </summary>
    public class RezervasyonlarimForm : XtraForm, ISayfa
    {
        private const int KartYuksekligi = 232;
        private const int Bosluk = 16;

        private readonly KiralamaServisi _servis = new();
        private readonly IOturum _oturum;

        private List<RezervasyonSatiri> _tumu = new();
        private KiralamaDurumu _seciliDurum = KiralamaDurumu.Aktif;

        private GridControl _grid = null!;
        private TileView _kartlar = null!;
        private Panel _sekmeler = null!;
        private Panel _bosEkran = null!;
        private LabelControl _sekmeBos = null!;
        private int _kartGenisligi;

        /// <summary>Boş durumdaki "Araçlara Göz At" düğmesine basılınca tetiklenir.</summary>
        public event Action? AraclaraGozAtIstendi;

        public RezervasyonlarimForm(IOturum oturum)
        {
            _oturum = oturum;
            Text = "Rezervasyonlarım";
            ArayuzuOlustur();
            Olcek.Uygula(this);

            // Yeni kiralama yapılınca / durum değişince liste yenilenir
            FormBildirici.KiralamaDegisti += Yenile;
            FormBildirici.OdemeDegisti += Yenile;
            FormClosed += (s, e) =>
            {
                FormBildirici.KiralamaDegisti -= Yenile;
                FormBildirici.OdemeDegisti -= Yenile;
            };
            Yenile();
        }

        public void SayfaGosterildi() => Yenile();

        private void ArayuzuOlustur()
        {
            var baslik = new LabelControl
            {
                Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 64,
                Padding = new Padding(24, 0, 0, 0), Text = "Rezervasyonlarım"
            };
            baslik.Appearance.Font = Tema.Baslik(20F);
            baslik.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            // Sekmeler: Aktif / Geçmiş / İptal
            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(24, 4, 0, 8) };
            foreach (var (yazi, durum) in new[] { ("Aktif", KiralamaDurumu.Aktif), ("Geçmiş", KiralamaDurumu.Tamamlandi), ("İptal", KiralamaDurumu.Iptal) })
            {
                var dugme = new CheckButton { Text = yazi, GroupIndex = 31, Size = new Size(130, 38), Margin = new Padding(0, 0, 10, 0), Checked = durum == _seciliDurum };
                dugme.Appearance.Font = Tema.Yazi(10.5F, FontStyle.Bold);
                dugme.CheckedChanged += (s, e) =>
                {
                    if (!dugme.Checked) return;
                    _seciliDurum = durum;
                    Goster();
                };
                flow.Controls.Add(dugme);
            }
            _sekmeler = new Panel { Dock = DockStyle.Top, Height = 54 };
            _sekmeler.Controls.Add(flow);

            _grid = new GridControl { Dock = DockStyle.Fill };
            KartlariOlustur();

            // Sekmede kayıt yoksa grid'in üstünde kısa bir yazı görünür
            _sekmeBos = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, Visible = false };
            _sekmeBos.Appearance.ForeColor = Tema.SolukYazi;
            _sekmeBos.Appearance.Font = Tema.Yazi(12F);
            _sekmeBos.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            _sekmeBos.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            _bosEkran = BosEkranOlustur();

            // Fill olanlar önce, üste yaslananlar sonra eklenir
            Controls.Add(_bosEkran);
            Controls.Add(_sekmeBos);
            Controls.Add(_grid);
            Controls.Add(_sekmeler);
            Controls.Add(baslik);
        }

        private void KartlariOlustur()
        {
            _kartlar = new TileView(_grid);
            _kartlar.OptionsTiles.HighlightFocusedTileStyle = HighlightFocusedTileStyle.None;   // köşeli odak çerçevesi çizilmez; seçili kartı şablondaki altın çerçeve gösterir
            _kartlar.OptionsTiles.ItemSize = new Size(700, KartYuksekligi);
            _kartlar.OptionsTiles.IndentBetweenItems = Bosluk;
            _kartlar.OptionsTiles.Padding = new Padding(24, 6, 24, 12);
            _kartlar.OptionsTiles.Orientation = Orientation.Vertical;
            _kartlar.OptionsTiles.ColumnCount = 0;
            _kartlar.OptionsTiles.RowCount = 0;
            _kartlar.OptionsTiles.HorizontalContentAlignment = HorzAlignment.Near;
            _kartlar.OptionsTiles.VerticalContentAlignment = VertAlignment.Top;
            _kartlar.OptionsTiles.ItemPadding = new Padding(0);
            foreach (var g in new[] { _kartlar.Appearance.ItemNormal, _kartlar.Appearance.ItemFocused, _kartlar.Appearance.ItemSelected, _kartlar.Appearance.ItemHovered, _kartlar.Appearance.ItemPressed })
            {
                g.BackColor = Color.Transparent; g.BorderColor = Color.Transparent;
                g.Options.UseBackColor = true; g.Options.UseBorderColor = true;
            }
            foreach (string alan in new[]
            {
                nameof(RezervasyonSatiri.Foto), nameof(RezervasyonSatiri.Baslik), nameof(RezervasyonSatiri.Kategori),
                nameof(RezervasyonSatiri.TarihMetni), nameof(RezervasyonSatiri.TutarMetni),
                nameof(RezervasyonSatiri.OdenenMetni), nameof(RezervasyonSatiri.KalanMetni), nameof(RezervasyonSatiri.DurumMetni),
                nameof(RezervasyonSatiri.RezNoMetni), nameof(RezervasyonSatiri.SubeMetni), nameof(RezervasyonSatiri.GuvenceMetni),
                nameof(RezervasyonSatiri.EkHizmetMetni), nameof(RezervasyonSatiri.GeriSayimMetni), nameof(RezervasyonSatiri.OdemeNotu)
            })
                _kartlar.Columns.AddField(alan);

            // Her ${...} kendi öğesinde tek başına durur (metin + alan karışımı yok)
            _kartlar.TileHtmlTemplate.Template = @"
<div class='kart'>
  <img class='foto' src='${Foto}' />
  <div class='bilgi'>
    <div class='ust'>
      <div class='baslik'>${Baslik}</div>
      <div id='durum' class='durum'>${DurumMetni}</div>
    </div>
    <div class='kategori'>${Kategori}</div>
    <div class='rezno'>${RezNoMetni}</div>
    <div class='tarih'>${TarihMetni}</div>
    <div class='satir'>${SubeMetni}</div>
    <div class='satir'>${GuvenceMetni}</div>
    <div class='satir'>${EkHizmetMetni}</div>
    <div class='para'>
      <div class='kutu'><div class='etiket'>Tutar</div><div class='deger'>${TutarMetni}</div></div>
      <div class='kutu'><div class='etiket'>Ödenen</div><div class='deger'>${OdenenMetni}</div></div>
      <div class='kutu'><div class='etiket'>Kalan Borç</div><div id='kalan' class='deger'>${KalanMetni}</div></div>
    </div>
    <div id='not' class='not'>${OdemeNotu}</div>
  </div>
  <div class='islem'>
    <div id='sayim' class='sayim'>${GeriSayimMetni}</div>
    <div id='detay' class='dugme detay'>Detay</div>
    <div id='sozlesme' class='dugme detay'>PDF Sözleşme</div>
    <div id='iptal' class='dugme iptal'>İptal Et</div>
  </div>
</div>";
            _kartlar.OptionsHtmlTemplate.ItemAutoHeight = false;
            Stil(700);

            _kartlar.ItemCustomize += (s, e) =>
            {
                if (_kartlar.GetRow(e.RowHandle) is not RezervasyonSatiri satir) return;

                if (e.HtmlElement.FindElementById("durum") is { } durum) durum.ClassName = satir.DurumSinifi;
                if (e.HtmlElement.FindElementById("kalan") is { } kalan)
                    kalan.ClassName = satir.Kiralama.KalanBorc > 0 ? "deger borc" : "deger odendi";
                if (e.HtmlElement.FindElementById("iptal") is { } iptal)
                    iptal.ClassName = satir.IptalEdilebilir ? "dugme iptal" : "dugme iptal gizli";
                if (e.HtmlElement.FindElementById("sozlesme") is { } sozlesme)   // iptal edilenin sözleşmesi olmaz
                    sozlesme.ClassName = satir.Durum == GorunurDurum.Iptal ? "dugme detay gizli" : "dugme detay";
                if (e.HtmlElement.FindElementById("not") is { } not)
                    not.ClassName = satir.OdemeNotu.Length > 0 ? "not" : "not gizli";
                if (e.HtmlElement.FindElementById("sayim") is { } sayim)
                    sayim.ClassName = satir.GeriSayimMetni.Length > 0 ? "sayim" : "sayim gizli";
            };
            _kartlar.HtmlElementMouseClick += KartTiklandi;

            _grid.ViewCollection.Add(_kartlar);
            _grid.MainView = _kartlar;
            _grid.SizeChanged += (s, e) => GenisligiAyarla();
        }

        // Pencere genişse iki sütun, dar ise tek sütun; kartlar genişliği paylaşır
        private void GenisligiAyarla()
        {
            int kullanilabilir = Olcek.Mantiksal(_grid.ClientSize.Width - SystemInformation.VerticalScrollBarWidth) - 48;   // 96 DPI ölçüsü
            if (kullanilabilir < 300) return;
            int sutun = kullanilabilir >= 1820 ? 2 : 1;
            int genislik = (kullanilabilir - Bosluk * (sutun - 1)) / sutun;
            if (genislik == _kartGenisligi) return;
            _kartGenisligi = genislik;
            _kartlar.OptionsTiles.ItemSize = new Size(genislik, KartYuksekligi);
            Stil(genislik);
        }

        private void Stil(int w)
        {
            w -= 4;   // CSS genişliği çerçeveyi (2 + 2 px) içermez; düşülmezse sağ kenar kesilir
            int bilgiGenislik = w - 230 - 170 - 40;
            _kartlar.TileHtmlTemplate.Styles = @"
.kart { display: flex; width: " + w + @"px; height: " + (KartYuksekligi - 4) + @"px; border-radius: 14px; background-color: #26262a; border: 2px solid #3c3c42; }
.foto { width: 230px; height: " + (KartYuksekligi - 6) + @"px; border-radius: 12px 0 0 12px; }
.bilgi { width: " + bilgiGenislik + @"px; padding: 12px 20px; }
.ust { display: flex; justify-content: space-between; }
.baslik { font-size: 15pt; font-weight: bold; color: #ffffff; }
" + DurumGorunumu.Css + @".kategori { font-size: 9pt; color: #c9a45c; margin-top: 2px; }
.rezno { font-size: 9pt; color: #a0a0a5; margin-top: 2px; }
.tarih { font-size: 10pt; color: #d0d0d5; margin-top: 4px; }
.satir { font-size: 9pt; color: #a0a0a5; margin-top: 2px; }
.para { display: flex; margin-top: 8px; }
.kutu { margin-right: 28px; }
.etiket { font-size: 8.5pt; color: #a0a0a5; }
.deger { font-size: 12pt; font-weight: bold; color: #ffffff; }
.borc { color: #e8963c; }
.odendi { color: #4cb078; }
.not { font-size: 9pt; color: #e8963c; margin-top: 4px; }
.islem { width: 170px; padding: 14px 16px 0 0; }
.sayim { font-size: 10pt; font-weight: bold; color: #c9a45c; text-align: center; margin-bottom: 10px; }
.dugme { width: 150px; text-align: center; margin-top: 8px; padding: 7px 0; border-radius: 8px; font-size: 10pt; font-weight: bold; }
.detay { border: 1px solid #c9a45c; color: #c9a45c; }
.detay:hover { background-color: #3a3426; }
.iptal { border: 1px solid #e06060; color: #e06060; }
.iptal:hover { background-color: #3a2a2c; }
.gizli { display: none; }
";
        }

        // ---------------------------------------------------------------- Boş durum

        private Panel BosEkranOlustur()
        {
            var panel = new Panel { Dock = DockStyle.Fill, Visible = false };
            var icerik = new Panel { Size = new Size(440, 300) };

            var simge = new SvgImageBox
            {
                Size = new Size(96, 96), Location = new Point(172, 0), SizeMode = SvgImageSizeMode.Zoom,
                SvgImage = Simgeler.Boya(Simgeler.Al(Simgeler.Kiralama)!, Tema.Altin)
            };
            var yazi = new LabelControl
            {
                Location = new Point(0, 116), Size = new Size(440, 100), AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true,
                Text = "<size=20><b>Henüz rezervasyonunuz yok</b></size><br><br>" +
                       $"<size=11><color={ColorTranslator.ToHtml(Tema.SolukYazi)}>Size uygun aracı bulun, ilk kiralamanızı birkaç adımda yapın.</color></size>"
            };
            yazi.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            yazi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            var dugme = FormYardimci.Dugme("Araçlara Göz At", Simgeler.Arac, () => AraclaraGozAtIstendi?.Invoke());
            dugme.Size = new Size(210, 46);
            dugme.Location = new Point(115, 230);
            FormYardimci.DugmeyiOneCikar(dugme);

            icerik.Controls.Add(simge);
            icerik.Controls.Add(yazi);
            icerik.Controls.Add(dugme);
            panel.Controls.Add(icerik);
            panel.Resize += (s, e) => icerik.Location = new Point((panel.Width - icerik.Width) / 2, Math.Max(0, (panel.Height - icerik.Height) / 2 - 20));
            return panel;
        }

        // ---------------------------------------------------------------- Veri

        private void Yenile()
        {
            try
            {
                if (_oturum.MusteriId is not int id) return;
                _tumu = _servis.MusteriKiralamalari(id).Select(k => new RezervasyonSatiri(k, _servis.EkHizmetAdlari(k.Id))).ToList();
                Goster();
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Rezervasyonlar yüklenirken bir hata oluştu:\n" + ex.Message);
            }
        }

        // Seçili sekmeye göre süzer; hiç kayıt yoksa boş durum ekranı gösterilir
        private void Goster()
        {
            bool hicYok = _tumu.Count == 0;
            _bosEkran.Visible = hicYok;
            _sekmeler.Visible = !hicYok;
            _grid.Visible = !hicYok;

            var liste = _tumu.Where(r => r.Kiralama.Durum == _seciliDurum).ToList();
            _grid.DataSource = liste;
            _sekmeBos.Visible = !hicYok && liste.Count == 0;
            _grid.Visible = !hicYok && liste.Count > 0;
            _sekmeBos.Text = _seciliDurum switch
            {
                KiralamaDurumu.Aktif => "Aktif rezervasyonunuz yok.",
                KiralamaDurumu.Tamamlandi => "Geçmiş rezervasyonunuz yok.",
                _ => "İptal ettiğiniz rezervasyon yok."
            };
            GenisligiAyarla();
        }

        private void KartTiklandi(object? sender, TileViewHtmlElementMouseEventArgs e)
        {
            if (_kartlar.GetRow(e.RowHandle) is not RezervasyonSatiri satir) return;
            if (e.ElementId == "detay") { DetayiAc(satir); return; }
            if (e.ElementId == "sozlesme") { SozlesmeOnizlemeForm.Ac(this, satir.Kiralama.Id); return; }
            if (e.ElementId != "iptal" || !satir.IptalEdilebilir)
                return;
            if (_oturum.MusteriId is not int musteriId) return;

            var cevap = XtraMessageBox.Show(
                $"{satir.Baslik} için {satir.TarihMetni} tarihli rezervasyonunuzu iptal etmek istiyor musunuz?",
                "Rezervasyonu İptal Et", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (cevap != DialogResult.Yes) return;

            try
            {
                _servis.MusteriKiralamasiniIptalEt(musteriId, satir.Kiralama.Id);
                FormBildirici.KiralamaDegistiBildir();   // listeler ve araç durumu yenilenir
                FormYardimci.BilgiGoster("Rezervasyonunuz iptal edildi.");
            }
            catch (IsKuraliException ex)
            {
                FormYardimci.UyariGoster(ex.Message);   // ör. ödemesi alınmış, başlamış
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Rezervasyon iptal edilirken bir hata oluştu:\n" + ex.Message);
            }
        }

        /// <summary>Kartın "Detay" düğmesi: tam fiyat dökümünü ayrı pencerede gösterir.</summary>
        private void DetayiAc(RezervasyonSatiri satir)
        {
            try
            {
                var dokum = _servis.KiralamaDokumuGetir(satir.Kiralama.Id);
                using var form = new RezervasyonDetayForm(satir, dokum);
                form.ShowDialog(this);
            }
            catch (IsKuraliException ex) { FormYardimci.UyariGoster(ex.Message); }
            catch (Exception ex) { FormYardimci.HataGoster("Rezervasyon detayı açılırken bir hata oluştu:\n" + ex.Message); }
        }
    }
}
