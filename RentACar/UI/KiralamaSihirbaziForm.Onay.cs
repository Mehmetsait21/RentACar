using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using LayoutVisibility = DevExpress.XtraLayout.Utils.LayoutVisibility;
using RentACar.Business;
using RentACar.Business.FiyatHesaplama;
using RentACar.Business.Odemeler;
using RentACar.Business.Vitrin;
using RentACar.Entities;

namespace RentACar.UI
{
    // Sihirbazın 5. adımı (Özet ve Onay), başarı ekranı ve sıfırlama
    public partial class KiralamaSihirbaziForm
    {
        // ================= Adım 5: Özet ve Onay =================

        private LabelControl _kodSonuc = null!;
        private TextEdit _kodEdit = null!;
        private CheckEdit _sartlar = null!;
        private TableLayoutPanel _onayKarti = null!;
        private SecimKarti _subedeOdeKarti = null!, _kartlaOdeKarti = null!;
        private bool _kartlaOde;   // false: teslimde şubede ödenecek (varsayılan)

        private Panel Adim5Olustur()
        {
            var panel = new Panel { Padding = new Padding(24, 12, 24, 12), AutoScroll = true };

            // Özet kartı: bölümler (Araç / Tarih ve Şube / Sürücü / Güvence / Ek Hizmetler) OnayAdiminiHazirla'da doldurulur
            _onayKarti = new TableLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1, Padding = new Padding(16, 8, 16, 8), BackColor = Tema.PanelZemin
            };
            _onayKarti.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // Kampanya kodu satırı
            var kodBolumu = new Panel { Dock = DockStyle.Top, Height = 112 };
            var kodBaslik = new LabelControl
            {
                Location = new Point(0, 12), Size = new Size(400, 24), AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true,
                Text = "<b>Kampanya kodu</b>  " + Soluk("(varsa)")
            };
            _kodEdit = new TextEdit { Location = new Point(0, 40), Width = 300 };
            _kodEdit.Properties.CharacterCasing = CharacterCasing.Upper;
            _kodEdit.Properties.NullValuePrompt = "Örn. HAFTAICI10";
            _kodEdit.Properties.NullValuePromptShowForEmptyValue = true;
            var uygula = new SimpleButton { Text = "Uygula", Location = new Point(312, 38), Size = new Size(110, 30) };   // simgesiz: yeşil onay simgesi yanıltıcı olurdu
            uygula.Click += (s, e) => KodUygula();
            _kodSonuc = new LabelControl { Location = new Point(0, 74), Size = new Size(640, 32), AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true };
            _kodSonuc.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            kodBolumu.Controls.AddRange(new Control[] { kodBaslik, _kodEdit, uygula, _kodSonuc });

            Panel odemeBolumu = OdemeBolumuOlustur();

            _sartlar = new CheckEdit { Dock = DockStyle.Top, Text = "Kiralama şartlarını okudum ve kabul ediyorum" };
            _sartlar.CheckedChanged += (s, e) => { _hata.SetError(_sartlar, ""); OnayDugmesiniGuncelle(); };
            var sartMetni = new LabelControl
            {
                Dock = DockStyle.Top, Height = 100, AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true, Padding = new Padding(20, 4, 0, 0),
                Text = Soluk(string.Join("<br>", KiralamaSartlari.Ozet.Select(m => "• " + m)))   // aynı şartlar PDF sözleşmede de yazar
            };
            sartMetni.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            // Dock.Top: son eklenen en üstte; üstten alta: başlık, kart, kod, ödeme, şartlar
            panel.Controls.Add(sartMetni);
            panel.Controls.Add(_sartlar);
            panel.Controls.Add(odemeBolumu);
            panel.Controls.Add(kodBolumu);
            panel.Controls.Add(_onayKarti);
            panel.Controls.Add(Baslik("Özet ve Onay", "Bilgileri kontrol edin, varsa kampanya kodunuzu uygulayın ve kiralamayı onaylayın."));
            return panel;
        }

        /// <summary>Ödeme seçimi: yan yana iki kart, "Teslimde şubede öde" ve "Şimdi kartla öde".</summary>
        private Panel OdemeBolumuOlustur()
        {
            var bolum = new TableLayoutPanel { Dock = DockStyle.Top, Height = 134, ColumnCount = 2, RowCount = 2, Padding = new Padding(0, 0, 0, 12) };
            bolum.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            bolum.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            bolum.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            bolum.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var baslik = new LabelControl { Text = "<b>Ödeme</b>", AllowHtmlString = true, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, Margin = Padding.Empty };
            bolum.Controls.Add(baslik, 0, 0);
            bolum.SetColumnSpan(baslik, 2);

            _subedeOdeKarti = OdemeKarti("Teslimde şubede öde", "Ödemeyi aracı teslim alırken şubede yaparsınız.", false);
            _subedeOdeKarti.Margin = new Padding(0, 0, 8, 0);
            _kartlaOdeKarti = OdemeKarti("Şimdi kartla öde", "Demo: gerçek ödeme alınmaz. Ödenen kiralama iptal edilemez.", true);
            _kartlaOdeKarti.Margin = new Padding(8, 0, 0, 0);
            bolum.Controls.Add(_subedeOdeKarti, 0, 1);
            bolum.Controls.Add(_kartlaOdeKarti, 1, 1);
            return bolum;
        }

        private SecimKarti OdemeKarti(string baslik, string aciklama, bool kartla)
        {
            var kart = new SecimKarti { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 8) };
            var ad = new LabelControl { Text = baslik, Dock = DockStyle.Top, Height = 26, AutoSizeMode = LabelAutoSizeMode.None };
            ad.Appearance.Font = Tema.Baslik(11.5F);
            ad.Appearance.BackColor = Color.Transparent;
            var not = new LabelControl { Text = aciklama, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            not.Appearance.ForeColor = Tema.SolukYazi;
            not.Appearance.BackColor = Color.Transparent;
            not.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            not.Appearance.TextOptions.VAlignment = VertAlignment.Top;
            kart.Controls.Add(not);
            kart.Controls.Add(ad);
            kart.TiklamaBagla(() => OdemeSec(kartla));
            return kart;
        }

        private void OdemeSec(bool kartla)
        {
            _kartlaOde = kartla;
            _kartlaOdeKarti.Secili = kartla;
            _subedeOdeKarti.Secili = !kartla;
            OnayDugmesiniGuncelle();
        }

        /// <summary>"Kiralamayı Onayla" düğmesi, şartlar kutusu işaretlenmeden pasif kalır.</summary>
        private void OnayDugmesiniGuncelle()
        {
            if (_devamDugme == null || _sartlar == null) return;
            bool sonAdim = _adim == AdimSayisi - 1;
            _devamDugme.Enabled = !sonAdim || _sartlar.Checked;
            _devamDugme.Text = !sonAdim ? "Devam" : _kartlaOde ? "Kartla Öde ve Onayla" : "Kiralamayı Onayla";
            // Ara adımlarda sağ ok, son adımda onay işareti
            if (Simgeler.Al(sonAdim ? Simgeler.Baslat : Simgeler.Ileri) is { } simge)
                _devamDugme.ImageOptions.SvgImage = Simgeler.Boya(simge, Tema.AltinUstuYazi);
        }

        private void OnayAdiminiHazirla()
        {
            var (bas, bit) = TarihleriOku();
            string alis = SubeAdi(_alisSube), iade = _farkliSube.Checked ? SubeAdi(_iadeSube) : alis;
            var ekler = _guvenceServisi.EkHizmetleriListele().Where(h => _ekHizmetler.Contains(h.Id)).Select(h => h.Ad).ToList();

            _onayKarti.SuspendLayout();
            foreach (Control c in _onayKarti.Controls.Cast<Control>().ToList()) { _onayKarti.Controls.Remove(c); c.Dispose(); }

            OnayBolumuEkle("Araç", 1, new[]
            {
                ("Araç", $"{_arac?.Marka} {_arac?.Model}"),
                ("Plaka", _arac?.Plaka ?? "—"),
                ("Kategori", _arac?.Kategori.Ad ?? "—")
            }, ilk: true);
            OnayBolumuEkle("Tarih ve Şube", 0, new[]
            {
                ("Alış", $"{bas:dd MMMM yyyy}"),
                ("İade", $"{bit:dd MMMM yyyy}"),
                ("Alış şubesi", alis),
                ("İade şubesi", iade),
                ("Not", TeslimNotu)
            });
            OnayBolumuEkle("Sürücü", 3, new[] { ("Ad soyad", _musteri?.AdSoyad ?? "—") });
            string guvenceMetni = "—", muafiyetMetni = "—";
            if (_guvence != null)
            {
                decimal muafiyet = _guvence.MuafiyetHesapla(_arac?.Kategori.Ad);
                guvenceMetni = _guvence.Ad;
                muafiyetMetni = muafiyet == 0 ? "Yok" : Para(muafiyet);
            }
            OnayBolumuEkle("Güvence", 2, new[] { ("Paket", guvenceMetni), ("Muafiyet", muafiyetMetni) });
            OnayBolumuEkle("Ek Hizmetler", 2, new[] { ("Seçilenler", ekler.Count == 0 ? "Yok" : string.Join(", ", ekler)) });
            _onayKarti.ResumeLayout(true);
        }

        /// <summary>Kartta bir bölüm ekler: başlık + "Düzenle" bağlantısı (verilen adıma götürür) ve hizalı etiket/değer satırları.</summary>
        private void OnayBolumuEkle(string baslik, int duzenlenecekAdim, (string Etiket, string Deger)[] satirlar, bool ilk = false)
        {
            if (!ilk) _onayKarti.Controls.Add(Olcek.Buyut(new SeparatorControl { Dock = DockStyle.Fill, Height = 12 }));

            var bolum = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 2, Margin = Padding.Empty };
            bolum.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));   // etiket sütunu sabit: değerler hizalı durur
            bolum.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            var ad = new LabelControl { Text = baslik.ToUpper(Tr), Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(0, 4, 0, 4) };
            ad.Appearance.ForeColor = Tema.Altin;
            ad.Appearance.Font = Tema.Baslik(9.5F);
            var duzenle = new LabelControl
            {
                Text = "<href=duzenle>Düzenle</href>", AllowHtmlString = true, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.Vertical,
                Padding = new Padding(0, 4, 0, 4), Cursor = Cursors.Hand
            };
            duzenle.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
            duzenle.HyperlinkClick += (s, e) => AdimaGit(duzenlenecekAdim);
            bolum.Controls.Add(ad);
            bolum.Controls.Add(duzenle);

            foreach (var (etiket, deger) in satirlar)
            {
                var e = new LabelControl { Text = etiket, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(0, 2, 8, 2) };
                e.Appearance.ForeColor = Tema.SolukYazi;
                var d = new LabelControl { Text = deger, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(0, 2, 0, 2) };
                d.Appearance.Font = Tema.Yazi(10F, FontStyle.Bold);
                d.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
                bolum.Controls.Add(e);
                bolum.Controls.Add(d);
            }
            _onayKarti.Controls.Add(Olcek.Buyut(bolum));
        }

        private void KodSonucunuYaz(string mesaj, bool basarili) =>
            _kodSonuc.Text = basarili
                ? $"<color={ColorTranslator.ToHtml(Tema.Basarili)}><b>✓ {mesaj}</b></color>"   // yalnızca geçerli kodda yeşil onay
                : $"<color={ColorTranslator.ToHtml(Tema.Tehlike)}>{mesaj}</color>";            // geçersizde yalnızca kırmızı mesaj

        /// <summary>Kodu iş katmanında denetler; geçerliyse fiyata yansır, değilse nedeni yazılır ve kod uygulanmaz.</summary>
        private void KodUygula()
        {
            string kod = _kodEdit.Text.Trim();
            if (kod.Length == 0)
            {
                if (_uygulananKod != null) { _uygulananKod = null; _kodSonuc.Text = Soluk("Kampanya kodu kaldırıldı."); OzetiGuncelle(); }
                else KodSonucunuYaz("Lütfen bir kampanya kodu girin.", false);
                return;
            }

            try
            {
                var (bas, bit) = TarihleriOku();
                FiyatDokumu dokum = _kiralama.FiyatDokumuHesapla(_arac!.Id, bas, bit, _guvence?.Id, _ekHizmetler, kod);
                _uygulananKod = kod.ToUpperInvariant();
                string etki;
                if (dokum.KampanyaIndirimi > 0)
                {
                    decimal oran = dokum.KiraAraToplami + dokum.KampanyaIndirimi is var taban and > 0 ? dokum.KampanyaIndirimi / taban * 100 : 0;
                    etki = $"%{Math.Round(oran):0} indirim uygulandı ({Para(dokum.KampanyaIndirimi)})";
                }
                else etki = "Navigasyon ücretsiz uygulandı";
                KodSonucunuYaz(etki, true);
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
        private int _sonKiralamaId;   // başarı ekranındaki "PDF Sözleşme" düğmesi için

        private Panel BasariOlustur()
        {
            var panel = new Panel { Padding = new Padding(24), AutoScroll = true };

            var icon = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 130 };
            if (Simgeler.Al(Simgeler.Baslat) is { } svg)
            {
                icon.ImageOptions.SvgImage = Simgeler.Boya(svg, Tema.Basarili);
                icon.ImageOptions.SvgImageSize = new Size(104, 104);
                icon.ImageOptions.Alignment = ContentAlignment.TopCenter;
            }
            _basariBaslik = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 120, AllowHtmlString = true };
            _basariBaslik.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            _basariBaslik.Appearance.TextOptions.WordWrap = WordWrap.Wrap;   // olmazsa <br> satır atlatmaz
            _basariOzet = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 110, AllowHtmlString = true };
            _basariOzet.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            _basariOzet.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            _basariGit = FormYardimci.Dugme("Rezervasyonlarım'a git", Simgeler.Kiralama,
                () => SayfaIstendi?.Invoke(YoneticiMi ? MenuOgesi.Kiralamalar : MenuOgesi.Rezervasyonlarim));
            FormYardimci.DugmeyiOneCikar(_basariGit);
            var yeni = FormYardimci.Dugme("Yeni Kiralama", Simgeler.Ekle, Sifirla);
            var sozlesme = FormYardimci.Dugme("PDF Sözleşme", Simgeler.Pdf, () => SozlesmeOnizlemeForm.Ac(this, _sonKiralamaId));

            var dugmeler = new TableLayoutPanel { Dock = DockStyle.Top, Height = 54, ColumnCount = 5, Padding = new Padding(0, 6, 0, 6) };
            dugmeler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            dugmeler.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
            dugmeler.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
            dugmeler.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
            dugmeler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            _basariGit.Dock = DockStyle.Fill; _basariGit.Margin = new Padding(0, 0, 10, 0);
            sozlesme.Dock = DockStyle.Fill; sozlesme.Margin = new Padding(0, 0, 10, 0);
            yeni.Dock = DockStyle.Fill; yeni.Margin = Padding.Empty;
            dugmeler.Controls.Add(_basariGit, 1, 0);
            dugmeler.Controls.Add(sozlesme, 2, 0);
            dugmeler.Controls.Add(yeni, 3, 0);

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

            Kiralama? kiralama = null;
            // Tüm iş kuralları (poliçe, çakışma, sürücü, kampanya) serviste tekrar denetlenir; ödeme varsa aynı transaction'da kaydedilir
            void Kaydet(IOdemeYontemi? odeme) => kiralama = _kiralama.KiralamaBaslat(istek, odeme);
            try
            {
                if (_kartlaOde)
                {
                    FiyatDokumu dokum = _kiralama.FiyatDokumuHesapla(istek.AracId, istek.Baslangic, istek.Bitis,
                        istek.GuvencePaketiId, istek.EkHizmetIdleri, istek.KampanyaKodu);
                    using var kartEkrani = new KartOdemeForm(dokum.Toplam, Kaydet);   // Kaydet, kart ekranı içinden çalışır; ret gelirse pencere açık kalır
                    kartEkrani.ShowDialog(this);
                }
                else Kaydet(null);
            }
            catch (IsKuraliException ex)
            {
                FormYardimci.UyariGoster(ex.Message);
                return;
            }
            if (kiralama == null) return;   // kart ekranından vazgeçildi: hiçbir kayıt oluşmadı, son adımda kalınır

            _sonKiralamaId = kiralama.Id;
            FormBildirici.KiralamaDegistiBildir();   // diğer sayfalardaki listeler yenilensin

            _basariBaslik.Text = "<size=22><b>Kiralamanız onaylandı</b></size><br><br>" +
                                 $"<size=11>{Soluk("Rezervasyon numaranız")}</size><br>" +
                                 $"<size=20><b><color={ColorTranslator.ToHtml(Tema.Altin)}>{kiralama.RezervasyonNo}</color></b></size>";
            _basariOzet.Text = $"<size=11><b>{_arac.Marka} {_arac.Model}</b> — {bas:dd MMM yyyy} → {bit:dd MMM yyyy}<br>" +
                               $"{Soluk(_musteri.AdSoyad)}<br><br>" +
                               $"Toplam: <b>{Para(kiralama.ToplamUcret)}</b>   " +
                               (kiralama.KalanBorc == 0
                                   ? $"<color={ColorTranslator.ToHtml(Tema.Basarili)}><b>Kartla ödendi (demo)</b></color>"
                                   : Soluk("Teslimde şubede ödenecek")) + "</size>";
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
                OdemeSec(false);
            }
            finally { _yukleniyor = false; }
            Adim1Degisti(_alisTarih);
        }
    }
}
