using System.Drawing;
using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using RentACar.Business;
using RentACar.Business.FiyatHesaplama;
using RentACar.Business.Vitrin;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Kiralama Sihirbazı: 5 adımda (Tarih ve Şube → Araç → Güvence ve Ekstralar → Sürücü → Özet ve Onay) kiralama oluşturur.
    /// Sağdaki "Rezervasyon Özeti" her adımda görünür ve seçimlere göre canlı güncellenir.
    /// Bu dosya: iskelet, ortak durum, özet paneli ve gezinme. Adımların içi KiralamaSihirbaziForm.Adimlar.cs dosyasındadır.
    /// </summary>
    public partial class KiralamaSihirbaziForm : XtraForm, ISayfa
    {
        private static readonly CultureInfo Tr = new("tr-TR");
        private const int AdimSayisi = 5;
        private const int BasariAdimi = 5;   // 0-4: adımlar, 5: başarı ekranı

        // ---- Servisler (arayüz DbContext'e değil iş katmanına konuşur)
        private readonly IOturum _oturum;
        private readonly KiralamaServisi _kiralama = new();
        private readonly AracServisi _araclar = new();
        private readonly MusteriServisi _musteriler = new();
        private readonly GuvenceServisi _guvenceServisi = new();
        private readonly SubeServisi _subeServisi = new();
        private readonly KategoriServisi _kategoriServisi = new();

        // ---- Sihirbazın seçimleri
        private Arac? _arac;
        private GuvencePaketi? _guvence;
        private readonly HashSet<int> _ekHizmetler = new();
        private Musteri? _musteri;
        private string? _uygulananKod;
        private int _adim;
        private bool _yukleniyor = true;   // kod ile alan doldururken olayların tetiklenmesini engeller

        // ---- Ortak arayüz parçaları
        private DevExpress.XtraEditors.StepProgressBar _cubuk = null!;
        private readonly Control[] _adimPaneli = new Control[AdimSayisi + 1];   // kaydırılan adımlar XtraScrollableControl: çubuğu koyu temaya uyar
        private Panel _altPanel = null!;
        private SimpleButton _geriDugme = null!, _devamDugme = null!;
        private readonly DXErrorProvider _hata = new();

        /// <summary>Başarı ekranındaki "Rezervasyonlarım / Kiralamalar'a git" düğmesi için ana pencereye haber verir.</summary>
        public event Action<MenuOgesi>? SayfaIstendi;

        /// <summary>Tarihler değişince ana pencereye haber verir (Araç Asistanı aynı tarihlerle açılsın diye).</summary>
        public event Action<DateTime, DateTime>? TarihlerDegisti;

        public KiralamaSihirbaziForm(IOturum oturum)
        {
            _oturum = oturum;
            Text = "Kirala";
            _hata.ContainerControl = this;

            ArayuzuOlustur();
            Olcek.Uygula(this);
            _yukleniyor = false;   // kurulum bitti; artık seçim değişiklikleri özeti günceller
            Sifirla();
        }

        private bool YoneticiMi => _oturum.Yapabilir(Islem.MusteriAdinaKiralamaBaslat);

        // ================= Ana iskelet =================

        private void ArayuzuOlustur()
        {
            // Üst: adım çubuğu
            _cubuk = new DevExpress.XtraEditors.StepProgressBar
            {
                Dock = DockStyle.Top,
                Height = 76,
                AllowUserInteraction = DevExpress.Utils.DefaultBoolean.True,   // yalnızca tamamlanmış adımlara tıklanabilir (ItemClick içinde denetlenir)
                AllowHtmlText = DevExpress.Utils.DefaultBoolean.True,
                ContentAlignment = ContentAlignment.MiddleCenter
            };
            _cubuk.ItemClick += CubukTiklandi;
            // Adım adları yalnızca çubuğun üstünde (ContentBlock1) yazar; metinleri CubuguBoya verir
            for (int i = 0; i < AdimSayisi; i++)
                _cubuk.Items.Add(new StepProgressBarItem());

            // Alt: Geri / Devam
            _geriDugme = FormYardimci.Dugme("Geri", Simgeler.Geri, Geri);
            _geriDugme.Dock = DockStyle.Left;
            _geriDugme.Width = 130;
            _devamDugme = FormYardimci.Dugme("Devam", Simgeler.Ileri, Devam);
            _devamDugme.Dock = DockStyle.Right;
            _devamDugme.Width = 230;
            FormYardimci.DugmeyiOneCikar(_devamDugme);
            _altPanel = new Panel { Dock = DockStyle.Bottom, Height = 64, Padding = new Padding(24, 10, 24, 12) };
            // Dar pencerede sağdaki özet gizlenir; bu düğme onu açılır panel olarak gösterir
            _ozetDugme = FormYardimci.Dugme("Özet", Simgeler.Kiralama, () => OzetiAcKapat(!_ozetPaneli.Visible));
            _ozetDugme.Dock = DockStyle.Right;
            _ozetDugme.Width = 220;
            _ozetDugme.Visible = false;
            _altPanel.Controls.Add(_ozetDugme);
            _altPanel.Controls.Add(new Panel { Dock = DockStyle.Right, Width = 10 });
            _altPanel.Controls.Add(_devamDugme);
            _altPanel.Controls.Add(_geriDugme);

            // Orta: adım panelleri (aynı yerde üst üste, biri görünür)
            var orta = new Panel { Dock = DockStyle.Fill };
            var icerik = new Panel { Dock = DockStyle.Fill };
            orta.Controls.Add(icerik);
            orta.Controls.Add(_altPanel);

            _adimPaneli[0] = Adim1Olustur();
            _adimPaneli[1] = Adim2Olustur();
            _adimPaneli[2] = Adim3Olustur();
            _adimPaneli[3] = Adim4Olustur();
            _adimPaneli[4] = Adim5Olustur();
            _adimPaneli[BasariAdimi] = BasariOlustur();
            foreach (Control p in _adimPaneli)
            {
                p.Dock = DockStyle.Fill;
                p.Visible = false;
                icerik.Controls.Add(p);
            }

            // Form: önce Fill, sonra kenarlar (WinForms yerleşim sırası)
            Controls.Add(orta);
            _ozetPaneli = OzetPaneliOlustur();
            Controls.Add(_ozetPaneli);
            Controls.Add(_cubuk);
            Resize += (s, e) => OzetiYerlestir();
        }

        private Panel _ozetPaneli = null!;
        private SimpleButton _ozetDugme = null!;
        private bool _ozetAcilir;

        // Geniş pencerede özet sağda sabit durur; darda adımlara yer açmak için açılır panele dönüşür
        private void OzetiYerlestir()
        {
            bool acilir = ClientSize.Width < Olcek.Px(1150);
            if (acilir != _ozetAcilir)
            {
                _ozetAcilir = acilir;
                _ozetDugme.Visible = acilir;
                _ozetPaneli.Name = acilir ? "acilirPanel" : "";
                _ozetPaneli.Dock = acilir ? DockStyle.None : DockStyle.Right;
                _ozetPaneli.BackColor = acilir ? Tema.PanelZemin : Color.Empty;
                _ozetSatirlari.BackColor = _ozetPaneli.BackColor;   // kaydırma alanı eski rengi hatırlıyor; panelle birlikte değiştirilir
                _ozetPaneli.Width = Olcek.Px(360);
                Controls.SetChildIndex(_ozetPaneli, acilir ? 0 : 1);
                _ozetPaneli.Visible = !acilir;
            }
            if (acilir)
                _ozetPaneli.SetBounds(ClientSize.Width - Olcek.Px(360), _cubuk.Height, Olcek.Px(360), ClientSize.Height - _cubuk.Height - _altPanel.Height);
            _ozetFoto.Height = Olcek.Px(_ozetPaneli.Height < Olcek.Px(640) ? 120 : 190);   // kısa ekranda satırlara yer kalsın
        }

        private void OzetiAcKapat(bool ac)
        {
            if (_ozetAcilir) _ozetPaneli.Visible = ac;
        }

        /// <summary>Adım başlığı: üstte büyük başlık, hemen altında ayrı bir satırda soluk açıklama (ayrı etiketler, bitişik görünmez).</summary>
        private static Control Baslik(string ana, string aciklama)
        {
            var kap = new Panel { Dock = DockStyle.Top, Height = 72 };
            var altYazi = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 24, Text = aciklama };
            altYazi.Appearance.ForeColor = Tema.SolukYazi;
            altYazi.Appearance.Font = Tema.Yazi(10F);
            var ustYazi = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 40, Text = ana };
            ustYazi.Appearance.Font = Tema.Baslik(18F);
            ustYazi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;
            kap.Controls.Add(altYazi);   // Dock.Top: son eklenen en üstte olur
            kap.Controls.Add(ustYazi);
            return kap;
        }

        // ================= Sağ panel: Rezervasyon Özeti =================

        private HeroPaneli _ozetFoto = null!;
        private LabelControl _ozetAracAdi = null!, _ozetToplam = null!;
        private XtraScrollableControl _ozetSatirlari = null!;

        private Panel OzetPaneliOlustur()
        {
            var panel = new Panel { Dock = DockStyle.Right, Width = 360, Padding = new Padding(16, 8, 20, 16) };

            _ozetToplam = new LabelControl { Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.None, Height = 64, AllowHtmlString = true };
            _ozetToplam.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

            // Bilgi ve fiyat satırlarının konacağı alan; her satır kendi küçük tablosudur (satır şablonu)
            _ozetSatirlari = new XtraScrollableControl { Dock = DockStyle.Fill };

            _ozetAracAdi = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 34, AllowHtmlString = true };
            _ozetFoto = new HeroPaneli { Dock = DockStyle.Top, Height = 190, KoseYaricapi = 14, SolKaraltma = false, BosSimge = Simgeler.Logo, BosYazi = "Araç seçin" };

            var baslik = new LabelControl
            {
                Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 36, AllowHtmlString = true,
                Text = "<size=14><b>Rezervasyon Özeti</b></size>"
            };

            // Fill en önce, kenarlar sonra eklenir; üstten alta görünüm: başlık, foto, araç adı, satırlar
            panel.Controls.Add(_ozetSatirlari);
            panel.Controls.Add(_ozetToplam);
            panel.Controls.Add(_ozetAracAdi);
            panel.Controls.Add(_ozetFoto);
            panel.Controls.Add(baslik);
            return panel;
        }

        private static string Para(decimal tutar) => tutar.ToString("N0", Tr) + " ₺";
        private static string Soluk(string metin) => $"<color={ColorTranslator.ToHtml(Tema.SolukYazi)}>{metin}</color>";

        /// <summary>Özet panelini mevcut seçimlere göre yeniden çizer. Hata olursa panel sessizce boş kalır (hata ilgili adımda gösterilir).</summary>
        private void OzetiGuncelle()
        {
            if (_yukleniyor) return;

            // Araç
            _ozetFoto.Foto = _arac != null ? AracFotografi.Getir(_arac.Plaka) : null;
            _ozetAracAdi.Text = _arac != null
                ? $"<size=12><b>{_arac.Marka} {_arac.Model}</b></size>  {Soluk(_arac.Kategori.Ad)}"
                : Soluk("Henüz araç seçilmedi");

            var (bas, bit) = TarihleriOku();
            int gun = KiralamaServisi.GunSayisi(bas, bit);
            string alis = SubeAdi(_alisSube), iade = _farkliSube.Checked ? SubeAdi(_iadeSube) : alis;
            FiyatDokumu? dokum = DokumuHesapla(bas, bit);

            // Satırları sırayla topla; Dock.Top kullanıldığı için sonda ters çevrilerek eklenir
            var satirlar = new List<Control>
            {
                OzetSatiri("Alış", $"{bas:dd MMM yyyy}"),
                OzetSatiri("İade", $"{bit:dd MMM yyyy}"),
                OzetSatiri("Süre", $"{gun} günlük kiralama"),
                OzetSatiri("Alış şubesi", alis),
                OzetSatiri("İade şubesi", iade),
                OzetAyraci()
            };

            if (dokum != null)
            {
                foreach (FiyatKalemi k in dokum.Kalemler)
                {
                    bool indirim = k.Tur is KalemTuru.UzunDonemIndirimi or KalemTuru.KampanyaIndirimi;
                    satirlar.Add(OzetSatiri(k.Ad, (k.Tutar < 0 ? "−" : "") + Para(Math.Abs(k.Tutar)), indirim ? Tema.Basarili : Tema.AcikYazi, indirim ? Tema.Basarili : null));
                }
                satirlar.Add(OzetAyraci());
                satirlar.Add(OzetSatiri("Ara toplam", Para(dokum.Toplam), Tema.AcikYazi, null, true));
                if (_guvence != null)
                {
                    decimal muafiyet = _guvence.MuafiyetHesapla(_arac?.Kategori.Ad);
                    satirlar.Add(OzetSatiri("Muafiyet", muafiyet == 0 ? "yok" : Para(muafiyet), Tema.SolukYazi, Tema.SolukYazi));
                }
            }

            _ozetSatirlari.SuspendLayout();
            foreach (Control c in _ozetSatirlari.Controls.Cast<Control>().ToList()) { _ozetSatirlari.Controls.Remove(c); c.Dispose(); }
            for (int i = satirlar.Count - 1; i >= 0; i--) _ozetSatirlari.Controls.Add(Olcek.Buyut(satirlar[i]));
            _ozetSatirlari.ResumeLayout(true);

            _ozetDugme.Text = dokum == null ? "Özet" : $"Özet: {Para(dokum.Toplam)}";
            _ozetToplam.Text = dokum == null
                ? Soluk("Toplam tutar için araç seçin")
                : $"<size=10>{Soluk("TOPLAM")}</size><br><size=22><b><color={ColorTranslator.ToHtml(Tema.Altin)}>{Para(dokum.Toplam)}</color></b></size>";
        }

        /// <summary>
        /// Özetin tek satırı: solda ad (uzunsa kelime kaydırır), sağda tutar; ikisi hep aynı satırdadır.
        /// Her satır kendi küçük tablosu olduğu için kalem sayısı değişince düzen bozulmaz.
        /// </summary>
        private static Control OzetSatiri(string ad, string deger, Color? degerRengi = null, Color? adRengi = null, bool kalin = false) =>
            FormYardimci.BilgiSatiri(ad, deger, degerRengi, adRengi, kalin);

        /// <summary>Bölümler arasındaki ince ayraç çizgisi.</summary>
        private static Control OzetAyraci() => new SeparatorControl { Dock = DockStyle.Top, Height = 10 };

        /// <summary>
        /// Seçimlere göre fiyat dökümünü hesaplar; araç yoksa ya da tarih geçersizse null.
        /// Daha önce uygulanan kampanya kodu artık geçerli değilse (tarih/araç değişti) koddan vazgeçilir ve kullanıcıya nedeni yazılır.
        /// </summary>
        private FiyatDokumu? DokumuHesapla(DateTime bas, DateTime bit)
        {
            if (_arac == null) return null;
            try
            {
                return _kiralama.FiyatDokumuHesapla(_arac.Id, bas, bit, _guvence?.Id, _ekHizmetler, _uygulananKod);
            }
            catch (IsKuraliException ex) when (_uygulananKod != null)
            {
                string eski = _uygulananKod;
                _uygulananKod = null;
                KodSonucunuYaz($"{eski} kodu artık geçerli değil: {ex.Message}", false);
                return DokumuHesapla(bas, bit);
            }
            catch (IsKuraliException)
            {
                return null;   // tarih geçersiz: ilgili adım uyarıyı kendisi gösterir
            }
        }

        // ================= Gezinme =================

        private void AdimaGit(int adim)
        {
            _adim = adim;
            OzetiAcKapat(false);
            for (int i = 0; i < _adimPaneli.Length; i++)
                _adimPaneli[i].Visible = i == adim;

            bool basari = adim == BasariAdimi;
            _altPanel.Visible = !basari;
            CubuguBoya(adim);

            _geriDugme.Visible = adim > 0;
            OnayDugmesiniGuncelle();

            // Adıma girerken o adımın içeriği güncel seçimlere göre yenilenir
            switch (adim)
            {
                case 1: AraclariYukle(); break;
                case 2: GuvenceKartlariniGuncelle(); break;
                case 3: SurucuAdiminiHazirla(); break;
                case 4: OnayAdiminiHazirla(); break;
            }
            OzetiGuncelle();
        }

        private bool _cubukGuncelleniyor;

        /// <summary>
        /// Adım çubuğunu boyar: tamamlananlar "✓" işaretli altın, mevcut adım açık altın ve kalın, gelecek adımlar gri.
        /// </summary>
        private void CubuguBoya(int adim)
        {
            _cubukGuncelleniyor = true;
            try
            {
                string[] adlar = { "Tarih ve Şube", "Araç", "Güvence ve Ekstralar", "Sürücü", "Özet ve Onay" };
                _cubuk.SelectedItemIndex = Math.Min(adim, AdimSayisi - 1);
                for (int i = 0; i < AdimSayisi; i++)
                {
                    var oge = _cubuk.Items[i];
                    bool tamam = i < adim, mevcut = i == adim;
                    oge.State = tamam || mevcut ? StepProgressBarItemState.Active : StepProgressBarItemState.Inactive;
                    oge.Appearance.ActiveIndicatorColor = mevcut ? Tema.KiradaYazi : Tema.Altin;
                    oge.Appearance.InactiveIndicatorColor = Color.FromArgb(90, 90, 96);
                    oge.ContentBlock1.Caption = tamam ? $"✓ {i + 1}. {adlar[i]}"
                                              : mevcut ? $"<b>{i + 1}. {adlar[i]}</b>"
                                              : $"{i + 1}. {adlar[i]}";
                }
            }
            finally { _cubukGuncelleniyor = false; }
        }

        /// <summary>Tamamlanmış (geride kalan) bir adıma tıklanınca o adıma dönülür; ileri adımlara tıklama yok sayılır.</summary>
        private void CubukTiklandi(object? sender, StepProgressBarItemClickEventArgs e)
        {
            e.Handled = true;
            if (_cubukGuncelleniyor || _adim >= BasariAdimi) return;
            int hedef = _cubuk.Items.IndexOf(e.Item);
            if (hedef >= 0 && hedef < _adim) AdimaGit(hedef);
        }

        private void Geri()
        {
            if (_adim > 0) AdimaGit(_adim - 1);
        }

        private void Devam()
        {
            try
            {
                if (!AdimiDogrula(_adim)) return;
                if (_adim == AdimSayisi - 1) KiralamayiOnayla();
                else AdimaGit(_adim + 1);
            }
            catch (IsKuraliException ex) { FormYardimci.UyariGoster(ex.Message); }
            catch (Exception ex) { FormYardimci.HataGoster("İşlem sırasında bir hata oluştu:\n" + ex.Message); }
        }

        private bool AdimiDogrula(int adim) => adim switch
        {
            0 => Adim1Dogrula(),
            1 => Adim2Dogrula(),
            2 => true,   // güvence her zaman seçili (varsayılan), ek hizmet isteğe bağlı
            3 => Adim4Dogrula(),
            4 => Adim5Dogrula(),
            _ => true
        };

        // ================= Dışarıdan başlatma =================

        /// <summary>
        /// Sihirbazı verilen ön seçimlerle açar. Araç ve tarih biliniyorsa Güvence adımından,
        /// yalnızca tarih/kategori biliniyorsa Araç adımından, hiçbiri yoksa baştan başlar.
        /// </summary>
        public void Baslat(int? aracId = null, DateTime? baslangic = null, DateTime? bitis = null, string? kategori = null,
            int? guvenceId = null, IEnumerable<int>? ekHizmetIdleri = null, int? musteriId = null)
        {
            Sifirla();
            if (musteriId is int mid && YoneticiMi)   // "Bu Müşteriye Kirala": sürücü adımında müşteri hazır gelir
            {
                MusteriListesiniYukle();
                _musteriSec.EditValue = mid;
            }
            if (baslangic == null && aracId == null && kategori == null)
            {
                AdimaGit(0);
                return;
            }

            DateTime bas = (baslangic ?? DateTime.Today).Date;
            if (bas < DateTime.Today) bas = DateTime.Today;
            DateTime bit = (bitis ?? bas.AddDays(3)).Date;
            if (bit < bas) bit = bas;
            TarihleriYaz(bas, bit);
            KategoriSec(kategori);

            if (aracId is int id)
            {
                try
                {
                    _arac = _araclar.MusaitAraclariListele(bas, bit).FirstOrDefault(a => a.Id == id);
                    if (_arac == null)
                    {
                        FormYardimci.UyariGoster("Seçtiğiniz araç bu tarihlerde müsait değil ya da poliçesi geçerli değil. Lütfen listeden başka bir araç seçin.");
                        AdimaGit(1);
                        return;
                    }
                    // Asistandan geliyorsa önerilen güvence ve ek hizmetler (ör. Kar Zinciri) hazır işaretlenir
                    if (guvenceId is int gid && _guvenceKartlari.Select(k => k.Paket).FirstOrDefault(p => p.Id == gid) is { } paket)
                        _guvence = paket;
                    foreach (int ekId in ekHizmetIdleri ?? Enumerable.Empty<int>()) _ekHizmetler.Add(ekId);
                    AdimaGit(2);
                    return;
                }
                catch (IsKuraliException ex) { FormYardimci.UyariGoster(ex.Message); AdimaGit(0); return; }
            }
            AdimaGit(1);
        }

        public void SayfaGosterildi()
        {
            // Yönetici: başka sayfada eklenen müşteriler listede görünsün
            if (YoneticiMi) MusteriListesiniYukle();
        }

        /// <summary>Tüm seçimleri başa döndürür (Yeni Kiralama ve ilk açılış).</summary>
        private void Sifirla()
        {
            _arac = null;
            _ekHizmetler.Clear();
            _uygulananKod = null;
            _guvence = null;
            _musteri = YoneticiMi ? null : (_oturum.MusteriId is int id ? _musteriler.Getir(id) : null);
            AdimlariSifirla();
            AdimaGit(0);
        }
    }
}
