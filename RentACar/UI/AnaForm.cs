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
            Size = new Size(1500, 900);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;

            ArayuzuOlustur();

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
            MenuOgesiEkle(MenuOgesi.AnaSayfa, "Ana Sayfa", Simgeler.AnaSayfa, AnaSayfaOlustur);
            MenuOgesiEkle(MenuOgesi.Araclar, "Araçlar", Simgeler.Arac, AracFormuOlustur);
            MenuOgesiEkle(MenuOgesi.Kirala, "Kirala", Simgeler.Kirala, () => new YakindaForm("Kirala"));
            MenuOgesiEkle(MenuOgesi.Kiralamalar, "Kiralamalar", Simgeler.Kiralama, () => new KiralamaForm());
            MenuOgesiEkle(MenuOgesi.Rezervasyonlarim, "Rezervasyonlarım", Simgeler.Kiralama, () => new RezervasyonlarimForm(_oturum));
            MenuOgesiEkle(MenuOgesi.Musteriler, "Müşteriler", Simgeler.Musteri, () => new MusteriForm());
            MenuOgesiEkle(MenuOgesi.Kategoriler, "Kategoriler", Simgeler.Kategori, () => new KategoriForm());
            MenuOgesiEkle(MenuOgesi.Kampanyalar, "Kampanyalar", Simgeler.Kampanya, () => new YakindaForm("Kampanyalar"));
            MenuOgesiEkle(MenuOgesi.Subelerimiz, "Şubelerimiz", Simgeler.Sube, () => new YakindaForm("Şubelerimiz"));
            MenuOgesiEkle(MenuOgesi.AracAsistani, "Araç Asistanı", Simgeler.Asistan, AsistanOlustur);
            MenuOgesiEkle(MenuOgesi.Profilim, "Profilim", Simgeler.Kullanici, () => new ProfilimForm(_oturum));
            MenuOgesiEkle(MenuOgesi.Gorunum, "Görünüm", Simgeler.Gorunum, () => new GorunumForm());

            AltBilgiOlustur();
        }

        // En altta: giriş yapan kişinin adı, rolü ve Çıkış Yap (misafirde Giriş Yap) düğmesi.
        // Opak (zemini dolu) panel kullanılır; menü yeniden çizilince yazı bozulmaz.
        private void AltBilgiOlustur()
        {
            var altBilgi = new PanelControl
            {
                Dock = DockStyle.Bottom,
                Height = 108,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
            };
            altBilgi.Appearance.BackColor = Tema.KoyuZemin;
            altBilgi.Appearance.Options.UseBackColor = true;

            var simge = new SvgImageBox
            {
                Dock = DockStyle.Left,
                Width = 52,
                SizeMode = SvgImageSizeMode.Zoom,
                Padding = new Padding(14),
                SvgImage = Simgeler.Boya(Simgeler.Al(Simgeler.Kullanici)!, Tema.Altin)
            };

            var yazilar = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                AllowHtmlString = true,
                Text = $"<size=10.5><b><color={ColorTranslator.ToHtml(Tema.AcikYazi)}>{System.Net.WebUtility.HtmlEncode(_oturum.GorunenAd)}</color></b></size><br>" +
                       $"<size=8.5><color={ColorTranslator.ToHtml(Tema.Altin)}>{_oturum.RolAdi}</color></size>"
            };
            yazilar.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            yazilar.Appearance.TextOptions.WordWrap = WordWrap.NoWrap;

            var ust = new Panel { Dock = DockStyle.Fill, BackColor = Tema.KoyuZemin };
            ust.Controls.Add(yazilar);
            ust.Controls.Add(simge);

            var cikis = FormYardimci.Dugme(_oturum.GirisYapildi ? "Çıkış Yap" : "Giriş Yap", Simgeler.Iptal, OturumuKapat);
            cikis.Dock = DockStyle.Bottom;
            cikis.Height = 38;

            var bosluk = new Panel { Dock = DockStyle.Bottom, Height = 8, BackColor = Tema.KoyuZemin };
            var surum = new LabelControl
            {
                Dock = DockStyle.Bottom,
                AutoSizeMode = LabelAutoSizeMode.None,
                Height = 18,
                Text = "v2.0"
            };
            surum.Appearance.ForeColor = Tema.SolukYazi;
            surum.Appearance.Font = Tema.Yazi(8.5F);
            surum.Appearance.TextOptions.HAlignment = HorzAlignment.Center;

            // Fill olan önce, kenara yaslananlar sonra eklenir
            altBilgi.Controls.Add(ust);
            altBilgi.Controls.Add(surum);
            altBilgi.Controls.Add(cikis);
            altBilgi.Controls.Add(bosluk);
            _menu.Controls.Add(altBilgi);

            // Menü daraltılınca yazı ve düğme sığmaz: sadece simge kalır
            _menu.SizeChanged += (s, e) =>
            {
                bool genis = _menu.Width > 150;
                yazilar.Visible = surum.Visible = cikis.Visible = genis;
            };
        }

        /// <summary>Oturum kapatılır; ana pencere kapanır ve Program giriş ekranını yeniden açar.</summary>
        private void OturumuKapat()
        {
            CikisYapildi = true;
            Close();
        }

        private AccordionControlElement? MenuOgesiEkle(MenuOgesi tur, string baslik, string simge, Func<XtraForm> olustur)
        {
            if (!_oturum.MenuGorebilir(tur))
                return null;   // bu rol bu menüyü görmez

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
            return araclar;
        }

        private AnaSayfaForm AnaSayfaOlustur()
        {
            var anaSayfa = new AnaSayfaForm(_oturum);
            anaSayfa.MusaitAraclarIstendi += AnaSayfadanMusaitAraclar;
            anaSayfa.SayfaIstendi += hedef => SayfaAc(hedef == HedefSayfa.Araclar ? MenuOgesi.Araclar : MenuOgesi.Kiralamalar);
            return anaSayfa;
        }

        // Ana Sayfa'daki Hızlı Kiralama: Araçlar sayfası seçilen tarih ve kategoriye göre filtrelenmiş açılır
        private void AnaSayfadanMusaitAraclar(DateTime baslangic, DateTime bitis, string? kategori)
        {
            try
            {
                if (SayfaAc(MenuOgesi.Araclar) is AracForm araclar)
                    araclar.TariheGoreFiltrele(baslangic, bitis, kategori);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Müsait araçlar listelenirken bir hata oluştu:\n" + ex.Message);
            }
        }

        private AracAsistaniForm AsistanOlustur()
        {
            var asistan = new AracAsistaniForm();
            asistan.KiralaIstendi += KiralamaIstendi;
            return asistan;
        }

        /// <summary>
        /// "Kirala" istekleri (araç kartı, asistan) tek yerden yönetilir. Ne yapılacağına oturum karar verir:
        /// yönetici müşteri seçerek, müşteri kendi adına kiralar; misafirden giriş istenir.
        /// </summary>
        private void KiralamaIstendi(int aracId, DateTime baslangic, DateTime bitis)
        {
            try
            {
                if (_oturum.Yapabilir(Islem.MusteriAdinaKiralamaBaslat))
                    YoneticiKiralamasi(aracId, baslangic, bitis);
                else if (_oturum.Yapabilir(Islem.KendiAdinaKiralamaBaslat) && _oturum.MusteriId is int musteriId)
                    MusteriKiralamasi(musteriId, aracId, baslangic, bitis);
                else
                    GirisGerekli();
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Kiralama başlatılırken bir hata oluştu:\n" + ex.Message);
            }
        }

        // Yönetici: Kiralamalar sayfası araç seçili olarak açılır, müşteriyi yönetici seçer
        private void YoneticiKiralamasi(int aracId, DateTime baslangic, DateTime bitis)
        {
            if (SayfaAc(MenuOgesi.Kiralamalar) is KiralamaForm kiralama && kiralama.AracSec(aracId, baslangic, bitis))
                BilgiSeridiYaz("Müşteri seçip Kiralamayı Başlat'a basın");
        }

        // Müşteri: kendi adına, onay penceresiyle kiralar
        private void MusteriKiralamasi(int musteriId, int aracId, DateTime baslangic, DateTime bitis)
        {
            Arac arac = new AracServisi().Getir(aracId) ?? throw new IsKuraliException("Araç bulunamadı.");
            using var onay = new KiralamaOnayFormu(musteriId, arac, baslangic, bitis);
            onay.ShowDialog(this);
            if (onay.Kiralandi)
                SayfaAc(MenuOgesi.Rezervasyonlarim);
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
