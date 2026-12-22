using System.Drawing;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils;
using DevExpress.XtraBars.FluentDesignSystem;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Uygulamanın ana penceresi: solda daraltılabilir menü (AccordionControl), sağda sayfalar.
    /// Sayfalar NavigationFrame içinde açılır; her sayfa bir kez oluşturulur ve sonra yalnızca gösterilir.
    /// FluentDesignForm, XtraForm'dan türeyen DevExpress form sınıfıdır.
    /// </summary>
    public class AnaForm : FluentDesignForm
    {
        private AccordionControl _menu = null!;
        private NavigationFrame _cerceve = null!;
        private LabelControl _bilgiSeridi = null!;
        private AccordionControlElement _logo = null!;

        private readonly IOturum _oturum;

        // Bu oturumun görebildiği menü öğeleri (görmediği öğe hiç oluşturulmaz)
        private readonly Dictionary<MenuOgesi, AccordionControlElement> _ogeler = new();

        /// <summary>Kullanıcı Çıkış Yap/Giriş Yap dediyse true: Program giriş ekranını tekrar açar. Pencere X ile kapatılırsa false (uygulama biter).</summary>
        public bool CikisYapildi { get; private set; }

        // Açılmış sayfalar: menü öğesi -> (çerçevedeki sayfa, içindeki form)
        private readonly Dictionary<AccordionControlElement, (NavigationPage Sayfa, XtraForm Form)> _sayfalar = new();

        // Her menü öğesinin formunu nasıl oluşturacağı
        private readonly Dictionary<AccordionControlElement, Func<XtraForm>> _olusturucular = new();

        public AnaForm(IOturum oturum)
        {
            _oturum = oturum;

            Text = "TAYŞİ Rent a Car";   // pencere başlığı
            Icon = UygulamaSimgesi.Al();   // pencere ve görev çubuğu simgesi
            Size = new Size(1500, 900);   // 450 px'ten dar formda menü "tek düğme" kipiyle kurulurdu; geniş başlanır
            StartPosition = FormStartPosition.CenterScreen;

            ArayuzuOlustur();
            PencereYerlesimi.EkraniKapla(this, enKucuk: new Size(1024, 600), normal: new Size(1500, 900));

            // Uygulama açılınca Ana Sayfa gelir
            Shown += (s, e) => SayfaAc(_ogeler[_oturum.BaslangicSayfasi]);

            // Kiralama başlatılınca alttaki yönlendirme yazısı silinir
            FormBildirici.KiralamaDegisti += KiralamaDegisti;

            // Tema ya da palet değişince seçim dosyaya yazılır ve logo rengi yenilenir
            UserLookAndFeel.Default.StyleChanged += TemaDegisti;

            // Çıkış yapınca (pencere kapanınca) statik olaylardan ayrılınır ve açık sayfalar kapatılır;
            // yoksa eski oturumun formları bellekte kalıp yeni oturumda hata verir
            FormClosed += (s, e) =>
            {
                FormBildirici.KiralamaDegisti -= KiralamaDegisti;
                UserLookAndFeel.Default.StyleChanged -= TemaDegisti;
                foreach (var kayit in _sayfalar.Values.ToList())
                    kayit.Form.Close();
            };
        }

        private void KiralamaDegisti() => BilgiSeridiYaz(null);

        private void TemaDegisti(object? sender, EventArgs e)
        {
            TemaYoneticisi.Kaydet();
            LogoyuYaz();
        }

        private void ArayuzuOlustur()
        {
            var icerik = new FluentDesignFormContainer { Dock = DockStyle.Fill };

            _cerceve = new NavigationFrame
            {
                Dock = DockStyle.Fill,
                AllowTransitionAnimation = DefaultBoolean.False
            };

            // Altta kısa yönlendirme şeridi (yalnızca mesaj varken görünür)
            _bilgiSeridi = new LabelControl
            {
                Dock = DockStyle.Bottom,
                AutoSizeMode = LabelAutoSizeMode.None,
                Height = 30,
                Padding = new Padding(16, 0, 0, 0),
                Visible = false
            };
            _bilgiSeridi.Appearance.Font = Tema.Yazi(10F, FontStyle.Bold);
            _bilgiSeridi.Appearance.ForeColor = Tema.Altin;
            _bilgiSeridi.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            // Fill olan önce, kenara yaslanan sonra eklenir
            icerik.Controls.Add(_cerceve);
            icerik.Controls.Add(_bilgiSeridi);

            MenuyuOlustur();

            // Başlık çubuğu (menüyü daraltan hamburger düğmesi burada görünür)
            var baslikCubugu = new FluentDesignFormControl
            {
                FluentDesignForm = this,
                Manager = new FluentFormDefaultManager { Form = this }
            };

            Controls.Add(icerik);
            Controls.Add(_menu);
            Controls.Add(baslikCubugu);
            ControlContainer = icerik;
            NavigationControl = _menu;
            FluentDesignFormControl = baslikCubugu;

            // Dar pencerede (1400 px altı) menü simgelere küçülür; hamburger düğmesiyle açılınca sayfayı sıkıştırmaz,
            // üzerine açılır. Eşikleri DevExpress ekran ölçeğine kendisi uyarlar.
            OptionsAdaptiveLayout.AdaptiveLayout = true;
            OptionsAdaptiveLayout.InlineModeThreshold = 1400;
            OptionsAdaptiveLayout.OverlayModeThreshold = 300;   // "tek düğme" kipi hiç kullanılmaz
            Olcek.Uygula(this);
        }

        // Pencere farklı ölçekli bir ekrana taşınınca: sonradan açılan sayfalar yeni ölçekle kurulur
        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            Olcek.DpiDegisti(e.DeviceDpiNew);
            base.OnDpiChanged(e);
        }

        private void MenuyuOlustur()
        {
            _menu = new AccordionControl
            {
                Dock = DockStyle.Left,
                Width = 260,
                ViewType = AccordionControlViewType.HamburgerMenu,
                AllowItemSelection = true,
                AllowHtmlText = true,
                ScrollBarMode = ScrollBarMode.Touch
            };
            _menu.OptionsHamburgerMenu.DisplayMode = AccordionControlDisplayMode.Inline;
            _menu.OptionsMinimizing.NormalWidth = 260;
            _menu.Appearance.Item.Normal.Font = Tema.Yazi(10.5F);
            _menu.Appearance.Item.Hovered.Font = Tema.Yazi(10.5F);
            _menu.Appearance.Item.Pressed.Font = Tema.Yazi(10.5F, FontStyle.Bold);

            // En üstte marka yazısı; tıklanınca Ana Sayfa açılır
            _logo = new AccordionControlElement(ElementStyle.Item) { Height = 72 };
            _logo.ImageOptions.SvgImage = Simgeler.Al(Simgeler.Logo);
            _logo.ImageOptions.SvgImageSize = new Size(28, 28);
            _logo.Appearance.Normal.Font = Tema.Baslik(14F);
            _logo.Appearance.Hovered.Font = Tema.Baslik(14F);
            _logo.Appearance.Pressed.Font = Tema.Baslik(14F);
            _logo.Click += (s, e) => SayfaAc(_ogeler[_oturum.BaslangicSayfasi]);
            _menu.Elements.Add(_logo);
            LogoyuYaz();

            // Menü öğeleri oturuma sorularak eklenir: her rol (oturum sınıfı) kendi menüsüne kendisi karar verir
            MenuOgesiEkle("GENEL", MenuOgesi.AnaSayfa, "Ana Sayfa", Simgeler.AnaSayfa, AnaSayfaOlustur);
            MenuOgesiEkle("GENEL", MenuOgesi.Araclar, "Araçlar", Simgeler.Arac, AracFormuOlustur);
            MenuOgesiEkle("GENEL", MenuOgesi.Kampanyalar, "Kampanyalar", Simgeler.Kampanya, () => new KampanyalarForm());
            MenuOgesiEkle("GENEL", MenuOgesi.Subelerimiz, "Şubelerimiz", Simgeler.Sube, () => new SubelerimizForm());
            MenuOgesiEkle("GENEL", MenuOgesi.Kirala, "Kirala", Simgeler.Kirala, SihirbazOlustur);
            MenuOgesiEkle("YÖNETİM", MenuOgesi.Kiralamalar, "Kiralamalar", Simgeler.Kiralama, KiralamalarOlustur);
            MenuOgesiEkle("YÖNETİM", MenuOgesi.Musteriler, "Müşteriler", Simgeler.Musteri, MusterilerOlustur);
            MenuOgesiEkle("YÖNETİM", MenuOgesi.Kategoriler, "Kategoriler", Simgeler.Kategori, KategorilerOlustur);
            MenuOgesiEkle("HESABIM", MenuOgesi.Rezervasyonlarim, "Rezervasyonlarım", Simgeler.Kiralama, RezervasyonlarimOlustur);
            MenuOgesiEkle("HESABIM", MenuOgesi.Profilim, "Profilim", Simgeler.Kullanici, () => new ProfilimForm(_oturum));
            MenuOgesiEkle("DESTEK", MenuOgesi.AracAsistani, "Araç Asistanı", Simgeler.Asistan, AsistanOlustur);
            MenuOgesiEkle("DESTEK", MenuOgesi.Gorunum, "Görünüm", Simgeler.Gorunum, () => new GorunumForm());

            AltBilgiOlustur();
        }

        // En altta: giriş yapan kişinin adı, rolü ve Çıkış Yap (misafirde Giriş Yap) düğmesi.
        // Opak (zemini dolu) panel kullanılır; menü yeniden çizilince yazı bozulmaz.
        private void AltBilgiOlustur()
        {
            var altBilgi = new PanelControl
            {
                Dock = DockStyle.Bottom,
                Height = 120,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
            };
            altBilgi.Appearance.BackColor = Tema.KoyuZemin;
            altBilgi.Appearance.Options.UseBackColor = true;

            // Baş harflerden yuvarlak avatar
            var avatar = new Avatar { Dock = DockStyle.Left, Width = 60, BackColor = Tema.KoyuZemin };
            avatar.AdSoyadAyarla(_oturum.GorunenAd);

            // İki AYRI etiket: ad (kalın) üstte, rol (küçük, gri) altta.
            // (Tek etiketteki <br> satırı, "NoWrap" açıkken tek satıra düşüyordu.)
            var adEtiketi = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 26, Text = _oturum.GorunenAd };
            adEtiketi.Appearance.Font = Tema.Yazi(11.5F, FontStyle.Bold);
            adEtiketi.Appearance.ForeColor = Tema.AcikYazi;
            adEtiketi.Appearance.TextOptions.VAlignment = VertAlignment.Bottom;
            adEtiketi.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;

            var rolEtiketi = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 22, Text = _oturum.RolAdi };
            rolEtiketi.Appearance.Font = Tema.Yazi(9F);
            rolEtiketi.Appearance.ForeColor = Tema.SolukYazi;
            rolEtiketi.Appearance.TextOptions.VAlignment = VertAlignment.Top;

            var yazilar = new Panel { Dock = DockStyle.Fill, BackColor = Tema.KoyuZemin, Padding = new Padding(0, 2, 0, 0) };
            yazilar.Controls.Add(rolEtiketi);   // Top olanlar ters dizilir: önce alttaki eklenir
            yazilar.Controls.Add(adEtiketi);

            var ust = new Panel { Dock = DockStyle.Fill, BackColor = Tema.KoyuZemin, Padding = new Padding(12, 10, 8, 4) };
            ust.Controls.Add(yazilar);
            ust.Controls.Add(avatar);

            var cikis = FormYardimci.Dugme(_oturum.GirisYapildi ? "Çıkış Yap" : "Giriş Yap", Simgeler.Iptal, OturumuKapat);
            cikis.Dock = DockStyle.Fill;
            var cikisKap = new Panel { Dock = DockStyle.Bottom, Height = 54, Padding = new Padding(12, 6, 12, 10), BackColor = Tema.KoyuZemin };
            cikisKap.Controls.Add(cikis);

            // Fill olan önce, kenara yaslananlar sonra eklenir
            altBilgi.Controls.Add(ust);
            altBilgi.Controls.Add(cikisKap);
            _menu.Controls.Add(altBilgi);

            // Menü daraltılınca yazı ve düğme sığmaz: sadece avatar kalır
            _menu.SizeChanged += (s, e) =>
            {
                bool genis = _menu.Width > Olcek.Px(150);
                yazilar.Visible = cikisKap.Visible = genis;
                avatar.Dock = genis ? DockStyle.Left : DockStyle.Fill;   // simge şeridinde avatar şeride ortalanır
                avatar.Width = Olcek.Px(60);
                ust.Padding = genis ? new Padding(Olcek.Px(12), Olcek.Px(10), Olcek.Px(8), Olcek.Px(4)) : new Padding(Olcek.Px(4));
            };
        }

        /// <summary>Oturum kapatılır; ana pencere kapanır ve Program giriş ekranını yeniden açar.</summary>
        private void OturumuKapat()
        {
            CikisYapildi = true;
            Close();
        }

        private string? _sonBolum;

        // Bölüm başlığı (GENEL, YÖNETİM...) küçük, tıklanamaz bir yazı olarak eklenir; o bölümde görünen öğe yoksa hiç eklenmez
        private void BolumBasligiEkle(string bolum)
        {
            if (bolum == _sonBolum) return;
            _sonBolum = bolum;

            var baslik = new AccordionControlElement(ElementStyle.Item) { Text = bolum, Height = 34, Enabled = false };
            baslik.Appearance.Normal.Font = Tema.Yazi(8.5F, FontStyle.Bold);
            baslik.Appearance.Normal.ForeColor = Tema.Altin;
            baslik.Appearance.Disabled.Font = Tema.Yazi(8.5F, FontStyle.Bold);
            baslik.Appearance.Disabled.ForeColor = Tema.Altin;
            _menu.Elements.Add(baslik);
        }

        private AccordionControlElement? MenuOgesiEkle(string bolum, MenuOgesi tur, string baslik, string simge, Func<XtraForm> olustur)
        {
            if (!_oturum.MenuGorebilir(tur))
                return null;   // bu rol bu menüyü görmez

            BolumBasligiEkle(bolum);

            var oge = new AccordionControlElement(ElementStyle.Item) { Text = baslik, Height = 44 };
            oge.ImageOptions.SvgImage = Simgeler.Al(simge);
            oge.ImageOptions.SvgImageSize = new Size(22, 22);
            oge.Click += (s, e) => SayfaAc(oge);
            _olusturucular[oge] = olustur;
            _ogeler[tur] = oge;
            _menu.Elements.Add(oge);
            return oge;
        }

        // "TAYŞİ" koyu temada beyaz (açık temada okunabilsin diye koyu), "rent a car" altın yazılır
        private void LogoyuYaz()
        {
            Color metin = CommonSkins.GetSkin(UserLookAndFeel.Default).Colors.GetColor("ControlText");
            Color markaRengi = metin.GetBrightness() > 0.5f ? Tema.AcikYazi : Tema.KoyuZemin;
            _logo.Text = $"<color={ColorTranslator.ToHtml(markaRengi)}><b>TAYŞİ</b></color> " +
                         $"<color={ColorTranslator.ToHtml(Tema.Altin)}>rent a car</color>";
        }

        /// <summary>
        /// Menü öğesinin sayfasını gösterir. Sayfa ilk kez açılıyorsa formu oluşturup çerçeveye yerleştirir.
        /// Açılamazsa null döner.
        /// </summary>
        private XtraForm? SayfaAc(AccordionControlElement oge)
        {
            try
            {
                if (!_sayfalar.TryGetValue(oge, out var kayit))
                {
                    XtraForm form = _olusturucular[oge]();
                    // Form ayrı pencere değil, sayfanın içine gömülü bir parça gibi davranır
                    form.TopLevel = false;
                    form.FormBorderStyle = FormBorderStyle.None;
                    form.Dock = DockStyle.Fill;

                    var sayfa = new NavigationPage();
                    sayfa.Controls.Add(form);
                    _cerceve.Pages.Add(sayfa);
                    form.Show();
                    kayit = (sayfa, form);
                    _sayfalar[oge] = kayit;
                }

                _cerceve.SelectedPage = kayit.Sayfa;
                _menu.SelectedElement = oge;
                if (!_ogeler.TryGetValue(MenuOgesi.Kiralamalar, out var kiralamalarOgesi) || oge != kiralamalarOgesi)
                    BilgiSeridiYaz(null);

                (kayit.Form as ISayfa)?.SayfaGosterildi();
                return kayit.Form;
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Sayfa açılırken bir hata oluştu:\n" + ex.Message);
                return null;
            }
        }

        // Menü türüne göre sayfa açar; bu oturum o menüyü görmüyorsa hiçbir şey yapmaz
        private XtraForm? SayfaAc(MenuOgesi tur) =>
            _ogeler.TryGetValue(tur, out var oge) ? SayfaAc(oge) : null;

        private AracForm AracFormuOlustur()
        {
            var araclar = new AracForm(_oturum);
            araclar.KiralaIstendi += KiralamaIstendi;   // karttaki "Kirala" ve asistan aynı yolu kullanır
            araclar.DetayIstendi += AracDetayiAc;
            return araclar;
        }

        // Kiralama Sihirbazı: yönetici ve müşteri aynı sihirbazı kullanır, farkı sürücü adımında oturum belirler
        private KiralamaSihirbaziForm SihirbazOlustur()
        {
            var sihirbaz = new KiralamaSihirbaziForm(_oturum);
            sihirbaz.SayfaIstendi += tur => SayfaAc(tur);
            sihirbaz.TarihlerDegisti += (bas, bit) => _sonTarihler = (bas, bit);
            return sihirbaz;
        }

        // Kiralamalar: "Yeni Kiralama" eski form yerine sihirbazı baştan açar
        private KiralamaForm KiralamalarOlustur()
        {
            var sayfa = new KiralamaForm();
            sayfa.YeniKiralamaIstendi += () => { if (SayfaAc(MenuOgesi.Kirala) is KiralamaSihirbaziForm sihirbaz) sihirbaz.Baslat(); };
            return sayfa;
        }

        // Müşteriler: "Bu Müşteriye Kirala" sihirbazı müşteri seçili olarak açar
        private MusteriForm MusterilerOlustur()
        {
            var sayfa = new MusteriForm();
            sayfa.KiralaIstendi += id => { if (SayfaAc(MenuOgesi.Kirala) is KiralamaSihirbaziForm sihirbaz) sihirbaz.Baslat(musteriId: id); };
            return sayfa;
        }

        // Kategoriler: "Araçları Gör" Araçlar sayfasını o kategoriyle açar
        private KategoriForm KategorilerOlustur()
        {
            var sayfa = new KategoriForm();
            sayfa.AraclarIstendi += ad => { if (SayfaAc(MenuOgesi.Araclar) is AracForm araclar) araclar.KategoriyeGoreFiltrele(ad); };
            return sayfa;
        }

        private AnaSayfaForm AnaSayfaOlustur()
        {
            var anaSayfa = new AnaSayfaForm(_oturum);
            anaSayfa.MusaitAraclarIstendi += AnaSayfadanMusaitAraclar;
            anaSayfa.AracDetayiIstendi += AracDetayiAc;
            anaSayfa.SayfaIstendi += hedef => SayfaAc(hedef switch { HedefSayfa.Araclar => MenuOgesi.Araclar, HedefSayfa.Rezervasyonlarim => MenuOgesi.Rezervasyonlarim, _ => MenuOgesi.Kiralamalar });
            return anaSayfa;
        }

        // Ana Sayfa'daki Hızlı Kiralama: Araçlar sayfası seçilen tarih ve kategoriye göre filtrelenmiş açılır
        private void AnaSayfadanMusaitAraclar(DateTime baslangic, DateTime bitis, string? kategori)
        {
            _sonTarihler = (baslangic.Date, bitis.Date);   // asistan da bu tarihlerle açılsın
            try
            {
                // Kiralayabilen roller (yönetici, müşteri) Araç adımından başlayan sihirbaza gider; misafir sadece listeyi görür
                if (_oturum.Yapabilir(Islem.MusteriAdinaKiralamaBaslat) || _oturum.Yapabilir(Islem.KendiAdinaKiralamaBaslat))
                {
                    if (SayfaAc(MenuOgesi.Kirala) is KiralamaSihirbaziForm sihirbaz)
                        sihirbaz.Baslat(null, baslangic, bitis, kategori);
                    return;
                }

                if (SayfaAc(MenuOgesi.Araclar) is AracForm araclar)
                    araclar.TariheGoreFiltrele(baslangic, bitis, kategori);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Müsait araçlar listelenirken bir hata oluştu:\n" + ex.Message);
            }
        }

        // Araç detay sayfası menüde yer almaz; çerçeveye geçici bir sayfa olarak eklenir, Geri ile önceki sayfaya dönülür
        private (NavigationPage Sayfa, XtraForm Form)? _detay;

        private void AracDetayiAc(int aracId)
        {
            try
            {
                Arac arac = new AracServisi().Getir(aracId) ?? throw new IsKuraliException("Araç bulunamadı.");
                var onceki = _menu.SelectedElement;
                DetayiKapat();

                var form = new AracDetayForm(arac) { TopLevel = false, FormBorderStyle = FormBorderStyle.None, Dock = DockStyle.Fill };
                form.KiralaIstendi += KiralamaIstendi;
                form.GeriIstendi += () =>
                {
                    if (onceki != null && _sayfalar.TryGetValue(onceki, out var kayit))
                        _cerceve.SelectedPage = kayit.Sayfa;
                    else
                        SayfaAc(_ogeler[_oturum.BaslangicSayfasi]);
                    DetayiKapat();
                };

                var sayfa = new NavigationPage();
                sayfa.Controls.Add(form);
                _cerceve.Pages.Add(sayfa);
                form.Show();
                _detay = (sayfa, form);
                _cerceve.SelectedPage = sayfa;
            }
            catch (IsKuraliException ex)
            {
                FormYardimci.UyariGoster(ex.Message);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Araç detayı açılırken bir hata oluştu:\n" + ex.Message);
            }
        }

        // Açık detay sayfası varsa çerçeveden kaldırılır ve kapatılır
        private void DetayiKapat()
        {
            if (_detay is not { } d) return;
            _detay = null;
            _cerceve.Pages.Remove(d.Sayfa);
            d.Form.Close();
        }

        private RezervasyonlarimForm RezervasyonlarimOlustur()
        {
            var sayfa = new RezervasyonlarimForm(_oturum);
            sayfa.AraclaraGozAtIstendi += () => SayfaAc(MenuOgesi.Araclar);
            return sayfa;
        }

        // Araç Asistanı sayfası ana sayfa / sihirbazdaki son tarihlerle açılır
        private (DateTime Baslangic, DateTime Bitis)? _sonTarihler;

        private AracAsistaniForm AsistanOlustur()
        {
            var asistan = new AracAsistaniForm { TarihKaynagi = () => _sonTarihler };
            asistan.KiralaIstendi += (aracId, bas, bit, guvenceId, ekler) => KiralamaIstendi(aracId, bas, bit, guvenceId, ekler);
            asistan.DetayIstendi += AracDetayiAc;
            return asistan;
        }

        private void KiralamaIstendi(int aracId, DateTime baslangic, DateTime bitis) =>
            KiralamaIstendi(aracId, baslangic, bitis, null, null);


        /// <summary>
        /// "Kirala" istekleri (araç kartı, asistan) tek yerden yönetilir. Ne yapılacağına oturum karar verir:
        /// yönetici müşteri seçerek, müşteri kendi adına kiralar; misafirden giriş istenir.
        /// </summary>
        private void KiralamaIstendi(int aracId, DateTime baslangic, DateTime bitis, int? guvenceId, IReadOnlyList<int>? ekHizmetler)
        {
            try
            {
                if (_oturum.Yapabilir(Islem.MusteriAdinaKiralamaBaslat) || _oturum.Yapabilir(Islem.KendiAdinaKiralamaBaslat))
                {
                    if (SayfaAc(MenuOgesi.Kirala) is KiralamaSihirbaziForm sihirbaz)
                        sihirbaz.Baslat(aracId, baslangic, bitis, null, guvenceId, ekHizmetler);   // araç, tarih (ve varsa önerilen güvence) hazır: Güvence adımından devam edilir
                }
                else
                    GirisGerekli();
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Kiralama başlatılırken bir hata oluştu:\n" + ex.Message);
            }
        }

        // Misafir: önce giriş yapması gerektiği söylenir; isterse giriş ekranına dönülür
        private void GirisGerekli()
        {
            var cevap = XtraMessageBox.Show(
                "Kiralamak için giriş yapın.\n\nŞimdi giriş ekranına dönmek ister misiniz?",
                "Giriş Gerekli", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (cevap == DialogResult.Yes)
                OturumuKapat();
        }

        private void BilgiSeridiYaz(string? mesaj)
        {
            _bilgiSeridi.Text = mesaj ?? string.Empty;
            _bilgiSeridi.Visible = mesaj != null;
        }
    }
}
