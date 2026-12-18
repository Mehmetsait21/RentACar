using RentACar.Business.FiyatHesaplama;
using RentACar.Entities;

namespace RentACar.Business.Oneri
{
    /// <summary>Asistanın sohbette gösterdiği tek öneri: araç + uyum + önerilen güvence ve bizim hesapladığımız fiyat dökümü.</summary>
    public sealed record AsistanOnerisi(Arac Arac, int UyumPuani, IReadOnlyList<string> Gerekceler,
        GuvencePaketi? Guvence, IReadOnlyList<EkHizmet> EkHizmetler, FiyatDokumu Dokum, bool EnUygun)
    {
        public decimal Toplam => Dokum.Toplam;
        public decimal GunlukOrtalama => Dokum.GunSayisi > 0 ? Math.Round(Toplam / Dokum.GunSayisi, 0) : Toplam;
    }

    /// <summary>Asistanın bir kullanıcı mesajına verdiği yanıt.</summary>
    public sealed record AsistanYaniti(string Aciklama, IReadOnlyList<AsistanOnerisi> Oneriler,
        IReadOnlyList<string> DevamOnerileri, OneriMotoru Motor, string MotorAdi, string? Not, bool YedegeGecildi);

    /// <summary>
    /// Asistanın iş akışı (masaüstü ve web aynı servisi kullanabilir):
    /// 1) adaylar iş kurallarıyla süzülür (o tarihlerde müsait, poliçesi geçerli),
    /// 2) motor (Gemini ya da kural tabanlı) yalnızca bu listeden seçer, dönen ID'ler doğrulanır,
    /// 3) fiyatlar yapay zekâya sorulmaz; FiyatDokumu ile (güvence ve ek hizmet dahil) uygulamada hesaplanır.
    /// </summary>
    public sealed class AracAsistanServisi
    {
        private readonly IAracOneriServisi _oneri;
        private readonly AracServisi _araclar;
        private readonly GuvenceServisi _guvence;
        private readonly KiralamaServisi _kiralama;

        public AracAsistanServisi(IAracOneriServisi? oneri = null, AracServisi? araclar = null,
            GuvenceServisi? guvence = null, KiralamaServisi? kiralama = null)
        {
            _oneri = oneri ?? OneriServisiFabrikasi.Olustur();
            _araclar = araclar ?? new AracServisi();
            _guvence = guvence ?? new GuvenceServisi();
            _kiralama = kiralama ?? new KiralamaServisi();
        }

        public async Task<AsistanYaniti> SorAsync(string metin, DateTime baslangic, DateTime bitis,
            IReadOnlyList<SohbetMesaji>? gecmis = null, CancellationToken iptal = default)
        {
            // Veritabanı okumaları beklemeden ÖNCE yapılır (ortak DbContext arka planda kullanılmaz)
            var adaylar = _araclar.KiralanabilirAraclariListele(baslangic.Date, bitis.Date);
            var paketler = _guvence.PaketleriListele();
            var ekHizmetler = _guvence.EkHizmetleriListele();

            var istek = new OneriIstegi(metin.Trim(), baslangic.Date, bitis.Date, gecmis);
            OneriSonucu sonuc = await _oneri.OnerAsync(istek, adaylar, iptal);   // ConfigureAwait yok: devamı arayüz iş parçacığında

            var (analizGuvence, analizEk) = YolculukAnalizi.Analiz(istek.KullaniciMetinleri);
            var ekler = ekHizmetler.Where(h => analizEk.Contains(h.Ad, StringComparer.OrdinalIgnoreCase)).ToList();

            var oneriler = new List<AsistanOnerisi>();
            foreach (AracOnerisi o in sonuc.Oneriler)
            {
                // Motor ne dönerse dönsün, aday listesinde olmayan araç gösterilmez
                Arac? arac = adaylar.FirstOrDefault(a => a.Id == o.Arac.Id);
                if (arac == null || oneriler.Count >= 3) continue;

                GuvencePaketi? paket = GuvenceBul(paketler, o.OnerilenGuvence) ?? GuvenceBul(paketler, analizGuvence)
                                       ?? GuvenceBul(paketler, YolculukAnalizi.StandartGuvence);
                try
                {
                    FiyatDokumu dokum = _kiralama.FiyatDokumuHesapla(arac.Id, baslangic.Date, bitis.Date, paket?.Id, ekler.Select(e => e.Id));
                    var gerekceler = o.Gerekceler.Count > 0 ? o.Gerekceler : new[] { o.Gerekce };
                    oneriler.Add(new AsistanOnerisi(arac, o.UyumPuani, gerekceler, paket, ekler, dokum, oneriler.Count == 0));
                }
                catch (IsKuraliException)
                {
                    // Bu tarihlerde kurallara uymayan araç sessizce atlanır
                }
            }

            string aciklama = !string.IsNullOrWhiteSpace(sonuc.Aciklama) ? sonuc.Aciklama!
                : oneriler.Count == 0 ? "Bu istek için uygun araç bulamadım." : $"İsteğinize uygun {oneriler.Count} aracı seçtim.";
            if (oneriler.Count == 0 && sonuc.Oneriler.Count > 0)
                aciklama = "Önerilen araçlar bu tarihlerde kiralanamıyor. Farklı bir istek deneyebilirsiniz.";

            var devam = sonuc.DevamOnerileri.Count > 0 ? sonuc.DevamOnerileri
                : new[] { "Daha ekonomik", "Daha geniş bagaj", "Otomatik olsun", "SUV olsun" };
            return new AsistanYaniti(aciklama, oneriler, devam, sonuc.Motor, sonuc.MotorAdi, sonuc.Not, sonuc.YedegeGecildi);
        }

        /// <summary>Güvence adını ("Tam", "Tam Güvence", "tam güvence paketi"...) gerçek pakete eşler; bulunamazsa null.</summary>
        private static GuvencePaketi? GuvenceBul(IReadOnlyList<GuvencePaketi> paketler, string? ad)
        {
            if (string.IsNullOrWhiteSpace(ad)) return null;
            string a = YolculukAnalizi.Sadelestir(ad);
            return paketler.FirstOrDefault(p => a.Contains(YolculukAnalizi.Sadelestir(p.Ad.Replace("Güvence", "").Trim())));
        }
    }
}
