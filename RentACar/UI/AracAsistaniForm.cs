using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using RentACar.Business;
using RentACar.Business.Oneri;

namespace RentACar.UI
{
    /// <summary>
    /// "TAYŞİ Asistan": sohbet biçiminde araç önerisi. Müşteri, misafir ve yönetici aynı ekranı kullanır.
    /// Form hangi motorun (Gemini / kural tabanlı) çalıştığını bilmez; yalnızca AracAsistanServisi ile konuşur.
    /// Bu dosya: iskelet, üst başlık, kiralama çubuğu, mesaj kutusu ve gönderme akışı.
    /// Sohbet akışı: AracAsistaniForm.Sohbet.cs, öneri kartları ve karşılaştırma: AracAsistaniForm.Kartlar.cs.
    /// </summary>
    public partial class AracAsistaniForm : XtraForm, ISayfa
    {
        private const int EnFazlaMesaj = OneriServisiSecici.EnFazlaMetinUzunlugu;

        private static readonly string[] HazirIstekler =
        {
            "4 kişilik aile tatili, bol bagaj", "Şehir içi ekonomik", "İş toplantısı için lüks",
            "Karlı yolda güvenli SUV", "En uygun fiyatlı otomatik"
        };

        private readonly AracAsistanServisi _servis = new();

        // Sohbet geçmişi yalnızca bellekte tutulur; hiçbir yere kaydedilmez, form kapanınca gider
        private readonly List<SohbetMesaji> _gecmis = new();

        private CancellationTokenSource? _iptal;
        private bool _kullaniciDurdurdu;
        private bool _bekliyor;

        // Arayüz parçaları
        private Rozet _motorRozeti = null!;
        private DateEdit _baslangicEdit = null!, _bitisEdit = null!;
        private LabelControl _gunEtiketi = null!;
        private MemoEdit _mesajEdit = null!;
        private SimpleButton _gonderDugme = null!, _durdurDugme = null!;
        private bool _tarihElleDegisti;

        /// <summary>"Kirala": araç, tarihler ve önerilen güvence / ek hizmetler hazır olarak sihirbazı açar.</summary>
        public event Action<int, DateTime, DateTime, int?, IReadOnlyList<int>>? KiralaIstendi;

        /// <summary>"Detay": aracın detay sayfasını açar.</summary>
        public event Action<int>? DetayIstendi;

        /// <summary>Ana sayfa / sihirbazdan gelen son tarihler (varsa asistan açılınca hazır gelir).</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Func<(DateTime Baslangic, DateTime Bitis)?>? TarihKaynagi { get; set; }

        public AracAsistaniForm()
        {
            Text = "Araç Asistanı";
            Size = new Size(1100, 760);

            ArayuzuOlustur();
            Olcek.Uygula(this);
            FormClosed += (s, e) => { _iptal?.Cancel(); _dusunmeZamani?.Dispose(); };
            Karsila();
        }

        // Asistan sayfası her gösterildiğinde, kullanıcı tarihleri elle değiştirmediyse dışarıdaki tarihler alınır
        public void SayfaGosterildi()
        {
            if (_tarihElleDegisti || TarihKaynagi?.Invoke() is not { } t) return;
            TarihleriAyarla(t.Baslangic, t.Bitis);
        }

        /// <summary>Tarihleri dışarıdan (ana sayfa, sihirbaz) ayarlar.</summary>
        public void TarihleriAyarla(DateTime baslangic, DateTime bitis)
        {
            DateTime bas = baslangic.Date < DateTime.Today ? DateTime.Today : baslangic.Date;
            DateTime bit = bitis.Date < bas ? bas : bitis.Date;
            _tarihYukleniyor = true;
            try
            {
                _baslangicEdit.DateTime = bas;
                _bitisEdit.Properties.MinValue = bas;
                _bitisEdit.DateTime = bit;
            }
            finally { _tarihYukleniyor = false; }
            GunuYaz();
        }

        private bool _tarihYukleniyor;

        // ---------------------------------------------------------------- Arayüz

        private void ArayuzuOlustur()
        {
            // Dock sırası: önce Fill, sonra alttakiler, en son üsttekiler eklenir
            Controls.Add(SohbetAlaniOlustur());
            Controls.Add(KarsilastirmaPaneliOlustur());
            Controls.Add(MesajKutusuOlustur());
            Controls.Add(KiralamaCubuguOlustur());
            Controls.Add(BaslikOlustur());
        }

        private Control BaslikOlustur()
        {
            var panel = new Panel { Dock = DockStyle.Top, Height = 104, Padding = new Padding(24, 12, 24, 0) };

            // Sol: başlık, açıklama, gizlilik notu (ayrı satırlar)
            var sol = new Panel { Dock = DockStyle.Fill };
            var not = new LabelControl { Dock = DockStyle.Top, Height = 22, AutoSizeMode = LabelAutoSizeMode.None, Text = "Kişisel bilgileriniz yapay zekâya gönderilmez." };
            not.Appearance.ForeColor = Tema.SolukYazi;
            not.Appearance.Font = Tema.Yazi(8.5F);
            var aciklama = new LabelControl { Dock = DockStyle.Top, Height = 26, AutoSizeMode = LabelAutoSizeMode.None, Text = "İhtiyacınızı yazın; tarihlerinizde müsait olan en uygun araçları önereyim." };
            aciklama.Appearance.ForeColor = Tema.SolukYazi;
            aciklama.Appearance.Font = Tema.Yazi(10.5F);
            var baslik = new LabelControl { Dock = DockStyle.Top, Height = 40, AutoSizeMode = LabelAutoSizeMode.None, Text = "TAYŞİ Asistan" };
            baslik.Appearance.Font = Tema.Baslik(20F);
            baslik.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            sol.Controls.Add(not);
            sol.Controls.Add(aciklama);
            sol.Controls.Add(baslik);

            // Sağ: motor rozeti ve "Sohbeti Temizle"
            // Akış paneli: rozet yazısı uzayınca panel de genişler, düğmeyle asla üst üste binmez
            var sag = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false, Padding = new Padding(12, 8, 0, 0) };
            _motorRozeti = new Rozet { Anchor = AnchorStyles.None, Margin = new Padding(0, 0, 12, 0) };
            MotorRozetiniYaz(GeminiHazirMi());
            var temizle = FormYardimci.Dugme("Sohbeti Temizle", Simgeler.Temizle, SohbetiTemizle);
            temizle.Size = new Size(170, 34);
            temizle.Margin = new Padding(0);
            sag.Controls.Add(_motorRozeti);
            sag.Controls.Add(temizle);

            panel.Controls.Add(sol);
            panel.Controls.Add(sag);
            return panel;
        }

        private static bool GeminiHazirMi() =>
            !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GEMINI_API_KEY"));

        private void MotorRozetiniYaz(bool gemini)
        {
            if (gemini) _motorRozeti.Ayarla("✨ Gemini", Tema.Altin, Tema.AltinUstuYazi);
            else _motorRozeti.Ayarla("Kural tabanlı – çevrimdışı", Color.FromArgb(70, 70, 76), Tema.AcikYazi);
        }

        // Kompakt kiralama çubuğu: alış / iade tarihi ve gün sayısı
        private Control KiralamaCubuguOlustur()
        {
            var panel = new Panel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(24, 6, 24, 6) };

            _baslangicEdit = TarihEditoru(DateTime.Today);
            _bitisEdit = TarihEditoru(DateTime.Today.AddDays(3));
            _baslangicEdit.EditValueChanged += (s, e) =>
            {
                if (_tarihYukleniyor) return;
                _tarihElleDegisti = true;
                _bitisEdit.Properties.MinValue = _baslangicEdit.DateTime;
                if (_bitisEdit.DateTime < _baslangicEdit.DateTime) _bitisEdit.DateTime = _baslangicEdit.DateTime;
                GunuYaz();
            };
            _bitisEdit.EditValueChanged += (s, e) => { if (_tarihYukleniyor) return; _tarihElleDegisti = true; GunuYaz(); };
            _gunEtiketi = new LabelControl { AllowHtmlString = true, AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(160, 28) };
            _gunEtiketi.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            var etiket1 = Etiket("Alış");
            var etiket2 = Etiket("İade");
            etiket1.Location = new Point(24, 14);
            _baslangicEdit.Location = new Point(66, 10); _baslangicEdit.Width = 150;
            etiket2.Location = new Point(240, 14);
            _bitisEdit.Location = new Point(282, 10); _bitisEdit.Width = 150;
            _gunEtiketi.Location = new Point(452, 12);
            panel.Controls.AddRange(new Control[] { etiket1, _baslangicEdit, etiket2, _bitisEdit, _gunEtiketi });
            GunuYaz();
            return panel;
        }

        private static LabelControl Etiket(string metin)
        {
            var l = new LabelControl { Text = metin, AutoSizeMode = LabelAutoSizeMode.Horizontal };
            l.Appearance.ForeColor = Tema.SolukYazi;
            return l;
        }

        private static DateEdit TarihEditoru(DateTime varsayilan)
        {
            var edit = new DateEdit { DateTime = varsayilan };
            edit.Properties.MinValue = DateTime.Today;   // geçmiş tarih seçilemez
            edit.Properties.MaxValue = DateTime.Today.AddYears(2);
            edit.Properties.Mask.EditMask = "dd.MM.yyyy";
            edit.Properties.Mask.UseMaskAsDisplayFormat = true;
            return edit;
        }

        private void GunuYaz()
        {
            int gun = KiralamaServisi.GunSayisi(_baslangicEdit.DateTime.Date, _bitisEdit.DateTime.Date);
            _gunEtiketi.Text = $"<b>{gun} günlük</b> kiralama";
        }

        // Alt: mesaj kutusu + Gönder (beklerken Durdur)
        private Control MesajKutusuOlustur()
        {
            Control kutu = MesajKutusunuKur();
            int solBosluk = kutu.Padding.Left;
            // Çok geniş ekranda mesaj kutusu en fazla 1400 px olur
            kutu.Resize += (s, e) => kutu.Padding = new Padding(kutu.Padding.Left, kutu.Padding.Top,
                Math.Max(Olcek.Px(solBosluk), kutu.Width - kutu.Padding.Left - Olcek.Px(1400)), kutu.Padding.Bottom);
            return kutu;
        }

        private Control MesajKutusunuKur()
        {
            var panel = new Panel { Dock = DockStyle.Bottom, Height = 104, Padding = new Padding(24, 8, 24, 10) };

            var ipucu = new LabelControl { Dock = DockStyle.Bottom, Height = 18, AutoSizeMode = LabelAutoSizeMode.None, Text = "Enter: gönder   ·   Shift+Enter: yeni satır" };
            ipucu.Appearance.ForeColor = Tema.SolukYazi;
            ipucu.Appearance.Font = Tema.Yazi(8F);

            _mesajEdit = new MemoEdit { Dock = DockStyle.Fill };
            _mesajEdit.Properties.MaxLength = EnFazlaMesaj;
            _mesajEdit.Properties.ScrollBars = System.Windows.Forms.ScrollBars.None;
            _mesajEdit.Properties.NullValuePrompt = "Nasıl bir araç arıyorsunuz? Örn. 4 kişiyiz, 3 valiz, otomatik vites, bütçemiz 10.000 ₺";
            _mesajEdit.Properties.NullValuePromptShowForEmptyValue = true;
            _mesajEdit.KeyDown += (s, e) =>
            {
                // Enter gönderir, Shift+Enter yeni satır ekler
                if (e.KeyCode == Keys.Enter && !e.Shift)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    GonderTiklandi();
                }
            };

            var dugmeAlani = new Panel { Dock = DockStyle.Right, Width = 150, Padding = new Padding(12, 0, 0, 0) };
            _gonderDugme = FormYardimci.Dugme("Gönder", Simgeler.Gonder, GonderTiklandi);
            _gonderDugme.Dock = DockStyle.Fill;
            FormYardimci.DugmeyiOneCikar(_gonderDugme);
            _durdurDugme = FormYardimci.Dugme("Durdur", Simgeler.Iptal, () => { _kullaniciDurdurdu = true; _iptal?.Cancel(); });
            _durdurDugme.Dock = DockStyle.Fill;
            _durdurDugme.Visible = false;
            dugmeAlani.Controls.Add(_durdurDugme);
            dugmeAlani.Controls.Add(_gonderDugme);

            panel.Controls.Add(_mesajEdit);
            panel.Controls.Add(dugmeAlani);
            panel.Controls.Add(ipucu);
            return panel;
        }

        // ---------------------------------------------------------------- Gönderme akışı

        private async void GonderTiklandi() => await GonderAsync(_mesajEdit.Text);

        /// <summary>Çip tıklamaları da buradan geçer: çip metni sohbetin devamı olarak gönderilir.</summary>
        private async Task GonderAsync(string metin)
        {
            metin = (metin ?? string.Empty).Trim();
            if (metin.Length == 0 || _bekliyor) return;
            if (metin.Length > EnFazlaMesaj)
            {
                FormYardimci.UyariGoster($"Mesajınız en fazla {EnFazlaMesaj} karakter olabilir.");
                return;
            }

            DateTime bas = _baslangicEdit.DateTime.Date, bit = _bitisEdit.DateTime.Date;
            if (bit < bas)
            {
                FormYardimci.UyariGoster("İade tarihi alış tarihinden önce olamaz.");
                return;
            }

            _mesajEdit.Text = string.Empty;
            EskiCipleriKaldir();
            BalonEkle(metin, BalonTuru.Kullanici);
            DusunuyorGoster();
            Bekliyor(true);

            _kullaniciDurdurdu = false;
            _iptal = new CancellationTokenSource(TimeSpan.FromSeconds(30));   // genel üst sınır (Gemini'ye ayrıca 20 sn tanınır)
            try
            {
                AsistanYaniti yanit = await _servis.SorAsync(metin, bas, bit, _gecmis.ToList(), _iptal.Token);
                if (IsDisposed) return;

                DusunuyorKaldir();
                // Geçmişe yalnızca düz metin girer (kişisel veri yok); sonraki istekte son 6 mesaj bağlam olur
                _gecmis.Add(new SohbetMesaji(SohbetRolu.Kullanici, metin));
                _gecmis.Add(new SohbetMesaji(SohbetRolu.Asistan, GecmisMetni(yanit)));
                YaniriGoster(yanit, bas, bit);
            }
            catch (OperationCanceledException)
            {
                if (IsDisposed) return;
                DusunuyorKaldir();
                BalonEkle(_kullaniciDurdurdu ? "Yanıt durduruldu. Dilerseniz isteğinizi yeniden yazabilirsiniz."
                                              : "Yanıt zamanında alınamadı. Lütfen tekrar deneyin.", BalonTuru.Not);
            }
            catch (IsKuraliException ex)
            {
                if (IsDisposed) return;
                DusunuyorKaldir();
                BalonEkle(ex.Message, BalonTuru.Not);
            }
            catch (Exception ex)
            {
                if (IsDisposed) return;
                DusunuyorKaldir();
                FormYardimci.HataGoster("Öneri alınırken bir hata oluştu:\n" + ex.Message);
            }
            finally
            {
                if (!IsDisposed) Bekliyor(false);
            }
        }

        // Asistan mesajının geçmişteki kısa özeti: açıklama + önerilen araç adları (fiyat ve kişisel veri yok)
        private static string GecmisMetni(AsistanYaniti y) =>
            y.Oneriler.Count == 0 ? y.Aciklama
            : y.Aciklama + " Önerilenler: " + string.Join(", ", y.Oneriler.Select(o => $"{o.Arac.Marka} {o.Arac.Model}")) + ".";

        private void Bekliyor(bool bekliyor)
        {
            _bekliyor = bekliyor;
            _gonderDugme.Visible = !bekliyor;
            _durdurDugme.Visible = bekliyor;
            _mesajEdit.Enabled = !bekliyor;
            _baslangicEdit.Enabled = _bitisEdit.Enabled = !bekliyor;
            if (!bekliyor && !IsDisposed) _mesajEdit.Focus();
        }

        private void SohbetiTemizle()
        {
            _iptal?.Cancel();
            _gecmis.Clear();
            KartlariVeSecimleriSifirla();
            SohbetiBosalt();
            MotorRozetiniYaz(GeminiHazirMi());
            Karsila();
        }
    }
}
