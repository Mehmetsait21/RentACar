using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using LayoutVisibility = DevExpress.XtraLayout.Utils.LayoutVisibility;
using RentACar.Business;
using RentACar.Business.FiyatHesaplama;
using RentACar.Business.Vitrin;
using RentACar.Entities;

namespace RentACar.UI
{
    // Sihirbazın 5. adımı (Özet ve Onay), başarı ekranı ve sıfırlama
    public partial class KiralamaSihirbaziForm
    {
        // ================= Adım 5: Özet ve Onay =================

        private LabelControl _onayOzeti = null!, _kodSonuc = null!;
        private TextEdit _kodEdit = null!;
        private CheckEdit _sartlar = null!;

        private Panel Adim5Olustur()
        {
            var panel = new Panel { Padding = new Padding(24, 12, 24, 0), AutoScroll = true };
            panel.AutoScrollMinSize = new Size(0, 620);

            _onayOzeti = new LabelControl { Location = new Point(24, 90), Size = new Size(640, 220), AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true };
            _onayOzeti.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            var kodBaslik = new LabelControl
            {
                Location = new Point(24, 322), Size = new Size(400, 24), AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true,
                Text = "<b>Kampanya kodu</b>  " + Soluk("(varsa)")
            };
            _kodEdit = new TextEdit { Location = new Point(24, 350), Width = 300 };
            _kodEdit.Properties.CharacterCasing = CharacterCasing.Upper;
            _kodEdit.Properties.NullValuePrompt = "Örn. HAFTAICI10";
            _kodEdit.Properties.NullValuePromptShowForEmptyValue = true;
            var uygula = FormYardimci.Dugme("Uygula", Simgeler.Baslat, KodUygula);
            uygula.Location = new Point(336, 348);
            uygula.Size = new Size(130, 30);
            _kodSonuc = new LabelControl { Location = new Point(24, 386), Size = new Size(640, 44), AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true };
            _kodSonuc.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            _sartlar = new CheckEdit { Location = new Point(24, 450), Width = 640, Text = "Kiralama şartlarını okudum ve kabul ediyorum" };
            _sartlar.CheckedChanged += (s, e) => _hata.SetError(_sartlar, "");
            var sartMetni = new LabelControl
            {
                Location = new Point(44, 480), Size = new Size(620, 100), AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true,
                Text = Soluk("• Araç, aldığınız yakıt seviyesinde ve kilometre kaydıyla teslim edilmelidir.<br>" +
                             "• Geç teslimde her gecikme günü günlük ücretin 1,5 katı tahsil edilir.<br>" +
                             "• Seçtiğiniz güvence paketindeki muafiyet tutarı hasar durumunda sizin payınızdır.<br>" +
                             "• Başlamış kiralamalar iptal edilemez.")
            };
            sartMetni.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            panel.Controls.Add(_onayOzeti);
            panel.Controls.Add(kodBaslik);
            panel.Controls.Add(_kodEdit);
            panel.Controls.Add(uygula);
            panel.Controls.Add(_kodSonuc);
            panel.Controls.Add(_sartlar);
            panel.Controls.Add(sartMetni);
            panel.Controls.Add(Baslik("Özet ve Onay", "Bilgileri kontrol edin, varsa kampanya kodunuzu uygulayın ve kiralamayı onaylayın."));
            return panel;
        }

        private void OnayAdiminiHazirla()
        {
            var (bas, bit) = TarihleriOku();
            string alis = SubeAdi(_alisSube), iade = _farkliSube.Checked ? SubeAdi(_iadeSube) : alis;
            string ekler = _ekHizmetler.Count == 0
                ? "Yok"
                : string.Join(", ", _guvenceServisi.EkHizmetleriListele().Where(h => _ekHizmetler.Contains(h.Id)).Select(h => h.Ad));
            string guvenceMetni = "—";
            if (_guvence != null)
            {
                decimal muafiyet = _guvence.MuafiyetHesapla(_arac?.Kategori.Ad);
                guvenceMetni = $"{_guvence.Ad} (muafiyet: {(muafiyet == 0 ? "yok" : Para(muafiyet))})";
            }

            _onayOzeti.Text =
                $"<size=11>" +
                $"{Soluk("Araç")}  <b>{_arac?.Marka} {_arac?.Model}</b>  {Soluk(_arac?.Plaka ?? "")}<br>" +
                $"{Soluk("Alış")}  <b>{bas:dd MMMM yyyy}, {SaatMetni(_alisSaat)}</b> — {alis}<br>" +
                $"{Soluk("İade")}  <b>{bit:dd MMMM yyyy}, {SaatMetni(_iadeSaat)}</b> — {iade}<br>" +
                $"{Soluk("Sürücü")}  <b>{_musteri?.AdSoyad}</b><br>" +
                $"{Soluk("Güvence")}  <b>{guvenceMetni}</b><br>" +
                $"{Soluk("Ek hizmetler")}  <b>{ekler}</b>" +
                $"</size>";
        }

        private void KodSonucunuYaz(string mesaj, bool basarili) =>
            _kodSonuc.Text = $"<color={ColorTranslator.ToHtml(basarili ? Tema.Basarili : Tema.Tehlike)}>{mesaj}</color>";

        /// <summary>Kodu iş katmanında denetler; geçerliyse fiyata yansır, değilse nedeni yazılır ve kod uygulanmaz.</summary>
        private void KodUygula()
        {
            string kod = _kodEdit.Text.Trim();
            if (kod.Length == 0)
            {
                if (_uygulananKod != null) { _uygulananKod = null; KodSonucunuYaz("Kampanya kodu kaldırıldı.", true); OzetiGuncelle(); }
                else KodSonucunuYaz("Lütfen bir kampanya kodu girin.", false);
                return;
            }

            try
            {
                var (bas, bit) = TarihleriOku();
                FiyatDokumu dokum = _kiralama.FiyatDokumuHesapla(_arac!.Id, bas, bit, _guvence?.Id, _ekHizmetler, kod);
                _uygulananKod = kod.ToUpperInvariant();
                string etki = dokum.KampanyaIndirimi > 0 ? $"{Para(dokum.KampanyaIndirimi)} indirim uygulandı" : "navigasyon ücretsiz";
                KodSonucunuYaz($"{_uygulananKod} geçerli: {etki}.", true);
            }
            catch (IsKuraliException ex)
            {
                _uygulananKod = null;   // geçersiz kod fiyata yansımaz; nedeni kullanıcıya gösterilir
                KodSonucunuYaz(ex.Message, false);
            }
            OzetiGuncelle();
        }

        private bool Adim5Dogrula()
        {
            _hata.ClearErrors();
            if (_sartlar.Checked) return true;
            _hata.SetError(_sartlar, "Devam etmek için kiralama şartlarını kabul edin.", ErrorType.Warning);
            return false;
        }

        // ================= Onay ve başarı ekranı =================

        private LabelControl _basariBaslik = null!, _basariOzet = null!;
        private SimpleButton _basariGit = null!;

        private Panel BasariOlustur()
        {
            var panel = new Panel { Padding = new Padding(24) };

            var icon = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 130 };
            if (Simgeler.Al(Simgeler.Baslat) is { } svg)
            {
                icon.ImageOptions.SvgImage = Simgeler.Boya(svg, Tema.Basarili);
                icon.ImageOptions.SvgImageSize = new Size(104, 104);
                icon.ImageOptions.Alignment = ContentAlignment.TopCenter;
            }
            _basariBaslik = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 120, AllowHtmlString = true };
            _basariBaslik.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            _basariOzet = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 110, AllowHtmlString = true };
            _basariOzet.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            _basariOzet.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            _basariGit = FormYardimci.Dugme("Rezervasyonlarım'a git", Simgeler.Kiralama,
                () => SayfaIstendi?.Invoke(YoneticiMi ? MenuOgesi.Kiralamalar : MenuOgesi.Rezervasyonlarim));
            FormYardimci.DugmeyiOneCikar(_basariGit);
            var yeni = FormYardimci.Dugme("Yeni Kiralama", Simgeler.Ekle, Sifirla);

            var dugmeler = new TableLayoutPanel { Dock = DockStyle.Top, Height = 54, ColumnCount = 4, Padding = new Padding(0, 6, 0, 6) };
            dugmeler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            dugmeler.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
            dugmeler.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
            dugmeler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            _basariGit.Dock = DockStyle.Fill; _basariGit.Margin = new Padding(0, 0, 10, 0);
            yeni.Dock = DockStyle.Fill;
            dugmeler.Controls.Add(_basariGit, 1, 0);
            dugmeler.Controls.Add(yeni, 2, 0);

            // Üstten alta: simge, başlık+numara, özet, düğmeler (Dock.Top: son eklenen en üstte)
            panel.Controls.Add(dugmeler);
            panel.Controls.Add(_basariOzet);
            panel.Controls.Add(_basariBaslik);
            panel.Controls.Add(icon);
            return panel;
        }

        private void KiralamayiOnayla()
        {
            var (bas, bit) = TarihleriOku();
            string? alisSubesi = _alisSube.EditValue as string;
            var istek = new KiralamaIstegi
            {
                MusteriId = _musteri!.Id,
                AracId = _arac!.Id,
                Baslangic = bas.Date,
                Bitis = bit.Date,
                GuvencePaketiId = _guvence?.Id,
                EkHizmetIdleri = _ekHizmetler.ToList(),
                KampanyaKodu = _uygulananKod,
                AlisSubesi = alisSubesi,
                IadeSubesi = _farkliSube.Checked ? _iadeSube.EditValue as string : alisSubesi
            };

            Kiralama kiralama;
            try
            {
                kiralama = _kiralama.KiralamaBaslat(istek);   // tüm iş kuralları (poliçe, çakışma, sürücü, kampanya) burada tekrar denetlenir
            }
            catch (IsKuraliException ex)
            {
                FormYardimci.UyariGoster(ex.Message);
                return;
            }

            FormBildirici.KiralamaDegistiBildir();   // diğer sayfalardaki listeler yenilensin

            _basariBaslik.Text = "<size=22><b>Kiralamanız onaylandı</b></size><br><br>" +
                                 $"<size=11>{Soluk("Rezervasyon numaranız")}</size><br>" +
                                 $"<size=20><b><color={ColorTranslator.ToHtml(Tema.Altin)}>{kiralama.RezervasyonNo}</color></b></size>";
            _basariOzet.Text = $"<size=11><b>{_arac.Marka} {_arac.Model}</b> — {bas:dd MMM yyyy} → {bit:dd MMM yyyy}<br>" +
                               $"{Soluk(_musteri.AdSoyad)}<br><br>" +
                               $"Toplam: <b>{Para(kiralama.ToplamUcret)}</b></size>";
            _basariGit.Text = YoneticiMi ? "Kiralamalar'a git" : "Rezervasyonlarım'a git";
            AdimaGit(BasariAdimi);
        }

        // ================= Sıfırlama =================

        private void AdimlariSifirla()
        {
            _yukleniyor = true;
            try
            {
                _hata.ClearErrors();
                _alisTarih.EditValue = DateTime.Today;
                _iadeTarih.Properties.MinValue = DateTime.Today;
                _iadeTarih.EditValue = DateTime.Today.AddDays(3);
                _alisSaat.EditValue = _iadeSaat.EditValue = new DateTime(2000, 1, 1, 10, 0, 0);
                var subeler = _alisSube.Properties.DataSource as List<Sube>;
                _alisSube.EditValue = subeler?.FirstOrDefault()?.Id;
                _iadeSube.EditValue = null;
                _farkliSube.Checked = false;
                _iadeSubeOgesi.Visibility = LayoutVisibility.Never;

                _seciliKategori = "";
                if (_kategoriDugmeleri.TryGetValue("", out var tumu)) tumu.Checked = true;
                _siralama.SelectedIndex = 0;
                _aracAkisi.Controls.Clear();
                _aracKartlari.Clear();
                _aracUyari.Text = "";

                // Varsayılan güvence: "Önerilen" olan Standart paket
                _guvence = _guvenceKartlari.Select(k => k.Paket).FirstOrDefault(p => p.Ad.Contains("Standart", StringComparison.OrdinalIgnoreCase))
                           ?? _guvenceKartlari.Select(k => k.Paket).FirstOrDefault();

                _musteriSec.EditValue = null;
                _kodEdit.Text = "";
                _kodSonuc.Text = "";
                _sartlar.Checked = false;
            }
            finally { _yukleniyor = false; }
            Adim1Degisti(_alisTarih);
        }
    }
}
