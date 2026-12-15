using DevExpress.LookAndFeel;
using DevExpress.XtraBars;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraTabbedMdi;

namespace RentACar.UI
{
    /// <summary>
    /// Uygulamanın ana penceresi. Üstte Ribbon menü, altta durum çubuğu vardır.
    /// Alt formlar (Araçlar, Kategoriler...) bu formun içinde sekmeler halinde açılır.
    /// RibbonForm, XtraForm'dan türeyen ve Ribbon ile uyumlu çalışan DevExpress form sınıfıdır.
    /// </summary>
    public class AnaForm : RibbonForm
    {
        private RibbonControl _ribbon = null!;
        private RibbonStatusBar _durumCubugu = null!;
        private BarStaticItem _durumYazisi = null!;
        private XtraTabbedMdiManager _sekmeYoneticisi = null!;

        // Açık olan alt formlar: aynı form tipi ikinci kez açılmasın diye burada tutulur
        private readonly Dictionary<Type, XtraForm> _acikFormlar = new();

        public AnaForm()
        {
            Text = "TAYŞİ Rent a Car";   // pencere başlığı
            WindowState = FormWindowState.Maximized;
            IsMdiContainer = true;   // alt formlar bu pencerenin içinde açılır

            ArayuzuOlustur();

            // Uygulama açılınca ilk sekme olarak Ana Sayfa gelir (pencere göründükten sonra açılır)
            Shown += (s, e) => AnaSayfaAc();

            // Kiralama başlatılınca ya da başka sekmeye geçilince durum çubuğundaki yönlendirme silinir
            FormBildirici.KiralamaDegisti += () => _durumYazisi.Caption = "Hazır";
            MdiChildActivate += (s, e) =>
            {
                if (ActiveMdiChild is not KiralamaForm)
                    _durumYazisi.Caption = "Hazır";
            };
        }

        private void ArayuzuOlustur()
        {
            _ribbon = new RibbonControl
            {
                ShowApplicationButton = DevExpress.Utils.DefaultBoolean.False,
                ShowExpandCollapseButton = DevExpress.Utils.DefaultBoolean.False,
                ToolbarLocation = RibbonQuickAccessToolbarLocation.Hidden
            };

            _durumCubugu = new RibbonStatusBar { Ribbon = _ribbon };
            _durumYazisi = new BarStaticItem { Caption = "Hazır" };
            _ribbon.Items.Add(_durumYazisi);
            _durumCubugu.ItemLinks.Add(_durumYazisi);

            // "Araç İşlemleri" sayfası ve içindeki grup
            var sayfa = new RibbonPage("Araç İşlemleri");
            var grup = new RibbonPageGroup("Yönetim");
            sayfa.Groups.Add(grup);
            _ribbon.Pages.Add(sayfa);

            DugmeEkle(grup, "Ana Sayfa", Simgeler.AnaSayfa, AnaSayfaAc);
            DugmeEkle(grup, "Araçlar", Simgeler.Arac, AraclarAc);
            DugmeEkle(grup, "Kategoriler", Simgeler.Kategori, KategorilerAc);
            DugmeEkle(grup, "Müşteriler", Simgeler.Musteri, MusterilerAc);
            DugmeEkle(grup, "Kiralamalar", Simgeler.Kiralama, KiralamalarAc);

            // "Yapay Zekâ" sayfası
            var yzSayfa = new RibbonPage("Yapay Zekâ");
            var yzGrup = new RibbonPageGroup("Asistan");
            yzSayfa.Groups.Add(yzGrup);
            _ribbon.Pages.Add(yzSayfa);
            DugmeEkle(yzGrup, "Araç Asistanı", Simgeler.Asistan, AracAsistaniAc);

            // "Görünüm" sayfası: hazır tema ve renk paleti seçiciler
            var gorunumSayfa = new RibbonPage("Görünüm");
            var temaGrup = new RibbonPageGroup("Tema");
            gorunumSayfa.Groups.Add(temaGrup);
            _ribbon.Pages.Add(gorunumSayfa);

            var temaSecici = new SkinDropDownButtonItem { Caption = "Tema", RibbonStyle = RibbonItemStyles.Large };
            var paletSecici = new SkinPaletteDropDownButtonItem { Caption = "Renk Paleti", RibbonStyle = RibbonItemStyles.Large };
            _ribbon.Items.Add(temaSecici);
            _ribbon.Items.Add(paletSecici);
            temaGrup.ItemLinks.Add(temaSecici);
            temaGrup.ItemLinks.Add(paletSecici);

            // Tema ya da palet değişince seçim dosyaya yazılır; sonraki açılışta hatırlanır
            UserLookAndFeel.Default.StyleChanged += (s, e) => TemaYoneticisi.Kaydet();

            Ribbon = _ribbon;
            StatusBar = _durumCubugu;
            Controls.Add(_durumCubugu);
            Controls.Add(_ribbon);

            // Alt formları sekmeli (tab) göstermek için
            _sekmeYoneticisi = new XtraTabbedMdiManager { MdiParent = this };
        }

        private void DugmeEkle(RibbonPageGroup grup, string baslik, string simge, Action tiklandiginda)
        {
            // RibbonStyle.Large: düğme büyük simgeyle, yazısı altında görünür
            var dugme = new BarButtonItem { Caption = baslik, RibbonStyle = RibbonItemStyles.Large };
            dugme.ImageOptions.SvgImage = Simgeler.Al(simge);
            dugme.ImageOptions.SvgImageSize = new Size(32, 32);
            dugme.ItemClick += (s, e) => tiklandiginda();
            _ribbon.Items.Add(dugme);
            grup.ItemLinks.Add(dugme);
        }

        private void AnaSayfaAc() => AltFormAc<AnaSayfaForm>();
        private void AraclarAc() => AltFormAc<AracForm>();
        private void KategorilerAc() => AltFormAc<KategoriForm>();
        private void MusterilerAc() => AltFormAc<MusteriForm>();
        private void KiralamalarAc() => AltFormAc<KiralamaForm>();

        private void AracAsistaniAc()
        {
            bool yeni = !_acikFormlar.ContainsKey(typeof(AracAsistaniForm));
            var asistan = AltFormAc<AracAsistaniForm>();
            if (yeni)
                asistan.KiralaIstendi += AsistandanKirala;
        }

        // Asistanda "Bu Aracı Kirala" denince Kiralama sekmesi araç seçili olarak açılır
        private void AsistandanKirala(int aracId, DateTime baslangic, DateTime bitis)
        {
            if (AltFormAc<KiralamaForm>().AracSec(aracId, baslangic, bitis))
                _durumYazisi.Caption = "Müşteri seçip Kiralamayı Başlat'a basın";
        }

        /// <summary>
        /// T tipindeki alt formu sekmede açar. Zaten açıksa yenisini oluşturmaz, mevcut sekmeyi öne getirir.
        /// </summary>
        private T AltFormAc<T>() where T : XtraForm, new()
        {
            if (_acikFormlar.TryGetValue(typeof(T), out var mevcut) && !mevcut.IsDisposed)
            {
                mevcut.Activate();
                return (T)mevcut;
            }

            var form = new T { MdiParent = this };
            // Form kapanınca listeden çıkar; tekrar açılabilsin
            form.FormClosed += (s, e) => _acikFormlar.Remove(typeof(T));
            _acikFormlar[typeof(T)] = form;
            form.Show();
            return form;
        }
    }
}
