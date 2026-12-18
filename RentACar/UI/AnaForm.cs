using System.Drawing;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils;
using DevExpress.XtraBars.FluentDesignSystem;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;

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

        private AccordionControlElement _anaSayfaOgesi = null!;
        private AccordionControlElement _kiralamalarOgesi = null!;
        private AccordionControlElement _araclarOgesi = null!;

        // Açılmış sayfalar: menü öğesi -> (çerçevedeki sayfa, içindeki form)
        private readonly Dictionary<AccordionControlElement, (NavigationPage Sayfa, XtraForm Form)> _sayfalar = new();

        // Her menü öğesinin formunu nasıl oluşturacağı
        private readonly Dictionary<AccordionControlElement, Func<XtraForm>> _olusturucular = new();

        public AnaForm()
        {
            Text = "TAYŞİ Rent a Car";   // pencere başlığı
            Size = new Size(1500, 900);
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;

            ArayuzuOlustur();

            // Uygulama açılınca Ana Sayfa gelir
            Shown += (s, e) => SayfaAc(_anaSayfaOgesi);

            // Kiralama başlatılınca alttaki yönlendirme yazısı silinir
            FormBildirici.KiralamaDegisti += () => BilgiSeridiYaz(null);

            // Tema ya da palet değişince seçim dosyaya yazılır ve logo rengi yenilenir
            UserLookAndFeel.Default.StyleChanged += (s, e) =>
            {
                TemaYoneticisi.Kaydet();
                LogoyuYaz();
            };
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
            _logo.Click += (s, e) => SayfaAc(_anaSayfaOgesi);
            _menu.Elements.Add(_logo);
            LogoyuYaz();

            _anaSayfaOgesi = MenuOgesiEkle("Ana Sayfa", Simgeler.AnaSayfa, AnaSayfaOlustur);
            _araclarOgesi = MenuOgesiEkle("Araçlar", Simgeler.Arac, AracFormuOlustur);
            MenuOgesiEkle("Kirala", Simgeler.Kirala, () => new YakindaForm("Kirala"));
            _kiralamalarOgesi = MenuOgesiEkle("Kiralamalar", Simgeler.Kiralama, () => new KiralamaForm());
            MenuOgesiEkle("Müşteriler", Simgeler.Musteri, () => new MusteriForm());
            MenuOgesiEkle("Kategoriler", Simgeler.Kategori, () => new KategoriForm());
            MenuOgesiEkle("Kampanyalar", Simgeler.Kampanya, () => new YakindaForm("Kampanyalar"));
            MenuOgesiEkle("Şubelerimiz", Simgeler.Sube, () => new YakindaForm("Şubelerimiz"));
            MenuOgesiEkle("Araç Asistanı", Simgeler.Asistan, AsistanOlustur);
            MenuOgesiEkle("Görünüm", Simgeler.Gorunum, () => new GorunumForm());

            // En altta alt bilgi: küçük kullanıcı simgesi + "Yönetim Paneli" + sürüm.
            // Opak (zemini dolu) panel kullanılır; menü yeniden çizilince yazı bozulmaz.
            var altBilgi = new PanelControl
            {
                Dock = DockStyle.Bottom,
                Height = 60,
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
                Text = $"<size=10.5><b><color={ColorTranslator.ToHtml(Tema.AcikYazi)}>Yönetim Paneli</color></b></size><br>" +
                       $"<size=8.5><color={ColorTranslator.ToHtml(Tema.SolukYazi)}>v2.0</color></size>"
            };
            yazilar.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            yazilar.Appearance.TextOptions.WordWrap = WordWrap.NoWrap;

            // Fill olan önce, kenara yaslanan sonra eklenir
            altBilgi.Controls.Add(yazilar);
            altBilgi.Controls.Add(simge);
            _menu.Controls.Add(altBilgi);

            // Menü daraltılınca yazı sığmaz: sadece simge kalır
            _menu.SizeChanged += (s, e) => yazilar.Visible = _menu.Width > 150;
        }

        private AccordionControlElement MenuOgesiEkle(string baslik, string simge, Func<XtraForm> olustur)
        {
            var oge = new AccordionControlElement(ElementStyle.Item) { Text = baslik, Height = 44 };
            oge.ImageOptions.SvgImage = Simgeler.Al(simge);
            oge.ImageOptions.SvgImageSize = new Size(22, 22);
            oge.Click += (s, e) => SayfaAc(oge);
            _olusturucular[oge] = olustur;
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
                if (oge != _kiralamalarOgesi)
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

        private AracForm AracFormuOlustur()
        {
            var araclar = new AracForm();
            araclar.KiralaIstendi += AsistandanKirala;   // karttaki "Kirala" da asistanla aynı yolu kullanır
            return araclar;
        }

        private AnaSayfaForm AnaSayfaOlustur()
        {
            var anaSayfa = new AnaSayfaForm();
            anaSayfa.MusaitAraclarIstendi += AnaSayfadanMusaitAraclar;
            anaSayfa.SayfaIstendi += hedef => SayfaAc(hedef == HedefSayfa.Araclar ? _araclarOgesi : _kiralamalarOgesi);
            return anaSayfa;
        }

        // Ana Sayfa'daki Hızlı Kiralama: Araçlar sayfası seçilen tarih ve kategoriye göre filtrelenmiş açılır
        private void AnaSayfadanMusaitAraclar(DateTime baslangic, DateTime bitis, string? kategori)
        {
            try
            {
                if (SayfaAc(_araclarOgesi) is AracForm araclar)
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
            asistan.KiralaIstendi += AsistandanKirala;
            return asistan;
        }

        // Asistanda "Bu Aracı Kirala" denince Kiralamalar sayfası araç seçili olarak açılır
        private void AsistandanKirala(int aracId, DateTime baslangic, DateTime bitis)
        {
            if (SayfaAc(_kiralamalarOgesi) is KiralamaForm kiralama && kiralama.AracSec(aracId, baslangic, bitis))
                BilgiSeridiYaz("Müşteri seçip Kiralamayı Başlat'a basın");
        }

        private void BilgiSeridiYaz(string? mesaj)
        {
            _bilgiSeridi.Text = mesaj ?? string.Empty;
            _bilgiSeridi.Visible = mesaj != null;
        }
    }
}