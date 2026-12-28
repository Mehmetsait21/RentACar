using System.Drawing;
using System.Globalization;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using RentACar.Business.Vitrin;
using RentACar.Entities;

namespace RentACar.UI
{
    // Müşterinin Ana Sayfası: hero'nun altında yaklaşan rezervasyon (ya da çağrı kartı),
    // öne çıkan araçlar ve size özel kampanyalar. Yönetici bunları görmez; onun yerinde istatistikler vardır.
    public partial class AnaSayfaForm
    {
        /// <summary>Bir araç kartına tıklanınca tetiklenir: araç Id'si (detay sayfası açılır).</summary>
        public event Action<int>? AracDetayiIstendi;

        private Panel _yaklasanAlani = null!;
        private KartIzgarasi _onecikanAlani = null!;

        // Ekranda yukarıdan aşağıya: yaklaşan rezervasyon, öne çıkan araçlar, kampanyalar (Dock=Top olduğu için tersten eklenir)
        private void MusteriBolumleriniOlustur()
        {
            // Kampanyalar: 3 kart yan yana
            var kampanyaTablosu = new KartIzgarasi(enAzGenislik: 290, satirYuksekligi: KampanyaKarti.Yukseklik, aralik: 14, enCokSutun: 3);
            try
            {
                foreach (Kampanya k in new KampanyaServisi().TureGoreListele("Bireysel").Take(3))
                    kampanyaTablosu.Controls.Add(new KampanyaKarti(k));
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Kampanyalar yüklenirken bir hata oluştu:\n" + ex.Message);
            }
            _kaydirma.Controls.Add(Bolum(kampanyaTablosu, BolumBasligi("Size Özel Kampanyalar")));

            // Öne çıkan araçlar: 4 kart yan yana (dar pencerede 2 + 2)
            _onecikanAlani = new KartIzgarasi(enAzGenislik: 205, satirYuksekligi: 220, aralik: 14, enCokSutun: 4);
            _kaydirma.Controls.Add(Bolum(_onecikanAlani, BolumBasligi("Öne Çıkan Araçlar")));

            // Yaklaşan rezervasyon (ya da "İlk aracını kirala" kartı)
            _yaklasanAlani = new Panel { Dock = DockStyle.Fill };
            _kaydirma.Controls.Add(Bolum(_yaklasanAlani, 310));
        }

        private static LabelControl BolumBasligi(string metin)
        {
            var baslik = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 44, Text = metin };
            baslik.Appearance.Font = Tema.Baslik(15F);
            baslik.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            return baslik;
        }

        // Veriler her yenilemede (kiralama değişince) yeniden okunur
        private void MusteriBolumleriniYaz(List<Arac> araclar)
        {
            // ---- Öne çıkan araçlar: müsait araçlardan her kategoriden en pahalı biri, 4 tane
            _onecikanAlani.Controls.Clear();
            var secilenler = araclar
                .Where(a => a.Durum == AracDurumu.Musait && AracFotografi.Var(a.Plaka))
                .GroupBy(a => a.KategoriId)
                .Select(g => g.OrderByDescending(a => a.GunlukUcret).First())
                .OrderBy(a => a.GunlukUcret)
                .Take(4)
                .ToList();
            for (int i = 0; i < secilenler.Count; i++)
            {
                var kart = new MiniAracKarti(secilenler[i]);
                kart.Tiklandi += id => AracDetayiIstendi?.Invoke(id);
                _onecikanAlani.Controls.Add(Olcek.Buyut(kart));
            }

            // ---- Yaklaşan rezervasyon
            _yaklasanAlani.Controls.Clear();
            Kiralama? siradaki = null;
            if (_oturum.MusteriId is int musteriId)
                siradaki = _kiralamaServisi.MusteriKiralamalari(musteriId)
                    .Where(k => k.Durum == KiralamaDurumu.Aktif && k.BitisTarihi.Date >= DateTime.Today)
                    .OrderBy(k => k.BaslangicTarihi)
                    .FirstOrDefault();

            _yaklasanAlani.Controls.Add(Olcek.Buyut(siradaki != null ? YaklasanKarti(siradaki) : IlkKiralamaKarti()));
        }

        private Control YaklasanKarti(Kiralama k)
        {
            var tr = new CultureInfo("tr-TR");
            bool basladi = k.BaslangicTarihi.Date <= DateTime.Today;
            int kalan = basladi ? (k.BitisTarihi.Date - DateTime.Today).Days : (k.BaslangicTarihi.Date - DateTime.Today).Days;
            string kalanMetni = basladi
                ? (kalan == 0 ? "İade günü bugün" : $"İadeye {kalan} gün kaldı")
                : (kalan == 0 ? "Bugün başlıyor" : $"Başlamasına {kalan} gün kaldı");

            var kart = new HeroPaneli { Dock = DockStyle.Fill, SolKaraltma = true, Foto = AracFotografi.Getir(k.Arac.Plaka) };

            var rozet = new Rozet { Location = new Point(36, 28) };
            rozet.Ayarla(basladi ? "AKTİF KİRALAMA" : "YAKLAŞAN REZERVASYONUN", Tema.Altin, Tema.AltinUstuYazi);

            var ad = new LabelControl { Location = new Point(36, 68), Size = new Size(620, 50), AutoSizeMode = LabelAutoSizeMode.None };
            ad.Appearance.Font = Tema.Baslik(26F);
            ad.Appearance.ForeColor = Tema.AcikYazi;
            ad.Appearance.BackColor = Color.Transparent;
            ad.Text = $"{k.Arac.Marka} {k.Arac.Model}";

            // Üç bilgi üç AYRI etikette: tek etikette <br> kaydırma kapalıyken satır atlamıyor, yazılar bitişiyordu
            LabelControl Satir(int y, string metin)
            {
                var s = new LabelControl { Location = new Point(36, y), Size = new Size(640, 30), AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true, Text = metin };
                s.Appearance.BackColor = Color.Transparent;
                s.Appearance.TextOptions.VAlignment = VertAlignment.Center;
                return s;
            }
            var tarih = Satir(122, $"<size=13><color=#D8D8DD>{k.BaslangicTarihi.ToString("d MMMM yyyy", tr)} – {k.BitisTarihi.ToString("d MMMM yyyy", tr)}  ·  {k.GunSayisi} gün</color></size>");
            var sayim = Satir(152, $"<size=15><b><color={ColorTranslator.ToHtml(Tema.Altin)}>{kalanMetni}</color></b></size>");
            var tutar = Satir(182, $"<size=13><color=#D8D8DD>Toplam tutar: </color><b>{k.ToplamUcret.ToString("N0", tr)} ₺</b></size>");

            var dugme = FormYardimci.Dugme("Rezervasyonlarım", Simgeler.Kiralama, () => SayfaIstendi?.Invoke(HedefSayfa.Rezervasyonlarim));
            dugme.Size = new Size(190, 42);
            dugme.Location = new Point(36, 226);
            FormYardimci.DugmeyiOneCikar(dugme);

            foreach (Control c in new Control[] { rozet, ad, tarih, sayim, tutar, dugme })
                kart.Controls.Add(c);
            return kart;
        }

        private Control IlkKiralamaKarti()
        {
            var kart = new HeroPaneli { Dock = DockStyle.Fill, SolKaraltma = true };
            var rastgele = _aracServisi.Listele().Where(a => AracFotografi.Var(a.Plaka)).OrderByDescending(a => a.GunlukUcret).FirstOrDefault();
            kart.Foto = rastgele != null ? AracFotografi.Getir(rastgele.Plaka) : null;

            var baslik = new LabelControl { Location = new Point(36, 40), Size = new Size(640, 56), AutoSizeMode = LabelAutoSizeMode.None, Text = "İlk aracını kirala" };
            baslik.Appearance.Font = Tema.Baslik(26F);
            baslik.Appearance.ForeColor = Tema.AcikYazi;
            baslik.Appearance.BackColor = Color.Transparent;

            var aciklama = new LabelControl { Location = new Point(36, 104), Size = new Size(560, 70), AutoSizeMode = LabelAutoSizeMode.None,
                Text = "Henüz yaklaşan bir rezervasyonun yok. Tarihleri seç, sana uygun aracı birkaç adımda kirala." };
            aciklama.Appearance.Font = Tema.Yazi(12F);
            aciklama.Appearance.ForeColor = Color.FromArgb(220, 220, 225);
            aciklama.Appearance.BackColor = Color.Transparent;
            aciklama.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            var dugme = FormYardimci.Dugme("Araçlara Göz At", Simgeler.Arac, () => SayfaIstendi?.Invoke(HedefSayfa.Araclar));
            dugme.Size = new Size(200, 46);
            dugme.Location = new Point(36, 190);
            FormYardimci.DugmeyiOneCikar(dugme);

            foreach (Control c in new Control[] { baslik, aciklama, dugme })
                kart.Controls.Add(c);
            return kart;
        }
    }
}
