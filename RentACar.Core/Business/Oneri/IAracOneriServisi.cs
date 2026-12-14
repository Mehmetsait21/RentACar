using RentACar.Entities;

namespace RentACar.Business.Oneri
{
    /// <summary>
    /// Araç önerme sözleşmesi (interface). Hem Gemini (yapay zekâ) hem kural tabanlı motor bunu uygular;
    /// arayüz ve web hangisiyle çalıştığını bilmeden sadece bu arayüzü kullanır (çok biçimlilik).
    /// </summary>
    public interface IAracOneriServisi
    {
        /// <summary>
        /// İsteğe en uygun araçları seçer. Araç listesi dışarıdan verilir: motorlar veritabanına
        /// dokunmaz, sadece kendilerine verilen müsait araçlar arasından seçim yapar.
        /// </summary>
        Task<OneriSonucu> OnerAsync(OneriIstegi istek, IReadOnlyList<Arac> musaitAraclar,
            CancellationToken iptal = default);
    }
}
