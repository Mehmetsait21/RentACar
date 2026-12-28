using RentACar.Entities;

namespace RentACar.Business.Odemeler
{
    /// <summary>Şubede elden alınan nakit ödeme.</summary>
    public sealed class NakitOdeme : IOdemeYontemi
    {
        public OdemeTipi Tip => OdemeTipi.Nakit;
        public string Aciklama => "Tutarı elden teslim aldıktan sonra kaydedin.";
        public bool KartBilgisiGerekir => false;

        public void TahsilEt(decimal tutar) { }   // para görevliye verildi; ayrıca onay beklenmez
    }

    /// <summary>Banka havalesi / EFT ile ödeme.</summary>
    public sealed class HavaleOdeme : IOdemeYontemi
    {
        public OdemeTipi Tip => OdemeTipi.Havale;
        public string Aciklama => "Havale / EFT'nin hesaba geçtiğini kontrol ettikten sonra kaydedin.";
        public bool KartBilgisiGerekir => false;

        public void TahsilEt(decimal tutar) { }   // paranın geldiğini görevli banka hesabından kontrol eder
    }

    /// <summary>Kartla ödeme (DEMO): gerçek banka yerine DemoBanka onay ya da ret verir.</summary>
    public sealed class KartOdeme : IOdemeYontemi
    {
        private readonly KartBilgisi? _kart;

        public KartOdeme(KartBilgisi? kart = null) => _kart = kart;

        public OdemeTipi Tip => OdemeTipi.Kart;
        public string Aciklama => "Demo kart ekranı açılır; gerçek ödeme alınmaz.";
        public bool KartBilgisiGerekir => true;

        public void TahsilEt(decimal tutar)
        {
            if (_kart == null)
                throw new IsKuraliException("Kart bilgileri girilmedi.");
            // Ekran da denetler; kural burada tekrar edilir ki hatalı kart hiçbir yoldan geçemesin
            string? hata = KartDogrulayici.IlkHata(_kart, DateTime.Today);
            if (hata != null)
                throw new IsKuraliException(hata);

            DemoBanka.Onayla(_kart);
        }
    }

    /// <summary>Ödeme tipine göre doğru yöntem sınıfını üretir (fabrika). Yeni yöntem eklenince yalnızca burası değişir.</summary>
    public static class OdemeYontemiFabrikasi
    {
        public static IOdemeYontemi Olustur(OdemeTipi tip, KartBilgisi? kart = null) => tip switch
        {
            OdemeTipi.Nakit => new NakitOdeme(),
            OdemeTipi.Kart => new KartOdeme(kart),
            OdemeTipi.Havale => new HavaleOdeme(),
            _ => throw new IsKuraliException("Bilinmeyen ödeme tipi.")
        };
    }
}
