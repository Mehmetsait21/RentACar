using RentACar.Business.FiyatHesaplama;
using RentACar.Business.Vitrin;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>
    /// Kampanya kodunun o kiralama için geçerli olup olmadığını denetler ve fiyata etkisini (KampanyaSonucu) verir.
    /// Koşullar: HAFTAICI10 → alış günü Pzt–Prş; ERKEN10 → alış en az 14 gün sonra;
    /// LUKS3GUN → Lüks kategori + en az 3 gün (navigasyon ücretsiz); kurumsal kodlar her zaman geçerli.
    /// Geçersizse nedeni IsKuraliException mesajında yazılıdır.
    /// </summary>
    public static class KampanyaKoduDogrulayici
    {
        public static KampanyaSonucu Dogrula(string? kod, Arac arac, DateTime baslangic, DateTime bitis, DateTime bugun, KampanyaServisi? servis = null)
        {
            if (string.IsNullOrWhiteSpace(kod))
                throw new IsKuraliException("Lütfen bir kampanya kodu girin.");

            servis ??= new KampanyaServisi();
            Kampanya kampanya = servis.KodaGoreBul(kod)
                ?? throw new IsKuraliException("Geçersiz kampanya kodu. (Uzun dönem indirimi kod gerektirmez, otomatik uygulanır.)");

            string kodu = kampanya.Kod.ToUpperInvariant();
            int gun = Math.Max(1, (bitis.Date - baslangic.Date).Days);
            bool navigasyon = false;

            switch (kodu)
            {
                case "HAFTAICI10":
                    if (baslangic.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday or DayOfWeek.Sunday)
                        throw new IsKuraliException("HAFTAICI10 yalnızca alış günü Pazartesi - Perşembe arasında olan kiralamalarda geçerlidir.");
                    break;

                case "ERKEN10":
                    if ((baslangic.Date - bugun.Date).Days < 14)
                        throw new IsKuraliException("ERKEN10 için alış tarihi bugünden en az 14 gün sonra olmalıdır.");
                    break;

                case "LUKS3GUN":
                    if (!string.Equals(arac.Kategori?.Ad, KiralamaKurallari.LuksKategori, StringComparison.OrdinalIgnoreCase))
                        throw new IsKuraliException("LUKS3GUN yalnızca Lüks kategorideki araçlarda geçerlidir.");
                    if (gun < 3)
                        throw new IsKuraliException("LUKS3GUN için kiralama en az 3 gün olmalıdır.");
                    navigasyon = true;   // indirim yok; navigasyon ücretsiz olur
                    break;

                default:
                    break;   // kurumsal kodlar her zaman geçerlidir
            }

            return new KampanyaSonucu(kodu, kampanya.Baslik, kampanya.IndirimOrani / 100m, navigasyon);
        }
    }
}
