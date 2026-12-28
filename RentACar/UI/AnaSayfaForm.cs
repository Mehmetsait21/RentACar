using System.Drawing;
using System.Globalization;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using RentACar.Business;
using RentACar.Entities;


namespace RentACar.UI
{
    /// <summary>
    /// Uygulama açılınca görünen karşılama sayfası: hero alanı (selamlama + Hızlı Kiralama), özet kartları,
    /// grafikler ve son kiralamalar. Veriyi sadece Business katmanındaki servislerden alır.
    /// </summary>
    public partial class AnaSayfaForm : XtraForm, ISayfa
    {
        private readonly IOturum _oturum;
        private readonly bool _yonetimOzeti;   // tahsilat, grafikler ve kiralama listesi sadece yetkili oturumlara gösterilir

        private static readonly CultureInfo Tr = new("tr-TR");

        private readonly AnaSayfaServisi _servis = new();
        private readonly AracServisi _aracServisi = new();
        private readonly KategoriServisi _kategoriServisi = new();
        private readonly KiralamaServisi _kiralamaServisi = new();

        // Sayfa dikey olarak üst üste dizilen bölümlerden oluşur; sığmazsa kaydırılır
        private XtraScrollableControl _kaydirma = null!;

        // Hero
        private HeroPaneli _hero = null!;
        private LabelControl _selamlama = null!;
        private LabelControl _tarih = null!;
        private LabelControl _ozetCumle = null!;

        // İstatistik kartları
        private IstatistikKarti _musaitKart = null!;
        private IstatistikKarti _kiradaKart = null!;
        private IstatistikKarti _aktifKart = null!;
        private IstatistikKarti _tahsilatKart = null!;
        private IstatistikKarti _buAyKart = null!;
        private IstatistikKarti _bugunDonecekKart = null!;

        private readonly SonKiralamalarListesi _sonKiralamalar = new();

        // Demo verileri şeridi (yalnızca yetkili oturumda ve veriler yüklenmemişken görünür)
        private readonly DemoVeriServisi _demoVeri = new();
        private Panel? _demoSeridi;

        // Grafikler
        private readonly AnaSayfaGrafikleri _grafikler = new();

        // Hızlı Kiralama kutusu
        private DateEdit _alisEdit = null!;
        private DateEdit _iadeEdit = null!;
        private ComboBoxEdit _kategoriEdit = null!;

        /// <summary>"Müsait Araçları Göster" denince tetiklenir: alış, iade, kategori adı (null = tümü).</summary>
        public event Action<DateTime, DateTime, string?>? MusaitAraclarIstendi;

        /// <summary>Bir istatistik kartına tıklanınca tetiklenir: açılması istenen sayfa.</summary>
        public event Action<HedefSayfa>? SayfaIstendi;

        public AnaSayfaForm(IOturum oturum)
        {
            _oturum = oturum;
            _yonetimOzeti = oturum.Yapabilir(Islem.YonetimOzetiniGor);

            Text = "Ana Sayfa";
            Size = new Size(1100, 700);

            ArayuzuOlustur();
            Olcek.Uygula(this);
            Yenile();
        }

        // ---------------------------------------------------------------- Arayüz

        private void ArayuzuOlustur()
        {
            _kaydirma = new XtraScrollableControl { Dock = DockStyle.Fill, AutoScroll = true };

            // Dock=Top olan bölümler eklenme sırasının tersine dizilir: en son eklenen en üstte durur.
            // Bu yüzden aşağıdan yukarıya doğru eklenir.
            if (!_yonetimOzeti)
                MusteriBolumleriniOlustur();   // müşteri: yaklaşan rezervasyon, öne çıkan araçlar, kampanyalar

            if (_yonetimOzeti)
            {
                var sonKutu = new GroupControl { Text = "Son Kiralamalar" };
                sonKutu.AppearanceCaption.Font = Tema.Baslik(12F);
                sonKutu.AppearanceCaption.ForeColor = Tema.AcikYazi;
                var liste = _sonKiralamalar.Olustur();
                liste.Dock = DockStyle.Fill;
                sonKutu.Controls.Add(liste);
                _kaydirma.Controls.Add(Bolum(sonKutu, 420));
                _kaydirma.Controls.Add(Bolum(_grafikler.Olustur(), 360));
                _kaydirma.Controls.Add(Bolum(_grafikler.Son30GunOlustur(), 300));
                _kaydirma.Controls.Add(Bolum(KartlariOlustur()));
            }
            if (_oturum.Yapabilir(Islem.DemoVeriYukle))
                _kaydirma.Controls.Add(_demoSeridi = Bolum(DemoSeridiOlustur(), DemoSeridiYuksekligi));
            _kaydirma.Controls.Add(Bolum(HeroOlustur(), 340));
            Controls.Add(_kaydirma);

            // Sayfaya dönünce ya da başka formda kiralama/ödeme değişince veriler güncellenir.
            // Form kapanınca abonelik kaldırılır; yoksa kapalı form bellekte kalır.
            FormBildirici.KiralamaDegisti += Yenile;
            FormBildirici.OdemeDegisti += Yenile;
            FormClosed += (s, e) =>
            {
                FormBildirici.KiralamaDegisti -= Yenile;
                FormBildirici.OdemeDegisti -= Yenile;
            };
        }

        public void SayfaGosterildi() => Yenile();

        // Bir bölümü kenar boşluklarıyla sarar (Dock=Top: yüksekliği sabit, genişliği sayfa kadar)
        private Panel Bolum(Control icerik, int yukseklik)
        {
            var kap = new Panel
            {
                Dock = DockStyle.Top,
                Height = yukseklik,
                Padding = new Padding(20, 10, 20, 10),
                BackColor = Color.Transparent
            };
            icerik.Dock = DockStyle.Fill;
            kap.Controls.Add(icerik);
            kap.SizeChanged += (s, e) => KaydirmaBoyunuYaz();
            return kap;
        }

        // Kart ızgarası olan bölüm: kartlar alt satıra inince bölüm de uzar
        private Panel Bolum(KartIzgarasi izgara, Control? baslik = null)
        {
            Panel kap = Bolum((Control)izgara, 100);
            izgara.Dock = DockStyle.Top;
            if (baslik != null) kap.Controls.Add(baslik);
            izgara.SizeChanged += (s, e) => kap.Height = izgara.Height + (baslik?.Height ?? 0) + kap.Padding.Vertical;
            return kap;
        }

        // Dock=Top bölümler kaydırma alanına otomatik sayılmaz; toplam yükseklik elle bildirilir
        private void KaydirmaBoyunuYaz() =>
            _kaydirma.AutoScrollMinSize = new Size(0, _kaydirma.Controls.OfType<Panel>().Sum(p => p.Height));

        // ---------------------------------------------------------------- Hero

        private Control HeroOlustur()
        {
            _hero = new HeroPaneli();

            // Sağ: Hızlı Kiralama kutusu
            var kutu = HizliKiralamaOlustur();
            kutu.Dock = DockStyle.Right;
            kutu.Width = 400;

            // Sağ kutunun çevresinde boşluk bırakmak için saydam bir sarmalayıcı
            var kutuKap = new Panel { Dock = DockStyle.Right, Width = 430, Padding = new Padding(0, 22, 26, 22), BackColor = Color.Transparent };
            kutuKap.Controls.Add(kutu);

            // Sol: selamlama, tarih ve özet cümle
            var yazilar = new Panel { Dock = DockStyle.Fill, Padding = new Padding(36, 0, 0, 0), BackColor = Color.Transparent };

            _ozetCumle = HeroYazisi(Tema.Yazi(13F), Color.FromArgb(225, 225, 230), 70);
            _tarih = HeroYazisi(Tema.Yazi(12F, FontStyle.Bold), Tema.Altin, 32);
            _selamlama = HeroYazisi(Tema.Baslik(34F), Tema.AcikYazi, 70);

            // Üstten alta: selamlama, tarih, özet (Dock=Top olduğu için tersten eklenir)
            var bosluk = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Color.Transparent };
            yazilar.Controls.Add(_ozetCumle);
            yazilar.Controls.Add(_tarih);
            yazilar.Controls.Add(_selamlama);
            yazilar.Controls.Add(bosluk);
            // Dar pencerede uzun adlar kesilmesin diye selamlama yazısı küçülür
            yazilar.Resize += (s, e) => _selamlama.Appearance.Font = Tema.Baslik(yazilar.Width < Olcek.Px(560) ? 24F : 34F);

            // Fill olan önce, kenara yaslanan sonra eklenir
            _hero.Controls.Add(yazilar);
            _hero.Controls.Add(kutuKap);
            return _hero;
        }

        private static LabelControl HeroYazisi(Font font, Color renk, int yukseklik)
        {
            var yazi = new LabelControl
            {
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.None,
                Height = yukseklik
            };
            yazi.Appearance.Font = font;
            yazi.Appearance.ForeColor = renk;
            yazi.Appearance.BackColor = Color.Transparent;
            yazi.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            yazi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            return yazi;
        }

        private Control HizliKiralamaOlustur()
        {
            var kutu = new CamKutu { Padding = new Padding(22, 14, 22, 16) };

            // Tarih seçiciler: geçmiş tarih seçilemez
            _alisEdit = TarihEditoru(DateTime.Today);
            _iadeEdit = TarihEditoru(DateTime.Today.AddDays(3));
            _alisEdit.EditValueChanged += (s, e) =>
            {
                // İade tarihi alıştan önce kalmasın
                if (_alisEdit.EditValue is DateTime alis && _iadeEdit.EditValue is DateTime iade && iade < alis)
                    _iadeEdit.EditValue = alis;
            };

            _kategoriEdit = new ComboBoxEdit();
            _kategoriEdit.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;   // sadece listeden seçilir
            _kategoriEdit.Properties.Items.Add("Tümü");
            _kategoriEdit.SelectedIndex = 0;

            var dugme = new SimpleButton { Text = "Müsait Araçları Göster", Height = 48, MinimumSize = new Size(0, 48), Dock = DockStyle.Fill };
            dugme.ImageOptions.SvgImage = Simgeler.Al("svgimages/icon%20builder/actions_find.svg");
            dugme.ImageOptions.SvgImageSize = new Size(20, 20);
            dugme.Click += (s, e) => MusaitAraclariGoster();
            FormYardimci.DugmeyiOneCikar(dugme);

            // 2 sütunlu tablo: üstte başlık, ardından etiket + alan çiftleri
            var tablo = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 6,
                BackColor = Color.Transparent
            };
            tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            // Son satır (düğme) kalan yüksekliği alır; sabit toplam taşıp düğmeyi kesmesin diye en az 64 px kalır
            foreach (int yukseklik in new[] { 34, 20, 36, 22, 36 })
                tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, yukseklik));
            tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var baslik = KutuEtiketi("Hızlı Kiralama", Tema.Baslik(14F), Tema.AcikYazi);
            tablo.Controls.Add(baslik, 0, 0);
            tablo.SetColumnSpan(baslik, 2);

            tablo.Controls.Add(KutuEtiketi("Alış Tarihi", Tema.Yazi(9F), Tema.SolukYazi), 0, 1);
            tablo.Controls.Add(KutuEtiketi("İade Tarihi", Tema.Yazi(9F), Tema.SolukYazi), 1, 1);
            _alisEdit.Margin = new Padding(0, 0, 6, 0);
            _iadeEdit.Margin = new Padding(6, 0, 0, 0);
            tablo.Controls.Add(_alisEdit, 0, 2);
            tablo.Controls.Add(_iadeEdit, 1, 2);

            var kategoriEtiketi = KutuEtiketi("Kategori", Tema.Yazi(9F), Tema.SolukYazi);
            tablo.Controls.Add(kategoriEtiketi, 0, 3);
            tablo.SetColumnSpan(kategoriEtiketi, 2);
            tablo.Controls.Add(_kategoriEdit, 0, 4);
            tablo.SetColumnSpan(_kategoriEdit, 2);

            dugme.Margin = new Padding(0, 14, 0, 0);
            tablo.Controls.Add(dugme, 0, 5);
            tablo.SetColumnSpan(dugme, 2);

            _kategoriEdit.Dock = DockStyle.Fill;
            _alisEdit.Dock = DockStyle.Fill;
            _iadeEdit.Dock = DockStyle.Fill;

            kutu.Controls.Add(tablo);
            return kutu;
        }

        private static DateEdit TarihEditoru(DateTime varsayilan)
        {
            var edit = new DateEdit { EditValue = varsayilan };
            edit.Properties.MinValue = DateTime.Today;
            edit.Properties.VistaDisplayMode = DefaultBoolean.False;
            edit.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
            edit.Properties.DisplayFormat.FormatType = FormatType.DateTime;
            edit.Properties.EditFormat.FormatString = "dd.MM.yyyy";
            edit.Properties.EditFormat.FormatType = FormatType.DateTime;
            edit.Properties.Mask.EditMask = "dd.MM.yyyy";
            edit.Properties.Mask.UseMaskAsDisplayFormat = true;
            return edit;
        }

        private static LabelControl KutuEtiketi(string metin, Font font, Color renk)
        {
            var etiket = new LabelControl { Text = metin, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            etiket.Appearance.Font = font;
            etiket.Appearance.ForeColor = renk;
            etiket.Appearance.BackColor = Color.Transparent;
            etiket.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            return etiket;
        }

        // "Müsait Araçları Göster": tarihleri doğrular, sonra Araçlar sayfasını açması için duyurur
        private void MusaitAraclariGoster()
        {
            try
            {
                if (_alisEdit.EditValue is not DateTime alis || _iadeEdit.EditValue is not DateTime iade)
                {
                    FormYardimci.UyariGoster("Lütfen alış ve iade tarihlerini seçin.");
                    return;
                }
                if (alis.Date < DateTime.Today)
                {
                    FormYardimci.UyariGoster("Alış tarihi geçmiş bir tarih olamaz.");
                    return;
                }
                if (iade.Date < alis.Date)
                {
                    FormYardimci.UyariGoster("İade tarihi alış tarihinden önce olamaz.");
                    return;
                }

                string? kategori = _kategoriEdit.SelectedIndex > 0 ? _kategoriEdit.Text : null;
                MusaitAraclarIstendi?.Invoke(alis.Date, iade.Date, kategori);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Müsait araçlar açılırken bir hata oluştu:\n" + ex.Message);
            }
        }

        // ---------------------------------------------------------------- İstatistik kartları

        // 6 kart üçerli iki satırda dizilir (dar pencerede ikişerli); kartlara tıklayınca ilgili sayfa açılır
        private KartIzgarasi KartlariOlustur()
        {
            _musaitKart = new IstatistikKarti("Müsait Araç", "svgimages/icon%20builder/actions_checkcircled.svg", Tema.Basarili);
            _kiradaKart = new IstatistikKarti("Kirada", Simgeler.Kirala, Tema.Tehlike);
            _aktifKart = new IstatistikKarti("Aktif Kiralama", Simgeler.Kiralama, Tema.Altin);
            _tahsilatKart = new IstatistikKarti("Toplam Tahsilat", "svgimages/dashboards/currency.svg", Tema.Basarili);
            _buAyKart = new IstatistikKarti("Bu Ay Gelir", "svgimages/dashboards/currency.svg", Tema.Altin);
            _bugunDonecekKart = new IstatistikKarti("Bugün Dönecek", Simgeler.Kiralama, Tema.Uyari);

            _musaitKart.Tiklandi += (s, e) => SayfaIstendi?.Invoke(HedefSayfa.Araclar);
            _kiradaKart.Tiklandi += (s, e) => SayfaIstendi?.Invoke(HedefSayfa.Araclar);
            _aktifKart.Tiklandi += (s, e) => SayfaIstendi?.Invoke(HedefSayfa.Kiralamalar);
            _tahsilatKart.Tiklandi += (s, e) => SayfaIstendi?.Invoke(HedefSayfa.Kiralamalar);
            _buAyKart.Tiklandi += (s, e) => SayfaIstendi?.Invoke(HedefSayfa.Kiralamalar);
            _bugunDonecekKart.Tiklandi += (s, e) => SayfaIstendi?.Invoke(HedefSayfa.Kiralamalar);

            var izgara = new KartIzgarasi(enAzGenislik: 205, satirYuksekligi: 92, aralik: 14, enCokSutun: 3) { BackColor = Color.Transparent };
            izgara.Controls.AddRange(new Control[] { _musaitKart, _kiradaKart, _aktifKart, _bugunDonecekKart, _buAyKart, _tahsilatKart });
            return izgara;
        }

        // ---------------------------------------------------------------- Demo verileri

        private const int DemoSeridiYuksekligi = 66;

        private Control DemoSeridiOlustur()
        {
            var serit = new Panel { BackColor = Tema.PanelZemin, Padding = new Padding(16, 5, 6, 5) };
            var yazi = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, Text = "Sunum için örnek müşteri ve kiralamalar yükleyebilirsiniz." };
            yazi.Appearance.ForeColor = Tema.SolukYazi;
            yazi.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            var dugme = FormYardimci.Dugme("Demo Verilerini Yükle", Simgeler.Ekle, DemoVerileriniYukle);
            dugme.Dock = DockStyle.Right;
            dugme.Width = 220;
            serit.Controls.Add(yazi);
            serit.Controls.Add(dugme);
            return serit;
        }

        private void DemoVerileriniYukle()
        {
            var cevap = XtraMessageBox.Show(
                "10 uydurma müşteri ve son 60 güne yayılmış 25 kiralama eklenecek. Mevcut kayıtlarınız silinmez, ancak demo kayıtları toplu olarak geri alınamaz.\n\nDevam edilsin mi?",
                "Demo Verilerini Yükle", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (cevap != DialogResult.Yes) return;

            try
            {
                int adet = _demoVeri.Yukle();
                FormBildirici.KiralamaDegistiBildir();   // bu sayfa ve açık listeler yenilenir
                FormYardimci.BilgiGoster($"{adet} demo kiralama yüklendi.");
            }
            catch (IsKuraliException ex) { FormYardimci.UyariGoster(ex.Message); }
            catch (Exception ex) { FormYardimci.HataGoster("Demo verileri yüklenirken bir hata oluştu:\n" + ex.Message); }
        }

        // ---------------------------------------------------------------- Veri

        /// <summary>Servislerden güncel veriyi alıp ekrana yazar.</summary>
        private void Yenile()
        {
            try
            {
                AnaSayfaOzeti ozet = _servis.OzetGetir();
                List<Arac> araclar = _aracServisi.Listele();

                HeroyuYaz(ozet, araclar);
                if (_demoSeridi != null) _demoSeridi.Height = _demoVeri.YukluMu() ? 0 : Olcek.Px(DemoSeridiYuksekligi);   // yüklendiyse şerit gizlenir
                if (_yonetimOzeti)
                {
                    KartlariYaz(ozet);
                    GrafikleriYaz(ozet, araclar);
                    _sonKiralamalar.Yaz(_kiralamaServisi.Listele().OrderByDescending(k => k.Id).Take(5));
                }
                else
                    MusteriBolumleriniYaz();
                KategorileriYukle();
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Ana Sayfa yüklenirken bir hata oluştu:\n" + ex.Message);
            }
        }

        private void KartlariYaz(AnaSayfaOzeti ozet)
        {
            _musaitKart.DegerYaz(ozet.MusaitArac.ToString());
            _kiradaKart.DegerYaz(ozet.KiradaArac.ToString());
            _aktifKart.DegerYaz(ozet.AktifKiralama.ToString());
            _tahsilatKart.DegerYaz(ozet.ToplamTahsilat.ToString("N0", Tr) + " ₺");
            _buAyKart.DegerYaz(ozet.BuAyGelir.ToString("N0", Tr) + " ₺");
            _bugunDonecekKart.DegerYaz(ozet.BugunTeslimEdilecek.ToString());
        }

        // Grafikler: filo durumu sayıları ve kategoriye göre tahsil edilen tutarlar (iptaller dahil değil)
        private void GrafikleriYaz(AnaSayfaOzeti ozet, List<Arac> araclar)
        {
            _grafikler.Son30GunuYaz(ozet.Son30Gun);
            _grafikler.FiloyuYaz(ozet.MusaitArac, ozet.KiradaArac, ozet.BakimdaArac, ozet.BelgesiGecmisArac);

            // Kiralamada araç kategorisi yüklü gelmediği için araç listesinden eşleştirilir (AracId -> kategori adı)
            var kategoriAdi = araclar.ToDictionary(a => a.Id, a => a.Kategori.Ad);
            var gelirler = _kiralamaServisi.Listele()
                .Where(k => k.Durum != KiralamaDurumu.Iptal && kategoriAdi.ContainsKey(k.AracId))
                .GroupBy(k => kategoriAdi[k.AracId])
                .Select(g => (Kategori: g.Key, Tutar: g.Sum(k => k.OdenenTutar)))
                .OrderByDescending(x => x.Tutar)
                .ToList();
            _grafikler.GeliriYaz(gelirler);
        }

        // Günün saatine göre selamlama, bugünün tarihi ve gerçek veriden tek cümlelik özet
        private void HeroyuYaz(AnaSayfaOzeti ozet, List<Arac> araclar)
        {
            int saat = DateTime.Now.Hour;
            string selam = saat switch
            {
                >= 5 and < 12 => "Günaydın",
                >= 12 and < 18 => "İyi günler",
                _ => "İyi akşamlar"
            };
            // Giriş yapan kişiye adıyla hitap edilir (misafirde sadece selamlama)
            _selamlama.Text = _oturum.GirisYapildi ? $"{selam}, {_oturum.GorunenAd.Split(' ')[0]}" : selam;

            _tarih.Text = DateTime.Today.ToString("d MMMM yyyy, dddd", Tr);

            if (_yonetimOzeti)
            {
                string teslim = ozet.BugunTeslimEdilecek > 0
                    ? $"Bugün {ozet.BugunTeslimEdilecek} teslim alınacak araç var"
                    : "Bugün teslim alınacak araç yok";
                _ozetCumle.Text = $"{teslim}; {ozet.MusaitArac} araç kiralamaya hazır.";
            }
            else
            {
                // Müşteri ve misafir iş verisini görmez; sadece kiralamaya hazır araç sayısını bilir
                _ozetCumle.Text = $"Bugün {ozet.MusaitArac} araç kiralamaya hazır. Tarihleri seçip size uygun aracı bulun.";
            }

            // Arka plan: fotoğrafı olan en pahalı araç (vitrinde en gösterişli olan)
            Arac? vitrin = araclar.Where(a => AracFotografi.Var(a.Plaka)).OrderByDescending(a => a.GunlukUcret).FirstOrDefault();
            _hero.Foto = vitrin != null ? AracFotografi.Getir(vitrin.Plaka) : null;
        }

        // Hızlı Kiralama kutusundaki kategori listesini veritabanından doldurur (seçim korunur)
        private void KategorileriYukle()
        {
            string secili = _kategoriEdit.Text;
            _kategoriEdit.Properties.Items.Clear();
            _kategoriEdit.Properties.Items.Add("Tümü");
            foreach (Kategori k in _kategoriServisi.Listele())
                _kategoriEdit.Properties.Items.Add(k.Ad);

            int sira = _kategoriEdit.Properties.Items.IndexOf(secili);
            _kategoriEdit.SelectedIndex = sira >= 0 ? sira : 0;
        }
    }
}
