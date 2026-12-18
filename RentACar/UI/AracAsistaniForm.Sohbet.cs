using System.Drawing;
using System.Net;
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
            /// <summary>Verilen y konumuna yerleşir, kapladığı yüksekliği (boşluk dahil) döner.</summary>
            public abstract int Yerlestir(int genislik, int y, Color zemin);
        }

        private sealed class BalonOgesi : SohbetOgesi
        {
            public HtmlContentControl Kontrol { get; }
            public BalonTuru Tur { get; }
            public string Metin { get; private set; }

            public BalonOgesi(string metin, BalonTuru tur, HtmlContentControl kontrol)
            {
                Metin = metin; Tur = tur; Kontrol = kontrol;
            }

            public override IEnumerable<Control> Kontroller => new Control[] { Kontrol };

            public void MetniDegistir(string metin)
            {
                Metin = metin;
                Kontrol.HtmlTemplate.Template = BalonHtml(metin, Tur);
            }

            public override int Yerlestir(int genislik, int y, Color zemin)
            {
                int enFazla = Math.Min(640, (int)(genislik * 0.78));
                var yazi = Tema.Yazi(10.5F);
                // Metnin kapladığı alan ölçülür; balon yazıya göre daralır, uzunsa satır kaydırır
                Size olcu = TextRenderer.MeasureText(Metin, yazi, new Size(enFazla - 36, int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
                int w = Math.Min(enFazla, olcu.Width + 40);
                int h = olcu.Height + 34;
                Kontrol.Appearance.BackColor = zemin;
                Kontrol.SetBounds(Tur == BalonTuru.Kullanici ? genislik - w - 24 : 24, y, w, h);
                return h + 10;
            }
        }

        private sealed class CipOgesi : SohbetOgesi
        {
            public List<(HtmlContentControl Kontrol, string Metin)> Cipler { get; } = new();
            public override IEnumerable<Control> Kontroller => Cipler.Select(c => (Control)c.Kontrol);

            public override int Yerlestir(int genislik, int y, Color zemin)
            {
                int x = 24, satirY = y;
                foreach (var (kontrol, metin) in Cipler)
                {
                    int w = TextRenderer.MeasureText(metin, Tema.Yazi(9.5F), new Size(int.MaxValue, 0), TextFormatFlags.NoPadding).Width + 38;
                    if (x + w > genislik - 24 && x > 24) { x = 24; satirY += 42; }   // sığmazsa alt satıra
                    kontrol.Appearance.BackColor = zemin;
                    kontrol.SetBounds(x, satirY, w, 34);
                    x += w + 10;
                }
                return satirY + 34 - y + 10;
            }
        }

        // ---- HTML / CSS şablonları (araç kartlarındaki yöntemle aynı: DevExpress HTML şablonu)
        private const string BalonCss = @"
.b { width: 100%; height: 100%; padding: 12px 18px; border-radius: 18px; font-size: 10.5pt; color: #ffffff; background-color: #2c2c31; border: 1px solid #3c3c42; }
.k { background-color: #c9a45c; border: 1px solid #c9a45c; color: #1c160a; }
.n { background-color: #3a3426; border: 1px solid #6a5a34; color: #e8c27a; font-size: 9.5pt; }
";

        private static string BalonHtml(string metin, BalonTuru tur) =>
            $"<div class='b {(tur == BalonTuru.Kullanici ? "k" : tur == BalonTuru.Not ? "n" : "a")}'>{Kacis(metin)}</div>";

        private const string CipCss = @"
.cip { width: 100%; height: 100%; padding: 7px 0; text-align: center; border-radius: 17px; border: 1px solid #c9a45c; color: #c9a45c; font-size: 9.5pt; background-color: #26262a; }
.cip:hover { background-color: #3a3426; }
";

        private static string Kacis(string metin) => WebUtility.HtmlEncode(metin).Replace("\n", "<br>");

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
            int y = 14;
            foreach (var oge in _ogeler) y += oge.Yerlestir(genislik, y, zemin);
            y += 8;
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
            var kontrol = HtmlKontrol(BalonHtml(metin, tur), BalonCss);
            return Ekle(new BalonOgesi(metin, tur, kontrol));
        }

        private CipOgesi CipleriEkle(IEnumerable<string> metinler)
        {
            var oge = new CipOgesi();
            foreach (string metin in metinler)
            {
                string m = metin;
                var kontrol = HtmlKontrol($"<div class='cip'>{Kacis(m)}</div>", CipCss);
                kontrol.Cursor = Cursors.Hand;
                kontrol.ElementMouseClick += (s, e) => { if (!_bekliyor) _ = GonderAsync(m); };   // çip, sohbetin devamı olarak gönderilir
                oge.Cipler.Add((kontrol, m));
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
        }

        private void DusunuyorKaldir()
        {
            _dusunmeZamani?.Stop();
            if (_dusunuyor != null) { Kaldir(_dusunuyor); _dusunuyor = null; }
        }
    }
}
