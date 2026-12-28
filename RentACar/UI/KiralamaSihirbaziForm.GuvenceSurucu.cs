using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using LayoutVisibility = DevExpress.XtraLayout.Utils.LayoutVisibility;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    // Sihirbazın 3. (Güvence ve Ekstralar) ve 4. (Sürücü) adımı
    public partial class KiralamaSihirbaziForm
    {
        // ================= Adım 3: Güvence ve Ekstralar =================

        private readonly List<(GuvencePaketi Paket, SecimKarti Kart, LabelControl Ucret, LabelControl Muafiyet, LabelControl Durum)> _guvenceKartlari = new();
        private readonly Dictionary<int, (SecimKarti Kart, Rozet Durum)> _ekHizmetKartlari = new();

        private Panel Adim3Olustur()
        {
            var panel = new Panel { Padding = new Padding(24, 12, 24, 0), AutoScroll = true };
            panel.AutoScrollMinSize = new Size(0, 780);

            // ✓ / ✗ işaretleri font karakteri değil SVG simgedir (karakter simgeleri bazı yazı tiplerinde bozuk çıkabiliyor)
            var tik = Simgeler.Al(Simgeler.Baslat) is { } t ? Simgeler.Boya(t, Tema.Basarili) : null;
            var capraz = Simgeler.Al(Simgeler.Iptal) is { } c ? Simgeler.Boya(c, Color.FromArgb(110, 110, 116)) : null;

            List<GuvencePaketi> paketler = _guvenceServisi.PaketleriListele();
            // Tüm paketlerdeki kapsamlar tek listede toplanır; her kartta olanlar ✓, olmayanlar ✗ gösterilir
            List<string> kapsamlar = paketler.SelectMany(p => p.KapsamListesi).Distinct().ToList();

            var tablo = new TableLayoutPanel
            {
                Location = new Point(24, 90), Size = new Size(1000, 440), ColumnCount = Math.Max(1, paketler.Count),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            for (int i = 0; i < tablo.ColumnCount; i++) tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / tablo.ColumnCount));

            foreach (GuvencePaketi p in paketler)
            {
                // Boyut, etiketler eklenmeden verilir: sağa yaslanan yazılar kart genişliğiyle birlikte uzar
                var kart = new SecimKarti { Size = new Size(276, 440), Dock = DockStyle.Fill, Margin = new Padding(0, 0, 14, 0) };

                LabelControl Etiket(string metin, int y, Font font, Color renk, int yukseklik)
                {
                    var l = new LabelControl
                    {
                        Text = metin, Location = new Point(18, y), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(240, yukseklik),
                        AllowHtmlString = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                    };
                    l.Appearance.Font = font; l.Appearance.ForeColor = renk; l.Appearance.BackColor = Color.Transparent;
                    return l;
                }

                kart.Controls.Add(Etiket(p.Ad, 18, Tema.Baslik(15F), Tema.AcikYazi, 30));
                var ucret = Etiket("", 54, Tema.Baslik(18F), Tema.Altin, 36);
                var muaf = Etiket("", 96, Tema.Yazi(10F), Tema.SolukYazi, 24);
                kart.Controls.Add(ucret);
                kart.Controls.Add(muaf);
                kart.Controls.Add(Etiket("KAPSAM", 136, Tema.Yazi(8.5F, FontStyle.Bold), Tema.SolukYazi, 20));

                int y = 160;
                foreach (string kapsam in kapsamlar)
                {
                    bool dahil = p.KapsamListesi.Contains(kapsam);
                    var satir = Etiket(kapsam, y, Tema.Yazi(10F), dahil ? Tema.AcikYazi : Color.FromArgb(110, 110, 116), 24);
                    satir.ImageOptions.SvgImage = dahil ? tik : capraz;
                    satir.ImageOptions.SvgImageSize = new Size(18, 18);
                    satir.ImageOptions.Alignment = ContentAlignment.MiddleLeft;
                    satir.Padding = new Padding(6, 0, 0, 0);
                    kart.Controls.Add(satir);
                    y += 28;
                }

                var durum = Etiket("", 392, Tema.Baslik(10.5F), Tema.Altin, 26);
                kart.Controls.Add(durum);

                if (p.Ad.Contains("Standart", StringComparison.OrdinalIgnoreCase))
                {
                    var onerilen = new Rozet { Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(180, 60) };   // ücret satırının sağında: dar kartta paket adının üstüne binmez
                    onerilen.Ayarla("Önerilen", Tema.Altin, Tema.AltinUstuYazi);
                    kart.Controls.Add(onerilen);
                    onerilen.BringToFront();
                }

                GuvencePaketi paket = p;
                kart.TiklamaBagla(() => GuvenceSec(paket));
                _guvenceKartlari.Add((p, kart, ucret, muaf, durum));
                tablo.Controls.Add(kart);
            }

            var muafiyetNotu = new LabelControl
            {
                Location = new Point(24, 544), Size = new Size(1000, 56), AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                Text = "<b>Muafiyet nedir?</b> Kaza ya da hasar durumunda sizin ödemeniz gereken en yüksek tutardır; gerisini sigorta karşılar. " +
                       Soluk("Lüks kategoride güvence ücreti ve muafiyet tutarı iki katıdır.")
            };
            muafiyetNotu.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            var ekBaslik = new LabelControl
            {
                Location = new Point(24, 604), Size = new Size(500, 30), AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true,
                Text = "<size=14><b>Ek Hizmetler</b></size>  " + Soluk("(isteğe bağlı, günlük ücretlidir)")
            };
            var ekAkis = new FlowLayoutPanel { Location = new Point(24, 640), Size = new Size(1000, 124), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            foreach (EkHizmet h in _guvenceServisi.EkHizmetleriListele())
            {
                var kart = new SecimKarti { Size = new Size(240, 116), Margin = new Padding(0, 0, 14, 12) };
                LabelControl Etiket(string metin, int y, Font font, Color renk, int yukseklik)
                {
                    var l = new LabelControl { Text = metin, Location = new Point(14, y), AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(212, yukseklik), AllowHtmlString = true, Anchor = SolSag };
                    l.Appearance.Font = font; l.Appearance.ForeColor = renk; l.Appearance.BackColor = Color.Transparent;
                    return l;
                }
                kart.Controls.Add(Etiket(h.Ad, 12, Tema.Baslik(11.5F), Tema.AcikYazi, 24));
                kart.Controls.Add(Etiket(h.Aciklama, 38, Tema.Yazi(9F), Tema.SolukYazi, 36));
                kart.Controls.Add(Etiket($"{Para(h.GunlukUcret)} / gün", 82, Tema.Baslik(10.5F), Tema.Altin, 24));
                var durum = new Rozet { Location = new Point(160, 82), Anchor = AnchorStyles.Top | AnchorStyles.Right };
                durum.Ayarla("Ekle", Color.FromArgb(70, 70, 76), Tema.AcikYazi);
                kart.Controls.Add(durum);
                durum.BringToFront();

                int id = h.Id;
                kart.TiklamaBagla(() => EkHizmetDegistir(id));
                _ekHizmetKartlari[id] = (kart, durum);
                ekAkis.Controls.Add(kart);
            }

            panel.Controls.Add(tablo);
            panel.Controls.Add(muafiyetNotu);
            panel.Controls.Add(ekBaslik);
            panel.Controls.Add(ekAkis);
            panel.Controls.Add(Baslik("Güvence ve Ekstralar", "Güvence paketinizi ve isteğe bağlı ek hizmetleri seçin."));

            // Genişlik pencereyle birlikte uzar (Anchor, kaydırmalı panelde güvenilir olmadığı için elle)
            panel.Resize += (s, e) =>
            {
                int w = Math.Max(Olcek.Px(560), panel.ClientSize.Width - Olcek.Px(48));
                tablo.Width = w; muafiyetNotu.Width = w; ekAkis.Width = w;
                if (IsHandleCreated) KartlariSutunlaraYay(ekAkis, 200);   // kurulum sırasındaki ilk boyutlarda değil, ekrandayken
                ekAkis.Height = ekAkis.GetPreferredSize(new Size(w, 0)).Height;   // kartlar alt satıra inerse alan da uzar
                panel.AutoScrollMinSize = new Size(0, ekAkis.Bottom - panel.AutoScrollPosition.Y + Olcek.Px(16));
            };
            return panel;
        }

        private void GuvenceSec(GuvencePaketi paket)
        {
            _guvence = paket;
            GuvenceKartlariniGuncelle();
            OzetiGuncelle();
        }

        private void EkHizmetDegistir(int id)
        {
            if (!_ekHizmetler.Add(id)) _ekHizmetler.Remove(id);
            EkHizmetKartlariniGuncelle();
            OzetiGuncelle();
        }

        private void EkHizmetKartlariniGuncelle()
        {
            foreach (var (id, (kart, durum)) in _ekHizmetKartlari)
            {
                bool secili = _ekHizmetler.Contains(id);
                kart.Secili = secili;
                durum.Ayarla(secili ? "Eklendi" : "Ekle", secili ? Tema.Altin : Color.FromArgb(70, 70, 76), secili ? Tema.AltinUstuYazi : Tema.AcikYazi);
            }
        }

        /// <summary>Güvence kartlarındaki ücret ve muafiyet seçilen aracın kategorisine göre yazılır (Lüks'te iki kat).</summary>
        private void GuvenceKartlariniGuncelle()
        {
            string? kategori = _arac?.Kategori.Ad;
            foreach (var (paket, kart, ucret, muaf, durum) in _guvenceKartlari)
            {
                decimal gunluk = paket.GunlukUcretHesapla(kategori);
                decimal muafiyet = paket.MuafiyetHesapla(kategori);
                ucret.Text = gunluk == 0 ? "Dahil" : $"{Para(gunluk)} <size=10>/ gün</size>";
                muaf.Text = muafiyet == 0 ? "Muafiyet yok" : $"Muafiyet: {Para(muafiyet)}";
                bool secili = _guvence?.Id == paket.Id;
                kart.Secili = secili;
                durum.Text = secili ? "Seçildi" : "Seçmek için tıklayın";
                durum.Appearance.ForeColor = secili ? Tema.Altin : Tema.SolukYazi;
            }
            EkHizmetKartlariniGuncelle();
        }

        // ================= Adım 4: Sürücü =================

        private SearchLookUpEdit _musteriSec = null!;
        private TextEdit _sAd = null!, _sTc = null!, _sTelefon = null!, _sEhliyet = null!;
        private DateEdit _sDogum = null!;
        private LabelControl _surucuBilgi = null!;
        private LayoutControlItem _musteriOgesi = null!, _yeniMusteriOgesi = null!;

        private Panel Adim4Olustur()
        {
            var panel = new Panel { Padding = new Padding(24, 12, 24, 0), AutoScroll = true };

            _musteriSec = new SearchLookUpEdit();
            _musteriSec.Properties.NullText = "Müşteri arayın...";
            _musteriSec.Properties.DisplayMember = "AdSoyad";
            _musteriSec.Properties.ValueMember = "Id";
            _musteriSec.Properties.PopupFormSize = new Size(Olcek.Px(480), Olcek.Px(300));
            _musteriSec.Properties.View.OptionsView.ShowAutoFilterRow = true;
            _musteriSec.Properties.View.Columns.AddVisible("AdSoyad", "Ad Soyad");
            _musteriSec.Properties.View.Columns.AddVisible("TCKimlikNo", "TC Kimlik No");
            _musteriSec.Properties.View.Columns.AddVisible("Telefon", "Telefon");
            _musteriSec.EditValueChanged += (s, e) =>
            {
                if (_yukleniyor) return;
                _hata.SetError(_musteriSec, "");
                _musteri = _musteriSec.EditValue is int id ? _musteriler.Getir(id) : null;
                SurucuAlanlariniDoldur();
            };

            var yeni = FormYardimci.Dugme("Yeni müşteri ekle", Simgeler.Ekle, YeniMusteriEkle);

            _sAd = new TextEdit(); _sAd.Properties.ReadOnly = true;
            _sTc = new TextEdit(); _sTc.Properties.ReadOnly = true;
            _sTelefon = new TextEdit(); _sTelefon.Properties.ReadOnly = true;
            _sEhliyet = new TextEdit(); _sEhliyet.Properties.ReadOnly = true;
            _sDogum = new DateEdit();
            _sDogum.Properties.MaxValue = DateTime.Today.AddYears(-18);
            _sDogum.Properties.NullText = "Doğum tarihinizi seçin";
            _sDogum.EditValueChanged += (s, e) => _hata.SetError(_sDogum, "");
            _surucuBilgi = new LabelControl { AllowHtmlString = true };

            var form = new LayoutControl { Dock = DockStyle.Left, Width = 660 };
            form.BeginUpdate();
            try
            {
                _musteriOgesi = form.AddItem("Müşteri", _musteriSec);
                _yeniMusteriOgesi = form.AddItem(" ", yeni);
                form.AddItem("Ad Soyad", _sAd);
                form.AddItem("TC Kimlik No", _sTc);
                form.AddItem("Telefon", _sTelefon);
                form.AddItem("Doğum tarihi", _sDogum);
                form.AddItem("Ehliyet tarihi", _sEhliyet);
                form.AddItem(" ", _surucuBilgi);
            }
            finally { form.EndUpdate(); }

            panel.Controls.Add(form);
            panel.Controls.Add(Baslik("Sürücü Bilgileri", "Aracı kullanacak kişi. Yaş ve ehliyet süresi, aracın kategorisine göre kontrol edilir."));
            return panel;
        }

        private void MusteriListesiniYukle()
        {
            _yukleniyor = true;
            try
            {
                object? secili = _musteriSec.EditValue;
                _musteriSec.Properties.DataSource = _musteriler.Listele();
                _musteriSec.EditValue = secili;
            }
            finally { _yukleniyor = false; }
        }

        private void YeniMusteriEkle()
        {
            using var form = new MusteriDuzenleForm();
            if (form.ShowDialog(this) != DialogResult.OK || form.Musteri == null) return;
            MusteriListesiniYukle();
            _musteriSec.EditValue = form.Musteri.Id;   // EditValueChanged müşteriyi yükler
        }

        private void SurucuAdiminiHazirla()
        {
            // Müşteri girişinde kendi bilgileri hazır gelir; yönetici müşteri seçer
            _musteriOgesi.Visibility = _yeniMusteriOgesi.Visibility = YoneticiMi ? LayoutVisibility.Always : LayoutVisibility.Never;
            if (YoneticiMi) MusteriListesiniYukle();
            else if (_oturum.MusteriId is int id) _musteri = _musteriler.Getir(id);
            SurucuAlanlariniDoldur();
        }

        private void SurucuAlanlariniDoldur()
        {
            _yukleniyor = true;
            try
            {
                _sAd.EditValue = _musteri?.AdSoyad;
                _sTc.EditValue = _musteri?.TCKimlikNo;
                _sTelefon.EditValue = _musteri?.Telefon;
                _sDogum.EditValue = _musteri?.DogumTarihi;
                _sDogum.Properties.ReadOnly = _musteri?.DogumTarihi != null;   // kayıtlıysa değiştirilemez; eksikse burada tamamlanır
                _sEhliyet.EditValue = _musteri?.EhliyetTarihi.ToString("dd.MM.yyyy");
                if (_musteri != null && _arac != null)
                {
                    DateTime alis = Tarih(_alisTarih);
                    string sart = "en az " + KiralamaKurallari.SurucuSartiGetir(_arac.Kategori.Ad).Metin;
                    _surucuBilgi.Text = Soluk($"Alış gününe göre: {(_musteri.YasHesapla(alis)?.ToString() ?? "?")} yaş, {_musteri.EhliyetYiliHesapla(alis)} yıllık ehliyet ({sart})");
                }
                else _surucuBilgi.Text = "";
            }
            finally { _yukleniyor = false; }
            OzetiGuncelle();
        }

        private bool Adim4Dogrula()
        {
            _hata.ClearErrors();
            if (_musteri == null)
            {
                _hata.SetError(YoneticiMi ? _musteriSec : _sAd, "Lütfen müşteriyi seçin.", ErrorType.Warning);
                return false;
            }

            try
            {
                // Eksik doğum tarihi burada tamamlanıp müşteri kaydına işlenir
                if (_musteri.DogumTarihi == null)
                {
                    if (_sDogum.EditValue is not DateTime dogum)
                    {
                        _hata.SetError(_sDogum, "Doğum tarihini girin.", ErrorType.Warning);
                        return false;
                    }
                    _musteri.DogumTarihi = dogum;   // property set bloğu geçersiz tarihi reddeder
                    _musteriler.Guncelle(_musteri);
                }

                KiralamaKurallari.SurucuKontrol(_musteri, _arac!.Kategori.Ad, Tarih(_alisTarih));
                SurucuAlanlariniDoldur();
                return true;
            }
            catch (ArgumentException ex)
            {
                _musteri.DogumTarihi = null;
                _hata.SetError(_sDogum, ex.Message, ErrorType.Warning);
            }
            catch (IsKuraliException ex)
            {
                // Ehliyet kuralı bozulduysa uyarı ehliyet alanının yanında, aksi halde doğum tarihinin yanında görünür
                _hata.SetError(ex.Message.Contains("ehliyet", StringComparison.OrdinalIgnoreCase) ? _sEhliyet : _sDogum, ex.Message, ErrorType.Warning);
            }
            return false;
        }
    }
}
