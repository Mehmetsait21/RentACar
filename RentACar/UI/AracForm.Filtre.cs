using System.Drawing;
using System.Globalization;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using RentACar.Entities;

namespace RentACar.UI
{
    // Araçlar sayfasının filtre çubuğu: arama, kategori, vites, yakıt, sıralama, Kart/Liste ve Yeni Araç
    public partial class AracForm
    {
        private static readonly CultureInfo TrKultur = new("tr-TR");

        // Veritabanından gelen tüm araçlar (filtre değişince yeniden sorgulanmaz, bellekte süzülür)
        private List<AracGorunumu> _tumAraclar = new();

        private TextEdit _aramaEdit = null!;
        private FlowLayoutPanel _kategoriDugmeleri = null!;
        private ComboBoxEdit _vitesFiltre = null!;
        private ComboBoxEdit _yakitFiltre = null!;
        private ComboBoxEdit _siralamaFiltre = null!;
        private CheckButton _kartDugmesi = null!;
        private CheckButton _listeDugmesi = null!;
        private Panel _tarihBandi = null!;
        private LabelControl _tarihBandiYazisi = null!;

        private string? _seciliKategori;   // null = Tümü
        private bool _filtreYukleniyor;    // kategori düğmeleri kurulurken olaylar çalışmasın

        private Control FiltreCubuguOlustur()
        {
            var cubuk = new Panel { Dock = DockStyle.Top, Height = 66, Padding = new Padding(14, 10, 14, 10) };

            // Sağ taraf: görünüm değiştirici ve Yeni Araç
            var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 390, FlowDirection = FlowDirection.RightToLeft, WrapContents = false };

            var yeni = new SimpleButton { Text = "Yeni Araç", Size = new Size(130, 42) };
            yeni.ImageOptions.SvgImage = Simgeler.Al(Simgeler.Ekle);
            yeni.ImageOptions.SvgImageSize = new Size(18, 18);
            yeni.Click += (s, e) => YeniKayit();
            FormYardimci.DugmeyiOneCikar(yeni);

            _listeDugmesi = GorunumDugmesi("Liste", "svgimages/outlook%20inspired/listbullets.svg");
            _kartDugmesi = GorunumDugmesi("Kart", "svgimages/outlook%20inspired/card.svg");
            _kartDugmesi.Checked = true;
            _kartDugmesi.CheckedChanged += (s, e) => { if (_kartDugmesi.Checked) GorunumuDegistir(kart: true); };
            _listeDugmesi.CheckedChanged += (s, e) => { if (_listeDugmesi.Checked) GorunumuDegistir(kart: false); };

            // RightToLeft: ilk eklenen en sağda durur
            sag.Controls.Add(yeni);
            sag.Controls.Add(_listeDugmesi);
            sag.Controls.Add(_kartDugmesi);

            // Sol taraf: arama ve süzgeçler
            var sol = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, FlowDirection = FlowDirection.LeftToRight };

            _aramaEdit = new TextEdit { Width = 230 };
            _aramaEdit.Properties.NullValuePrompt = "Marka, model veya plaka ara...";
            _aramaEdit.Properties.NullValuePromptShowForEmptyValue = true;
            _aramaEdit.Properties.ShowNullValuePromptWhenFocused = true;
            _aramaEdit.Margin = new Padding(0, 6, 12, 0);
            _aramaEdit.EditValueChanged += (s, e) => FiltreUygula();

            _kategoriDugmeleri = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 3, 12, 0) };

            _vitesFiltre = FiltreKutusu(130, "Tüm Vitesler", "Manuel", "Otomatik");
            _yakitFiltre = FiltreKutusu(130, new[] { "Tüm Yakıtlar" }.Concat(Enum.GetValues<YakitTipi>().Select(EnumYardimci.Metin)).ToArray());
            _siralamaFiltre = FiltreKutusu(150, "Sıralama", "Fiyat: Artan", "Fiyat: Azalan");

            sol.Controls.Add(_aramaEdit);
            sol.Controls.Add(_kategoriDugmeleri);
            sol.Controls.Add(_vitesFiltre);
            sol.Controls.Add(_yakitFiltre);
            sol.Controls.Add(_siralamaFiltre);

            // Fill olan önce, kenara yaslanan sonra eklenir
            cubuk.Controls.Add(sol);
            cubuk.Controls.Add(sag);

            // Tarih filtresi bandı (Ana Sayfa'dan gelindiğinde görünür)
            _tarihBandi = new Panel { Dock = DockStyle.Top, Height = 38, Padding = new Padding(16, 4, 16, 4), Visible = false };
            var kaldir = new SimpleButton { Text = "Filtreyi Kaldır", Dock = DockStyle.Right, Width = 130 };
            kaldir.Click += (s, e) => TarihFiltresiniKaldir();
            _tarihBandiYazisi = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            _tarihBandiYazisi.Appearance.Font = Tema.Yazi(10.5F, FontStyle.Bold);
            _tarihBandiYazisi.Appearance.ForeColor = Tema.Altin;
            _tarihBandiYazisi.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            _tarihBandi.Controls.Add(_tarihBandiYazisi);
            _tarihBandi.Controls.Add(kaldir);

            var kap = new Panel { Dock = DockStyle.Top, AutoSize = true };
            kap.Controls.Add(cubuk);
            kap.Controls.Add(_tarihBandi);
            return kap;
        }

        private static CheckButton GorunumDugmesi(string yazi, string simge)
        {
            var dugme = new CheckButton { Text = yazi, GroupIndex = 1, Size = new Size(88, 42) };
            dugme.ImageOptions.SvgImage = Simgeler.Al(simge);
            dugme.ImageOptions.SvgImageSize = new Size(18, 18);
            return dugme;
        }

        // Listeden seçilen (yazı yazılamayan) süzgeç kutusu; ilk öğe "hepsi" anlamındadır
        private ComboBoxEdit FiltreKutusu(int genislik, params string[] ogeler)
        {
            var kutu = new ComboBoxEdit { Width = genislik };
            kutu.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            kutu.Properties.Items.AddRange(ogeler);
            kutu.SelectedIndex = 0;
            kutu.Margin = new Padding(0, 6, 12, 0);
            kutu.SelectedIndexChanged += (s, e) => FiltreUygula();
            return kutu;
        }

        // Kategori düğmeleri veritabanındaki kategorilerden kurulur; seçili olan altın renkli görünür
        private void KategoriDugmeleriniKur(IEnumerable<string> kategoriler)
        {
            _filtreYukleniyor = true;
            try
            {
                var adlar = new[] { "Tümü" }.Concat(kategoriler).ToList();
                if (_seciliKategori != null && !adlar.Contains(_seciliKategori))
                    _seciliKategori = null;

                _kategoriDugmeleri.SuspendLayout();
                foreach (Control eski in _kategoriDugmeleri.Controls.Cast<Control>().ToList())
                {
                    _kategoriDugmeleri.Controls.Remove(eski);
                    eski.Dispose();
                }

                foreach (string ad in adlar)
                {
                    var dugme = new SimpleButton { Text = ad, Size = new Size(Math.Max(76, ad.Length * 9 + 28), 34), Margin = new Padding(0, 0, 6, 0) };
                    bool secili = (ad == "Tümü" && _seciliKategori == null) || ad == _seciliKategori;
                    KategoriDugmesiniBoya(dugme, secili);
                    dugme.Click += (s, e) =>
                    {
                        _seciliKategori = ad == "Tümü" ? null : ad;
                        foreach (SimpleButton d in _kategoriDugmeleri.Controls.OfType<SimpleButton>())
                            KategoriDugmesiniBoya(d, d == dugme);
                        FiltreUygula();
                    };
                    _kategoriDugmeleri.Controls.Add(dugme);
                }
                _kategoriDugmeleri.ResumeLayout();
            }
            finally
            {
                _filtreYukleniyor = false;
            }
        }

        // Seçili kategori altın zeminli ve kalın yazılı, diğerleri temanın varsayılan görünümünde
        private static void KategoriDugmesiniBoya(SimpleButton dugme, bool secili)
        {
            dugme.Appearance.Options.UseBackColor = secili;
            dugme.Appearance.Options.UseForeColor = secili;
            dugme.Appearance.Options.UseFont = secili;
            if (secili)
            {
                dugme.Appearance.BackColor = Tema.Altin;
                dugme.Appearance.ForeColor = Tema.AltinUstuYazi;
                dugme.Appearance.Font = new Font(dugme.Font, FontStyle.Bold);
            }
        }

        // ---------------------------------------------------------------- Süzme ve sıralama

        /// <summary>Bellekteki araçları filtre çubuğuna göre süzer, sıralar ve her iki görünüme verir.</summary>
        private void FiltreUygula()
        {
            if (_filtreYukleniyor) return;

            IEnumerable<AracGorunumu> sonuc = _tumAraclar;

            string aranan = (_aramaEdit.Text ?? string.Empty).Trim();
            if (aranan.Length > 0)
                sonuc = sonuc.Where(a => Icerir(a.Marka, aranan) || Icerir(a.Model, aranan) ||
                                         Icerir(a.Plaka, aranan) || Icerir(a.KategoriAdi, aranan));

            if (_seciliKategori != null)
                sonuc = sonuc.Where(a => a.KategoriAdi == _seciliKategori);

            if (_vitesFiltre.SelectedIndex > 0)
                sonuc = sonuc.Where(a => a.VitesMetni == _vitesFiltre.Text);

            if (_yakitFiltre.SelectedIndex > 0)
                sonuc = sonuc.Where(a => a.YakitMetni == _yakitFiltre.Text);

            sonuc = _siralamaFiltre.SelectedIndex switch
            {
                1 => sonuc.OrderBy(a => a.GunlukUcret),
                2 => sonuc.OrderByDescending(a => a.GunlukUcret),
                _ => sonuc
            };

            _grid.DataSource = sonuc.ToList();
            if (_grid.MainView == _gorunum)
                GridYardimci.SutunlariSigdir(_gorunum);

            // Süzgeç değişince seçili araç korunur; yeni kayıt modunda panelde yazılanlar silinmesin diye seçim kalkar
            int satir = _seciliId != null ? Aktif.LocateByValue("Id", _seciliId.Value) : GridControl.InvalidRowHandle;
            Aktif.FocusedRowHandle = satir;
        }

        // Türkçe harflere duyarlı, büyük/küçük harf farkı gözetmeyen "içerir" kontrolü
        private static bool Icerir(string metin, string aranan) =>
            TrKultur.CompareInfo.IndexOf(metin, aranan, CompareOptions.IgnoreCase) >= 0;

        private void FiltreleriSifirla()
        {
            _filtreYukleniyor = true;
            try
            {
                _aramaEdit.Text = string.Empty;
                _vitesFiltre.SelectedIndex = 0;
                _yakitFiltre.SelectedIndex = 0;
                _siralamaFiltre.SelectedIndex = 0;
                _seciliKategori = null;
            }
            finally
            {
                _filtreYukleniyor = false;
            }
        }

        // ---------------------------------------------------------------- Kart / Liste

        private void GorunumuDegistir(bool kart)
        {
            _grid.MainView = kart ? _kartlar : _gorunum;
            if (!kart)
                GridYardimci.SutunlariSigdir(_gorunum);
        }

        // ---------------------------------------------------------------- Tarih filtresi bandı

        private void TarihBandiniGuncelle()
        {
            if (_tarihFiltresi is not { } f)
            {
                _tarihBandi.Visible = false;
                return;
            }

            string kategori = f.Kategori != null ? $" · Kategori: {f.Kategori}" : string.Empty;
            _tarihBandiYazisi.Text = $"{f.Baslangic:dd.MM.yyyy} – {f.Bitis:dd.MM.yyyy} tarihleri için müsait araçlar gösteriliyor{kategori}";
            _tarihBandi.Visible = true;
        }

        private void TarihFiltresiniKaldir()
        {
            _tarihFiltresi = null;
            ListeyiYenile(null);
        }
    }
}
