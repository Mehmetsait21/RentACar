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
        private SimpleButton _yeniDugme = null!;

        private string? _seciliKategori;   // null = Tümü
        private bool _filtreYukleniyor;    // kategori düğmeleri kurulurken olaylar çalışmasın

        private Control FiltreCubuguOlustur()
        {
            // İki satır: üstte arama + Kart/Liste + Yeni Araç, altta kategori düğmeleri + açılır listeler.
            // Her satır ayrı panel olduğu için hiçbir şey dar pencerede kesilmez.
            var cubuk = new Panel { Dock = DockStyle.Top, Height = 104, Padding = new Padding(14, 8, 14, 6) };

            // ---- Üst satır
            var ust = new Panel { Dock = DockStyle.Top, Height = 44 };

            _aramaEdit = new TextEdit { Dock = DockStyle.Fill };
            _aramaEdit.Properties.NullValuePrompt = "Marka, model, plaka veya kategori ara...";
            _aramaEdit.Properties.NullValuePromptShowForEmptyValue = true;
            _aramaEdit.Properties.ShowNullValuePromptWhenFocused = true;
            _aramaEdit.Properties.Appearance.Font = Tema.Yazi(10.5F);
            _aramaEdit.EditValueChanged += (s, e) => FiltreUygula();
            var aramaKap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 3, 12, 3) };
            aramaKap.Controls.Add(_aramaEdit);

            _kartDugmesi = GorunumDugmesi("Kart", "svgimages/outlook%20inspired/card.svg");
            _listeDugmesi = GorunumDugmesi("Liste", "svgimages/outlook%20inspired/listbullets.svg");
            _kartDugmesi.Checked = true;
            _kartDugmesi.CheckedChanged += (s, e) => { if (_kartDugmesi.Checked) GorunumuDegistir(kart: true); };
            _listeDugmesi.CheckedChanged += (s, e) => { if (_listeDugmesi.Checked) GorunumuDegistir(kart: false); };

            var yeni = new SimpleButton { Text = "Yeni Araç", Size = new Size(130, 36), Margin = new Padding(8, 0, 0, 0) };
            yeni.ImageOptions.SvgImage = Simgeler.Al("svgimages/icon%20builder/actions_add.svg");
            yeni.ImageOptions.SvgImageSize = new Size(18, 18);
            yeni.Click += (s, e) => YeniKayit();
            FormYardimci.DugmeyiOneCikar(yeni);
            _yeniDugme = yeni;

            var ustSag = new FlowLayoutPanel
            {
                Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 4, 0, 0)
            };
            ustSag.Controls.Add(_kartDugmesi);
            ustSag.Controls.Add(_listeDugmesi);
            ustSag.Controls.Add(yeni);

            // Fill olan önce, kenara yaslanan sonra eklenir
            ust.Controls.Add(aramaKap);
            ust.Controls.Add(ustSag);

            // ---- Alt satır
            var alt = new Panel { Dock = DockStyle.Top, Height = 44 };

            _kategoriDugmeleri = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Padding = new Padding(0, 4, 0, 0) };

            _vitesFiltre = FiltreKutusu(140, "Tüm Vitesler", "Manuel", "Otomatik");
            _yakitFiltre = FiltreKutusu(140, new[] { "Tüm Yakıtlar" }.Concat(Enum.GetValues<YakitTipi>().Select(EnumYardimci.Metin)).ToArray());
            _siralamaFiltre = FiltreKutusu(150, "Sıralama", "Fiyat: Artan", "Fiyat: Azalan", "Yeni Eklenen");

            var altSag = new FlowLayoutPanel
            {
                Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 4, 0, 0)
            };
            altSag.Controls.Add(_vitesFiltre);
            altSag.Controls.Add(_yakitFiltre);
            altSag.Controls.Add(_siralamaFiltre);

            alt.Controls.Add(_kategoriDugmeleri);
            alt.Controls.Add(altSag);

            // Top olanlar ters sırayla dizilir: alt satır önce eklenir
            cubuk.Controls.Add(alt);
            cubuk.Controls.Add(ust);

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
            var dugme = new CheckButton { Text = yazi, GroupIndex = 1, Size = new Size(84, 36), Margin = new Padding(8, 0, 0, 0) };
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
            kutu.Margin = new Padding(8, 4, 0, 0);
            kutu.SelectedIndexChanged += (s, e) => FiltreUygula();
            return kutu;
        }

        // Kategori düğmeleri veritabanındaki kategorilerden kurulur; seçili olan altın renkli görünür
        private void KategoriDugmeleriniKur(IEnumerable<string> kategoriler)
        {
            _filtreYukleniyor = true;
            try
            {
                // Sıra sabit: Tümü, Ekonomik, Orta Sınıf, SUV, Lüks (bilinmeyen kategoriler sona eklenir)
                string[] sira = { "Ekonomik", "Orta Sınıf", "SUV", "Lüks" };
                var adlar = new[] { "Tümü" }
                    .Concat(kategoriler.OrderBy(k => Array.IndexOf(sira, k) < 0 ? int.MaxValue : Array.IndexOf(sira, k)).ThenBy(k => k))
                    .ToList();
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
                    var dugme = new SimpleButton { Text = ad, Tag = ad, Size = new Size(Math.Max(84, (ad.Length + 5) * 9 + 24), 34), Margin = new Padding(0, 0, 6, 0) };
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
                KategoriSayilariniYaz();
            }
            finally
            {
                _filtreYukleniyor = false;
            }
        }

        // Düğme yazılarına araç sayısı eklenir: "SUV (6)". Sayılar bellekteki tüm araçlardan (LINQ GroupBy) hesaplanır.
        private void KategoriSayilariniYaz()
        {
            var sayilar = _tumAraclar.GroupBy(a => a.KategoriAdi).ToDictionary(g => g.Key, g => g.Count());
            foreach (SimpleButton d in _kategoriDugmeleri.Controls.OfType<SimpleButton>())
            {
                string ad = (string)d.Tag!;
                int adet = ad == "Tümü" ? _tumAraclar.Count : (sayilar.TryGetValue(ad, out int n) ? n : 0);
                d.Text = $"{ad} ({adet})";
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

            int? onceki = _seciliId;   // veri yeniden bağlanınca odak değişir; seçili araç buradan geri bulunur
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
                3 => sonuc.OrderByDescending(a => a.Id),   // en son eklenen en başta
                _ => sonuc
            };

            _grid.DataSource = sonuc.ToList();
            if (_grid.MainView == _gorunum)
                GridYardimci.SutunlariSigdir(_gorunum);

            // Süzgeç değişince seçili araç korunur (süzgeçte kalmadıysa seçim kalkar)
            int satir = onceki != null ? Aktif.LocateByValue("Id", onceki.Value) : GridControl.InvalidRowHandle;
            Aktif.FocusedRowHandle = satir;
            _seciliId = satir != GridControl.InvalidRowHandle ? onceki : null;
        }

        // Türkçe harflere duyarlı, büyük/küçük harf farkı gözetmeyen "içerir" kontrolü
        private static bool Icerir(string metin, string aranan) =>
            TrKultur.CompareInfo.IndexOf(metin, aranan, CompareOptions.IgnoreCase) >= 0;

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
