using RentACar.Business.FiyatHesaplama;
using RentACar.Entities;

namespace RentACar.Business.Oneri
{
    /// <summary>Kullanıcının isteği: serbest yazı ve kiralama tarihleri. Müşteri bilgisi içermez.</summary>
    public sealed record OneriIstegi(string Metin, DateTime Baslangic, DateTime Bitis)
    {
        /// <summary>Kiralamadaki gün hesabıyla aynı kural kullanılır.</summary>
        public int GunSayisi =>
            new Kiralama { BaslangicTarihi = Baslangic.Date, BitisTarihi = Bitis.Date }.GunSayisi;
    }

    /// <summary>Hangi motorun öneri ürettiği.</summary>
    public enum OneriMotoru
    {
        Gemini,
        KuralTabanli
    }

    /// <summary>Tek bir öneri: araç, kısa gerekçe ve tahmini toplam ücret.</summary>
    public sealed record AracOnerisi(Arac Arac, string Gerekce, decimal ToplamUcret)
    {
        /// <summary>
        /// Ücreti yapay zekâya sormayız; kiralamada kullanılan IFiyatHesaplayici ile biz hesaplarız.
        /// </summary>
        public static AracOnerisi Olustur(Arac arac, string gerekce, OneriIstegi istek) =>
            new(arac, gerekce, FiyatHesapla(arac, istek));

        public static decimal FiyatHesapla(Arac arac, OneriIstegi istek) =>
            FiyatHesaplayiciFabrikasi.Olustur(arac.Kategori).Hesapla(arac.GunlukUcret, istek.GunSayisi);
    }

    /// <summary>Öneri listesi, kullanılan motor ve (varsa) kullanıcıya gösterilecek bilgi notu.</summary>
    public sealed record OneriSonucu(IReadOnlyList<AracOnerisi> Oneriler, OneriMotoru Motor, string? Not = null,
        string? ModelAdi = null)
    {
        // Gemini kullanıldıysa hangi modelin yanıt verdiği de yazılır: "Gemini (gemini-3.8-flash)"
        public string MotorAdi => Motor == OneriMotoru.Gemini
            ? (string.IsNullOrEmpty(ModelAdi) ? "Gemini" : $"Gemini ({ModelAdi})")
            : "Kural tabanlı";
    }
}
