namespace RentACar.Business.FiyatHesaplama
{
    /// <summary>
    /// Fiyat hesabının adım adım dökümü: formda "fiyat özeti" göstermek için kullanılır.
    /// Sadece veri taşır; hesaplamayı IFiyatHesaplayici yapar.
    /// </summary>
    public class FiyatOzeti
    {
        public int GunSayisi { get; init; }
        public decimal GunlukUcret { get; init; }

        /// <summary>Günlük ücret x gün sayısı (kategori etkisi uygulanmadan önce).</summary>
        public decimal AraTutar { get; init; }

        /// <summary>Kategori açıklaması (ör. "Lüks: %20 ek ücretli").</summary>
        public string KategoriAciklama { get; init; } = string.Empty;

        /// <summary>Kategori farkı: indirimse negatif, ek ücretse pozitif, standartsa 0.</summary>
        public decimal KategoriFarki { get; init; }

        /// <summary>Uzun dönem indirimi tutarı (pozitif sayı; uygulanmadıysa 0).</summary>
        public decimal UzunDonemIndirimi { get; init; }

        public bool UzunDonemUygulandi { get; init; }

        /// <summary>Ödenecek toplam tutar.</summary>
        public decimal Toplam { get; init; }
    }
}
