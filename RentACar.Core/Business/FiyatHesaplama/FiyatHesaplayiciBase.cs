namespace RentACar.Business.FiyatHesaplama
{
    /// <summary>
    /// Tüm fiyat hesaplayıcıların ortak temel sınıfı.
    /// Ortak hesaplama burada bir kez yazılır; alt sınıflar sadece
    /// kendi kategori katsayısını (indirim / ek ücret oranı) belirtir.
    /// </summary>
    public abstract class FiyatHesaplayiciBase : IFiyatHesaplayici
    {
        // 7 günden uzun kiralamalarda ek %10 uzun dönem indirimi uygulanır
        public const int UzunDonemGunSiniri = 7;
        public const decimal UzunDonemIndirimOrani = 0.10m;

        // Geç teslimde her gecikme günü, günlük fiyatın 1,5 katı ücretlendirilir
        public const decimal GecikmeCezaKatsayisi = 1.5m;

        /// <summary>
        /// Kategoriye göre fiyat çarpanı: 1.00 = standart, 0.90 = %10 indirim, 1.20 = %20 ek ücret.
        /// abstract: her alt sınıf bu değeri vermek ZORUNDADIR.
        /// </summary>
        protected abstract decimal KategoriKatsayisi { get; }

        public abstract string Aciklama { get; }

        // virtual: istenirse bir alt sınıf hesaplamanın tamamını değiştirebilir (override)
        // Toplam tutar, dökümle aynı hesaptan çıkar; böylece ekrandaki özet ile kaydedilen ücret hiç ayrışmaz
        public virtual decimal Hesapla(decimal gunlukUcret, int gunSayisi)
        {
            return OzetHesapla(gunlukUcret, gunSayisi).Toplam;
        }

        public virtual FiyatOzeti OzetHesapla(decimal gunlukUcret, int gunSayisi)
        {
            if (gunlukUcret <= 0)
                throw new ArgumentException("Günlük ücret 0'dan büyük olmalıdır.");
            if (gunSayisi < 1)
                throw new ArgumentException("Kiralama süresi en az 1 gün olmalıdır.");

            // 1) Kategoriye göre temel tutar
            decimal araTutar = gunlukUcret * gunSayisi;
            decimal tutar = araTutar * KategoriKatsayisi;

            // 2) Uzun dönem indirimi (kategori indiriminin üzerine eklenir)
            bool uzunDonem = gunSayisi > UzunDonemGunSiniri;
            decimal uzunDonemIndirimi = uzunDonem ? tutar * UzunDonemIndirimOrani : 0;

            return new FiyatOzeti
            {
                GunSayisi = gunSayisi,
                GunlukUcret = gunlukUcret,
                AraTutar = araTutar,
                KategoriAciklama = Aciklama,
                KategoriFarki = Math.Round(tutar - araTutar, 2),
                UzunDonemUygulandi = uzunDonem,
                UzunDonemIndirimi = Math.Round(uzunDonemIndirimi, 2),
                // Kuruş hassasiyetine yuvarla
                Toplam = Math.Round(tutar - uzunDonemIndirimi, 2)
            };
        }

        public virtual decimal GecikmeUcretiHesapla(decimal gunlukUcret, int gecikmeGunu)
        {
            // Gecikme yoksa ek ücret de yok
            if (gecikmeGunu <= 0)
                return 0;

            // Gecikmede uzun dönem indirimi uygulanmaz, üstüne ceza katsayısı eklenir
            decimal tutar = gunlukUcret * KategoriKatsayisi * gecikmeGunu * GecikmeCezaKatsayisi;
            return Math.Round(tutar, 2);
        }
    }
}
