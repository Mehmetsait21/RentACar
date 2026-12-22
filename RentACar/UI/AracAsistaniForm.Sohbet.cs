using System.Drawing;
using DevExpress.Utils.Html;
using DevExpress.XtraEditors;
using RentACar.Business.Oneri;

namespace RentACar.UI
{
    // Sohbet akışı: balonlar, hazır istek çipleri, "düşünüyor" animasyonu ve elle yerleşim (her öğe kendi yüksekliğini hesaplar)
    public partial class AracAsistaniForm
    {
        private enum BalonTuru { Kullanici, Asistan, Not }

        private XtraScrollableControl _akis = null!;   // kaydırılan sohbet alanı
        private Panel _icerik = null!;                  // öğelerin yerleştirildiği, içeriğe göre uzayan panel
        private readonly List<SohbetOgesi> _ogeler = new();
        private int _sohbetNo;                           // "Sohbeti Temizle" sonrası geç gelen yanıtı yok saymak için

        // ---- Öğe türleri: her biri denetimlerini ve verilen genişlikte kendi yerleşimini bilir
        private abstract class SohbetOgesi
        {
            public abstract IEnumerable<Control> Kontroller { get; }
            /// <summary>Verilen y konumuna yerleşir, kapladığı yüksekliği (bosluk dahil) döner.</summary>
            public abstract int Yerlestir(int genislik, int y, Color zemin);
        }

        private sealed class BalonOgesi : SohbetOgesi
        {
            private readonly SohbetBalonu _balon;
            private readonly BalonTuru _tur;

            public BalonOgesi(string metin, BalonTuru tur)
            {
                _tur = tur;
                var bosluk = new Size(18, 11);
                _balon = tur switch
                {
                    BalonTuru.Kullanici => new SohbetBalonu(metin, 10.5F, Tema.Altin, Tema.Altin, Tema.AltinUstuYazi, bosluk),
                    BalonTuru.Not => new SohbetBalonu(metin, 9.5F, Renk("#3a3426"), Renk("#6a5a34"), Renk("#e8c27a"), bosluk),
                    _ => new SohbetBalonu(metin, 10.5F, Renk("#2c2c31"), Renk("#3c3c42"), Color.White, bosluk)
                };
            }

            public override IEnumerable<Control> Kontroller => new Control[] { _balon };

            public void MetniDegistir(string metin) => _balon.Text = metin;

            public override int Yerlestir(int genislik, int y, Color zemin)
            {
                int kenar = Olcek.Px(24);
                Size boyut = _balon.BoyutHesapla(Math.Min(Olcek.Px(640), (int)(genislik * 0.78)));
                _balon.SetBounds(_tur == BalonTuru.Kullanici ? genislik - boyut.Width - kenar : kenar, y, boyut.Width, boyut.Height);
                return boyut.Height + Olcek.Px(10);
            }
        }

        private sealed class CipOgesi : SohbetOgesi
        {
            public List<SohbetBalonu> Cipler { get; } = new();
            public override IEnumerable<Control> Kontroller => Cipler;

            public override int Yerlestir(int genislik, int y, Color zemin)
            {
                int kenar = Olcek.Px(24), yukseklik = Olcek.Px(34), aralik = Olcek.Px(10);
                int x = kenar, satirY = y;
                foreach (SohbetBalonu cip in Cipler)
                {
                    int w = cip.BoyutHesapla(int.MaxValue).Width;
                    if (x + w > genislik - kenar && x > kenar) { x = kenar; satirY += yukseklik + Olcek.Px(8); }   // sığmazsa alt satıra
                    cip.SetBounds(x, satirY, w, yukseklik);
                    x += w + aralik;
                }
                return satirY + yukseklik - y + aralik;
            }
        }

        private static Color Renk(string html) => ColorTranslator.FromHtml(html);

        // Araç kartları ve karşılaştırma tablosu DevExpress HTML şablonuyla çizilir
        private static HtmlContentControl HtmlKontrol(string sablon, string css, object? veri = null, object? simgeler = null)
        {
            var c = new HtmlContentControl
            {
                AllowFocus = false,
                AutoScroll = false,
                DataContext = veri,
                HtmlImages = simgeler
            };
            c.HtmlTemplate.Template = sablon;
            c.HtmlTemplate.Styles = css;
            c.Appearance.Options.UseBackColor = true;
            return c;
        }

        // ---------------------------------------------------------------- Sohbet alanı

        private Control SohbetAlaniOlustur()
        {
            _akis = new XtraScrollableControl { Dock = DockStyle.Fill };
            _icerik = new Panel { Location = Point.Empty };
            _akis.Controls.Add(_icerik);
            _akis.Resize += (s, e) => Yerlestir();
            return _akis;
        }

        /// <summary>Tüm öğeleri güncel genişliğe göre baştan yerleştirir.</summary>
        private void Yerlestir()
        {
            if (_akis == null || _icerik == null || _akis.ClientSize.Width < 200) return;
            int genislik = _akis.ClientSize.Width;
            Color zemin = _akis.BackColor;
            _icerik.SuspendLayout();
            int y = Olcek.Px(14);
            foreach (var oge in _ogeler) y += oge.Yerlestir(genislik, y, zemin);
            y += Olcek.Px(8);
            _icerik.BackColor = zemin;
            _icerik.Size = new Size(genislik, Math.Max(y, _akis.ClientSize.Height));
            _icerik.ResumeLayout(true);
        }

        private void AltaKaydir()
        {
            if (_icerik.Height > _akis.ClientSize.Height)
                _akis.AutoScrollPosition = new Point(0, _icerik.Height - _akis.ClientSize.Height);
        }

        private T Ekle<T>(T oge) where T : SohbetOgesi
        {
            _ogeler.Add(oge);
            foreach (Control c in oge.Kontroller) _icerik.Controls.Add(c);
            Yerlestir();
            AltaKaydir();
            return oge;
        }

        private void Kaldir(SohbetOgesi oge)
        {
            _ogeler.Remove(oge);
            foreach (Control c in oge.Kontroller) { _icerik.Controls.Remove(c); c.Dispose(); }
            Yerlestir();
        }

        private BalonOgesi BalonEkle(string metin, BalonTuru tur)
        {
            return Ekle(new BalonOgesi(metin, tur));
        }

        private CipOgesi CipleriEkle(IEnumerable<string> metinler)
        {
            var oge = new CipOgesi();
            foreach (string metin in metinler)
            {
                string m = metin;
                var cip = new SohbetBalonu(m, 9.5F, Tema.PanelZemin, Tema.Altin, Tema.Altin, new Size(19, 8), Renk("#3a3426"));
                cip.Click += (s, e) => { if (!_bekliyor) _ = GonderAsync(m); };   // çip, sohbetin devamı olarak gönderilir
                oge.Cipler.Add(cip);
            }
            return Ekle(oge);
        }

        // Yeni mesaj gönderilince eski çipler kaybolur (yalnızca son yanıtın devam çipleri geçerlidir)
        private void EskiCipleriKaldir()
        {
            foreach (var oge in _ogeler.OfType<CipOgesi>().ToList()) Kaldir(oge);
        }

        private void Karsila()
        {
            BalonEkle("Merhaba! Ben TAYŞİ Asistan. Yolculuğunuzu, kişi sayınızı, bagaj ihtiyacınızı ya da bütçenizi yazın; " +
                      "seçtiğiniz tarihlerde müsait olan en uygun araçları önereyim. Aşağıdaki hazır isteklerden birini de seçebilirsiniz.",
                      BalonTuru.Asistan);
            CipleriEkle(HazirIstekler);
        }

        private void SohbetiBosalt()
        {
            _sohbetNo++;
            DusunuyorKaldir();
            foreach (var oge in _ogeler.ToList()) Kaldir(oge);
            Bekliyor(false);
        }

        // ---------------------------------------------------------------- "Asistan düşünüyor…" animasyonu

        private BalonOgesi? _dusunuyor;
        private System.Windows.Forms.Timer? _dusunmeZamani;
        private int _nokta;

        private void DusunuyorGoster()
        {
            _dusunuyor = BalonEkle("Asistan düşünüyor", BalonTuru.Asistan);
            _nokta = 0;
            _dusunmeZamani ??= new System.Windows.Forms.Timer { Interval = 450 };
            _dusunmeZamani.Tick -= DusunmeTik;
            _dusunmeZamani.Tick += DusunmeTik;
            _dusunmeZamani.Start();
        }

        private void DusunmeTik(object? s, EventArgs e)
        {
            if (_dusunuyor == null) return;
            _nokta = _nokta % 3 + 1;   // 1, 2, 3 nokta
            _dusunuyor.MetniDegistir("Asistan düşünüyor" + new string('.', _nokta));
            Yerlestir();
        }

        private void DusunuyorKaldir()
        {
            _dusunmeZamani?.Stop();
            if (_dusunuyor != null) { Kaldir(_dusunuyor); _dusunuyor = null; }
        }
    }
}
