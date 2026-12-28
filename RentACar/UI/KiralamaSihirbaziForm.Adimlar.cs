using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using LayoutVisibility = DevExpress.XtraLayout.Utils.LayoutVisibility;
using RentACar.Business;
using RentACar.Business.Vitrin;
using RentACar.Entities;

namespace RentACar.UI
{
    // Sihirbazın 1. ve 2. adımı. Her adımın bir Olustur (arayüz), Dogrula (kendi kontrolü) ve gerekirse Hazirla (girişte yenileme) metodu vardır.
    public partial class KiralamaSihirbaziForm
    {
        // ================= Adım 1: Tarih ve Şube =================

        private DateEdit _alisTarih = null!, _iadeTarih = null!;
        private TimeEdit _alisSaat = null!, _iadeSaat = null!;
        private LookUpEdit _alisSube = null!, _iadeSube = null!;
        private CheckEdit _farkliSube = null!;
        private LabelControl _gunEtiketi = null!;
        private LayoutControlItem _iadeSubeOgesi = null!;

        private Panel Adim1Olustur()
        {
            var panel = new Panel { Padding = new Padding(24, 12, 24, 0), AutoScroll = true };

            _alisTarih = TarihEditoru(DateTime.Today);
            _iadeTarih = TarihEditoru(DateTime.Today);
            _alisSaat = SaatEditoru();
            _iadeSaat = SaatEditoru();
            _alisSube = SubeEditoru("Alış şubesini seçin");
            _iadeSube = SubeEditoru("İade şubesini seçin");
            _farkliSube = new CheckEdit { Text = "Farklı şubeye iade edeceğim" };
            _gunEtiketi = new LabelControl { AllowHtmlString = true };

            foreach (var e in new BaseEdit[] { _alisTarih, _iadeTarih, _alisSaat, _iadeSaat, _alisSube, _iadeSube })
                e.EditValueChanged += (s, a) => Adim1Degisti((Control)s!);
            _farkliSube.CheckedChanged += (s, a) =>
            {
                _iadeSubeOgesi.Visibility = _farkliSube.Checked ? LayoutVisibility.Always : LayoutVisibility.Never;
                Adim1Degisti(_farkliSube);
            };

            var form = new LayoutControl { Dock = DockStyle.Left, Width = 660 };
            form.BeginUpdate();
            try
            {
                form.AddItem("Alış tarihi", _alisTarih);
                form.AddItem("Alış saati", _alisSaat);
                form.AddItem("İade tarihi", _iadeTarih);
                form.AddItem("İade saati", _iadeSaat);
                // Başlıksız satırda tek boşluk yazılır: boş metin verilirse LayoutControl kendi "Item" yazısını gösterir
                form.AddItem(" ", _gunEtiketi);
                form.AddItem("Alış şubesi", _alisSube);
                form.AddItem(" ", _farkliSube);
                _iadeSubeOgesi = form.AddItem("İade şubesi", _iadeSube);
                _iadeSubeOgesi.Visibility = LayoutVisibility.Never;
            }
            finally { form.EndUpdate(); }

            panel.Controls.Add(form);
            panel.Controls.Add(Baslik("Tarih ve Şube", "Aracı ne zaman ve hangi şubeden alacağınızı seçin."));
            return panel;
        }

        private static DateEdit TarihEditoru(DateTime deger)
        {
            var e = new DateEdit { EditValue = deger };
            e.Properties.MinValue = DateTime.Today;
            e.Properties.MaxValue = DateTime.Today.AddYears(2);
            return e;
        }

        /// <summary>Saat kutusu: saniye gösterilmez (10:00).</summary>
        private static TimeEdit SaatEditoru()
        {
            var e = new TimeEdit { EditValue = new DateTime(2000, 1, 1, 10, 0, 0) };
            e.Properties.EditMask = "HH:mm";
            e.Properties.UseMaskAsDisplayFormat = true;
            return e;
        }

        private LookUpEdit SubeEditoru(string ipucu)
        {
            var e = new LookUpEdit();
            e.Properties.DataSource = _subeServisi.Listele();
            e.Properties.DisplayMember = "Ad";
            e.Properties.ValueMember = "Id";
            e.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Şube"));
            e.Properties.ShowHeader = false;
            e.Properties.NullText = ipucu;
            return e;
        }

        private void Adim1Degisti(Control kaynak)
        {
            if (_yukleniyor) return;
            _hata.SetError(kaynak, "");

            // İade tarihi alıştan önce olamaz: alış ilerletilirse iade de ona çekilir
            if (kaynak == _alisTarih)
            {
                DateTime alis = Tarih(_alisTarih);
                _iadeTarih.Properties.MinValue = alis;
                if (Tarih(_iadeTarih) < alis) _iadeTarih.EditValue = alis;
            }

            var (bas, bit) = TarihleriOku();
            int gun = KiralamaServisi.GunSayisi(bas, bit);
            _gunEtiketi.Text = $"<size=11><b>{gun} günlük</b> kiralama</size>";
            TarihlerDegisti?.Invoke(bas.Date, bit.Date);
            OzetiGuncelle();
        }

        private static DateTime Tarih(DateEdit e) => e.EditValue is DateTime d ? d.Date : DateTime.Today;
        private static TimeSpan Saat(TimeEdit e) => e.EditValue is DateTime d ? d.TimeOfDay : new TimeSpan(10, 0, 0);
        private static string SaatMetni(TimeEdit e) => Saat(e).ToString(@"hh\:mm");

        /// <summary>Tarih + saat birlikte okunur (görüntü için); kiralama kaydı takvim gününe göre tutulur.</summary>
        private (DateTime Bas, DateTime Bit) TarihleriOku() =>
            (Tarih(_alisTarih) + Saat(_alisSaat), Tarih(_iadeTarih) + Saat(_iadeSaat));

        private void TarihleriYaz(DateTime bas, DateTime bit)
        {
            _yukleniyor = true;
            try
            {
                _alisTarih.EditValue = bas;
                _iadeTarih.Properties.MinValue = bas;
                _iadeTarih.EditValue = bit;
            }
            finally { _yukleniyor = false; }
            Adim1Degisti(_alisTarih);
        }

        // Ad, seçili Id ile servisten bulunur: LookUpEdit.GetSelectedDataRow liste hiç açılmadıysa boş dönüyordu
        private string SubeAdi(LookUpEdit e) => _subeServisi.Bul(e.EditValue as string)?.Ad ?? "—";

        private bool Adim1Dogrula()
        {
            _hata.ClearErrors();
            bool tamam = true;
            void Uyar(Control c, string mesaj) { _hata.SetError(c, mesaj, ErrorType.Warning); tamam = false; }

            if (_alisTarih.EditValue is not DateTime alis) Uyar(_alisTarih, "Alış tarihini seçin.");
            else if (alis.Date < DateTime.Today) Uyar(_alisTarih, "Alış tarihi geçmiş bir tarih olamaz.");

            if (_iadeTarih.EditValue is not DateTime iade) Uyar(_iadeTarih, "İade tarihini seçin.");
            else if (_alisTarih.EditValue is DateTime a && iade.Date < a.Date) Uyar(_iadeTarih, "İade tarihi alış tarihinden önce olamaz.");

            if (_alisSaat.EditValue == null) Uyar(_alisSaat, "Alış saatini girin.");
            if (_iadeSaat.EditValue == null) Uyar(_iadeSaat, "İade saatini girin.");
            if (_alisSube.EditValue == null) Uyar(_alisSube, "Alış şubesini seçin.");
            if (_farkliSube.Checked && _iadeSube.EditValue == null) Uyar(_iadeSube, "İade şubesini seçin.");
            return tamam;
        }

        // ================= Adım 2: Araç =================

        private readonly Dictionary<string, CheckButton> _kategoriDugmeleri = new();
        private ComboBoxEdit _siralama = null!;
        private FlowLayoutPanel _aracAkisi = null!;
        private LabelControl _aracUyari = null!;
        private readonly Dictionary<int, SecimKarti> _aracKartlari = new();
        private string _seciliKategori = "";   // "" = Tümü

        private Panel Adim2Olustur()
        {
            var panel = new Panel { Padding = new Padding(24, 12, 24, 0) };

            _aracUyari = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 26, AllowHtmlString = true };

            // Kategori düğmeleri (Tümü + kategoriler) ve sıralama
            _siralama = new ComboBoxEdit { Width = 200, Margin = new Padding(3) };
            _siralama.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _siralama.Properties.Items.AddRange(new[] { "Fiyat: önce düşük", "Fiyat: önce yüksek", "Marka ve model" });
            _siralama.SelectedIndex = 0;
            _siralama.SelectedIndexChanged += (s, e) => { if (!_yukleniyor) AraclariYukle(); };

            var dugmeAkisi = new FlowLayoutPanel();
            var adlar = new List<string> { "" };
            adlar.AddRange(_kategoriServisi.Listele().Select(k => k.Ad).OrderBy(KategoriOzeti.Sira));
            foreach (string ad in adlar)
            {
                var d = new CheckButton { Text = ad == "" ? "Tümü" : ad, GroupIndex = 2, Tag = ad, Checked = ad == "", Width = 120, Height = 34 };
                d.CheckedChanged += (s, e) =>
                {
                    if (_yukleniyor || !((CheckButton)s!).Checked) return;
                    _seciliKategori = (string)((CheckButton)s).Tag!;
                    AraclariYukle();
                };
                _kategoriDugmeleri[ad] = d;
                dugmeAkisi.Controls.Add(d);
            }
            var ust = new IkiYanliSatir(dugmeAkisi, _siralama);

            _aracAkisi = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(0, 8, 0, 0) };
            _aracAkisi.SizeChanged += (s, e) => KartlariSutunlaraYay(_aracAkisi, 270);

            panel.Controls.Add(_aracAkisi);
            panel.Controls.Add(_aracUyari);
            panel.Controls.Add(ust);
            panel.Controls.Add(Baslik("Araç Seçimi", "Seçtiğiniz tarihlerde müsait olan ve poliçeleri geçerli araçlar listelenir."));
            return panel;
        }

        /// <summary>Akıştaki kartları sütunlara böler; her kart en az verilen genişlikte olur ve satırı eşit doldurur.</summary>
        private static void KartlariSutunlaraYay(FlowLayoutPanel akis, int enAzGenislik)
        {
            if (akis.Controls.Count == 0) return;
            int alan = akis.Width - akis.Padding.Horizontal - (akis.AutoScroll ? SystemInformation.VerticalScrollBarWidth + 2 : 0);
            int bosluk = akis.Controls[0].Margin.Horizontal;
            int sutun = Math.Max(1, alan / (Olcek.Px(enAzGenislik) + bosluk));
            int genislik = alan / sutun - bosluk;
            if (genislik <= 0 || akis.Controls[0].Width == genislik) return;
            akis.SuspendLayout();
            foreach (Control kart in akis.Controls) kart.Width = genislik;
            akis.ResumeLayout();
        }

        private void KategoriSec(string? kategori)
        {
            _seciliKategori = kategori ?? "";
            if (_kategoriDugmeleri.TryGetValue(_seciliKategori, out var d))
            {
                _yukleniyor = true;
                d.Checked = true;
                _yukleniyor = false;
            }
            else _seciliKategori = "";
        }

        private void AraclariYukle()
        {
            _aracAkisi.SuspendLayout();
            _aracAkisi.Controls.Clear();
            _aracKartlari.Clear();
            try
            {
                var (bas, bit) = TarihleriOku();
                List<Arac> tum = _araclar.KiralanabilirAraclariListele(bas, bit);

                // Seçili araç artık listede yoksa (tarih değişti) seçim kaldırılır
                if (_arac != null && tum.All(a => a.Id != _arac.Id))
                {
                    _arac = null;
                    _aracUyari.Text = $"<color={ColorTranslator.ToHtml(Tema.Uyari)}>Önceki aracınız bu tarihlerde müsait değil; lütfen başka bir araç seçin.</color>";
                }
                else _aracUyari.Text = "";

                // Kategori düğmelerindeki sayılar o tarihlere göre güncellenir
                foreach (var (ad, d) in _kategoriDugmeleri)
                {
                    d.Text = ad == "" ? $"Tümü ({tum.Count})" : $"{ad} ({tum.Count(a => a.Kategori.Ad == ad)})";
                    FormYardimci.GenisligiYaziyaUydur(d);
                }

                IEnumerable<Arac> liste = tum.Where(a => _seciliKategori == "" || a.Kategori.Ad == _seciliKategori);
                liste = _siralama.SelectedIndex switch
                {
                    1 => liste.OrderByDescending(a => a.GunlukUcret),
                    2 => liste.OrderBy(a => a.Marka).ThenBy(a => a.Model),
                    _ => liste.OrderBy(a => a.GunlukUcret)
                };

                int gun = KiralamaServisi.GunSayisi(bas, bit);
                foreach (Arac a in liste)
                {
                    SecimKarti kart = AracKartiOlustur(a, gun, bas, bit);
                    _aracKartlari[a.Id] = kart;
                    _aracAkisi.Controls.Add(Olcek.Buyut(kart));
                }
                KartlariSutunlaraYay(_aracAkisi, 270);
                if (_aracKartlari.Count == 0)
                    _aracUyari.Text = $"<color={ColorTranslator.ToHtml(Tema.Uyari)}>Bu seçimle uygun araç bulunamadı. Tarihleri ya da kategoriyi değiştirin.</color>";
            }
            catch (IsKuraliException ex)
            {
                _aracUyari.Text = $"<color={ColorTranslator.ToHtml(Tema.Uyari)}>{ex.Message}</color>";
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Araçlar listelenirken bir hata oluştu:\n" + ex.Message);
            }
            finally { _aracAkisi.ResumeLayout(); }
        }

        private const AnchorStyles SolSag = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;   // kart genişleyince içi de genişler

        private SecimKarti AracKartiOlustur(Arac a, int gun, DateTime bas, DateTime bit)
        {
            var kart = new SecimKarti { Size = new Size(300, 300), Margin = new Padding(0, 0, 16, 16), Secili = _arac?.Id == a.Id };

            var foto = new HeroPaneli { Location = new Point(10, 10), Size = new Size(280, 175), KoseYaricapi = 10, SolKaraltma = false, Foto = AracFotografi.Getir(a.Plaka), Anchor = SolSag };
            var kategori = new Rozet { Location = new Point(10, 10) };
            kategori.Ayarla(a.Kategori.Ad, Color.FromArgb(200, 20, 20, 24), Tema.AcikYazi);
            foto.Controls.Add(kategori);
            if (a.PoliceDurumuHesapla(DateTime.Today) == PoliceDurumu.Yaklasiyor)
            {
                var police = new Rozet { Location = new Point(10, 40) };
                police.Ayarla("Poliçe Yaklaşıyor", Tema.Uyari, Tema.AltinUstuYazi);
                foto.Controls.Add(police);
            }

            LabelControl Yazi(string metin, int y, Font font, Color renk)
            {
                var l = new LabelControl { Text = metin, Location = new Point(14, y), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(272, 24), AllowHtmlString = true, Anchor = SolSag };
                l.Appearance.Font = font; l.Appearance.ForeColor = renk; l.Appearance.BackColor = Color.Transparent;
                return l;
            }

            decimal toplam = 0;
            try { toplam = _kiralama.FiyatDokumuHesapla(a.Id, bas, bit).Toplam; } catch (IsKuraliException) { /* toplam gösterilmez */ }

            kart.Controls.Add(foto);
            kart.Controls.Add(Yazi($"{a.Marka} {a.Model}", 194, Tema.Baslik(12.5F), Tema.AcikYazi));
            kart.Controls.Add(Yazi($"{EnumYardimci.Metin(a.YakitTipi)}  •  {EnumYardimci.Metin(a.VitesTipi)}  •  {a.Yil}", 220, Tema.Yazi(9F), Tema.SolukYazi));
            kart.Controls.Add(Yazi($"{Para(a.GunlukUcret)} / gün", 256, Tema.Baslik(11F), Tema.Altin));
            var toplamEtiketi = Yazi($"{gun} gün: {Para(toplam)}", 256, Tema.Baslik(11F), Tema.AcikYazi);
            toplamEtiketi.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
            kart.Controls.Add(toplamEtiketi);

            kart.TiklamaBagla(() => AraciSec(a));
            return kart;
        }

        private void AraciSec(Arac a)
        {
            _arac = a;
            foreach (var (id, k) in _aracKartlari) k.Secili = id == a.Id;
            _aracUyari.Text = "";
            OzetiGuncelle();
        }

        private bool Adim2Dogrula()
        {
            _hata.ClearErrors();
            if (_arac != null) return true;
            _aracUyari.Text = $"<color={ColorTranslator.ToHtml(Tema.Uyari)}><b>Devam etmek için bir araç seçin.</b></color>";
            return false;
        }
    }
}
