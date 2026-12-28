using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using RentACar.Business;
using RentACar.Business.Odemeler;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Kartla ödeme ekranı (DEMO). Alanları doğrular, kısa bir "Ödeme işleniyor" beklemesinden sonra kendisine verilen
    /// işi (kiralamayı başlat ya da borcu öde) kart yöntemiyle çalıştırır. Kart reddedilirse pencere açık kalır, tekrar denenir.
    /// Güvenlik: kart bilgisi hiçbir yere yazılmaz; deneme bitince alanlar ve KartBilgisi temizlenir.
    /// </summary>
    public sealed class KartOdemeForm : KucukIslemFormu
    {
        private const int BeklemeMs = 1500;   // banka yanıtını canlandıran bekleme

        private readonly Action<IOdemeYontemi> _islem;
        private readonly KartOnizleme _onizleme = new();
        private readonly TextEdit _ad = new(), _numara = new(), _tarih = new(), _cvv = new();
        private readonly LabelControl _mesaj = new();
        private readonly LayoutControl _duzen = new();
        private readonly SimpleButton _testKarti;
        private readonly string _dugmeYazisi;
        private bool _isleniyor, _bicimleniyor;

        /// <param name="tutar">Düğmede gösterilen tutar.</param>
        /// <param name="islem">Kart yöntemiyle yapılacak kayıt işi; hata fırlatırsa pencere açık kalır.</param>
        public KartOdemeForm(decimal tutar, Action<IOdemeYontemi> islem) : base("Kartla Ödeme (DEMO)", 62)
        {
            _islem = islem;
            _dugmeYazisi = $"{Para(tutar)} Öde";

            // Üstte belirgin uyarı şeridi
            Bilgi.Text = "<size=11><b>DEMO – gerçek ödeme alınmaz,<br>gerçek kart bilgisi girmeyin</b></size>";
            Bilgi.Padding = new Padding(16, 8, 16, 8);
            Bilgi.Appearance.BackColor = Tema.Uyari;
            Bilgi.Appearance.ForeColor = Tema.AltinUstuYazi;
            Bilgi.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            Bilgi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

            _testKarti = FormYardimci.Dugme("Test kartını doldur", Simgeler.Kaydet, TestKartiniDoldur);
            AlanlariHazirla();
            DuzeniKur();
            Kur(_dugmeYazisi, _duzen, 480);
            OnizlemeyiYenile();
            Shown += (s, e) => _ad.Focus();
        }

        private void AlanlariHazirla()
        {
            Ipucu(_ad, "Kartta yazdığı gibi");
            _ad.Properties.CharacterCasing = CharacterCasing.Upper;
            _ad.Properties.MaxLength = 40;
            Ipucu(_numara, "0000 0000 0000 0000");
            Ipucu(_tarih, "AA/YY");
            Ipucu(_cvv, "3 rakam");
            _cvv.Properties.UseSystemPasswordChar = true;   // CVV noktalı görünür

            Bicimle(_numara, KartDogrulayici.NumaraUzunlugu, r => string.Join(" ", r.Chunk(4).Select(p => new string(p))));
            Bicimle(_tarih, 4, r => r.Length <= 2 ? r : r[..2] + "/" + r[2..]);
            Bicimle(_cvv, KartDogrulayici.CvvUzunlugu, r => r);

            foreach (TextEdit alan in new[] { _ad, _numara, _tarih, _cvv })
                alan.EditValueChanged += (s, e) =>
                {
                    Hata.SetError(alan, string.Empty);
                    OnizlemeyiYenile();
                };

            _mesaj.AutoSizeMode = LabelAutoSizeMode.None;
            _mesaj.Appearance.ForeColor = Tema.Tehlike;
            _mesaj.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            _mesaj.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
        }

        private static void Ipucu(TextEdit alan, string metin)
        {
            alan.Properties.NullValuePrompt = metin;
            alan.Properties.NullValuePromptShowForEmptyValue = true;
        }

        /// <summary>Yazarken rakam dışını atar ve alanı biçimler (4'erli gruplar, AA/YY); imleç aynı rakamın yanında kalır.</summary>
        private void Bicimle(TextEdit alan, int enCok, Func<string, string> bicim)
        {
            void BicimiVer()
            {
                string eski = alan.Text;
                string yeni = bicim(new string(eski.Where(char.IsAsciiDigit).Take(enCok).ToArray()));
                if (yeni == eski) return;

                int soldakiRakam = eski.Take(alan.SelectionStart).Count(char.IsAsciiDigit);
                _bicimleniyor = true;
                try { alan.Text = yeni; }
                finally { _bicimleniyor = false; }

                int imlec = 0;
                while (imlec < yeni.Length && soldakiRakam > 0)
                    if (char.IsAsciiDigit(yeni[imlec++])) soldakiRakam--;
                alan.Select(imlec, 0);
            }

            alan.EditValueChanged += (s, e) =>
            {
                if (_bicimleniyor) return;
                // Tuş hâlâ işlenirken yazılan metni editör geri alıyor; biçim, tuş bittikten hemen sonra verilir
                if (alan.ContainsFocus) alan.BeginInvoke(BicimiVer);
                else BicimiVer();
            };
        }

        private void DuzeniKur()
        {
            _duzen.BeginUpdate();
            try
            {
                _duzen.Root.GroupBordersVisible = false;
                SabitYukseklik(_duzen.AddItem("", _onizleme), 204);
                SabitYukseklik(_duzen.AddItem("", _testKarti), 40);
                _duzen.AddItem("Kart Üzerindeki Ad", _ad);
                _duzen.AddItem("Kart Numarası", _numara);
                LayoutControlItem tarih = _duzen.AddItem("Son Kullanma", _tarih);
                LayoutControlItem cvv = _duzen.AddItem("CVV", _cvv);
                cvv.TextAlignMode = TextAlignModeItem.AutoSize;   // etiket kendi genişliğinde: alan daralmasın
                cvv.Move(tarih, DevExpress.XtraLayout.Utils.InsertType.Right);
                SabitYukseklik(_duzen.AddItem("", _mesaj), 44);
            }
            finally { _duzen.EndUpdate(); }
        }

        private static void SabitYukseklik(LayoutControlItem oge, int yukseklik)
        {
            oge.TextVisible = false;
            oge.SizeConstraintsType = SizeConstraintsType.Custom;
            oge.MinSize = new Size(100, yukseklik);
            oge.MaxSize = new Size(0, yukseklik);   // 0: genişlik serbest
        }

        private void OnizlemeyiYenile() => _onizleme.Goster(_numara.Text, _ad.Text, _tarih.Text);

        private void TestKartiniDoldur()
        {
            _mesaj.Text = string.Empty;
            _ad.Text = "TEST KULLANICI";
            _numara.Text = DemoBanka.TestKarti;
            _tarih.Text = DateTime.Today.AddYears(3).ToString("MM'/'yy");   // hep ileri bir tarih
            _cvv.Text = "123";
            AnaDugme.Focus();
        }

        /// <summary>Hatalı her alanın yanına nedenini yazar; hepsi doğruysa true.</summary>
        private bool Dogrula(KartBilgisi kart)
        {
            var hatalar = new (TextEdit Alan, string? Neden)[]
            {
                (_ad, KartDogrulayici.AdHatasi(kart)),
                (_numara, KartDogrulayici.NumaraHatasi(kart)),
                (_tarih, KartDogrulayici.SonKullanmaHatasi(kart, DateTime.Today)),
                (_cvv, KartDogrulayici.CvvHatasi(kart))
            };
            foreach (var (alan, neden) in hatalar)
                Hata.SetError(alan, neden ?? string.Empty, ErrorType.Critical);

            var ilk = hatalar.FirstOrDefault(h => h.Neden != null);
            _mesaj.Text = ilk.Neden ?? string.Empty;
            ilk.Alan?.Focus();
            return ilk.Neden == null;
        }

        // Pencereyi burada kapatmayız (false): sonuç, bekleme bittikten sonra IsleAsync içinde belli olur
        protected override bool Uygula()
        {
            if (_isleniyor) return false;
            var kart = new KartBilgisi(_ad.Text, _numara.Text, _tarih.Text, _cvv.Text);
            if (!Dogrula(kart))
            {
                kart.Dispose();
                return false;
            }
            _ = IsleAsync(kart);
            return false;
        }

        private async Task IsleAsync(KartBilgisi kart)
        {
            BeklemeyiGoster(true);
            bool tamam = false;
            string mesaj = string.Empty;
            try
            {
                await Task.Delay(BeklemeMs);
                _islem(OdemeYontemiFabrikasi.Olustur(OdemeTipi.Kart, kart));
                tamam = true;
            }
            catch (IsKuraliException ex) { mesaj = ex.Message; }   // ör. kart reddedildi: hiçbir kayıt oluşmadı
            catch (Exception ex)
            {
                Gunluk.HataYaz("Kart ödemesi (demo)", ex);
                mesaj = "Ödeme sırasında bir hata oluştu; kayıt yapılmadı. Lütfen tekrar deneyin.";
            }
            finally
            {
                kart.Dispose();
                AlanlariTemizle();   // onaylansa da reddedilse de kart bilgisi ekranda ve bellekte bırakılmaz
                BeklemeyiGoster(false);
            }

            if (tamam)
            {
                DialogResult = DialogResult.OK;
                return;
            }
            _mesaj.Text = mesaj;
            _numara.Focus();
        }

        private void BeklemeyiGoster(bool acik)
        {
            _isleniyor = acik;
            _duzen.Enabled = AnaDugme.Enabled = !acik;
            AnaDugme.Text = acik ? "Ödeme işleniyor..." : _dugmeYazisi;
            UseWaitCursor = acik;
        }

        private void AlanlariTemizle()
        {
            foreach (TextEdit alan in new[] { _numara, _tarih, _cvv, _ad })
                alan.EditValue = null;
            Hata.ClearErrors();
            OnizlemeyiYenile();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_isleniyor) e.Cancel = true;   // sonuç belli olmadan pencere kapanmasın
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            AlanlariTemizle();   // Vazgeç ile kapatılınca da
            base.OnFormClosed(e);
        }
    }
}
