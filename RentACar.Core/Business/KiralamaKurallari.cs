using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>Bir kategorinin sürücü şartı.</summary>
    public sealed record SurucuSarti(int EnAzYas, int EnAzEhliyetYili)
    {
        public string Metin => $"{EnAzYas} yaş, {EnAzEhliyetYili} yıl ehliyet";
    }

    /// <summary>
    /// Kiralamanın saf iş kuralları (veritabanına dokunmaz, bu yüzden kolayca test edilir).
    /// Kural bozulursa IsKuraliException ile açık bir Türkçe neden fırlatılır.
    /// </summary>
    public static class KiralamaKurallari
    {
        public const string LuksKategori = "Lüks";

        /// <summary>
        /// Trafik sigortası, kasko ya da muayenesi kiralama BİTİŞİNDEN önce dolan araç kiralanamaz
        /// (kiralama süresince tüm belgeler geçerli olmalıdır). Tarihi girilmemiş belge sayılmaz.
        /// </summary>
        public static void PoliceKontrol(Arac arac, DateTime baslangic, DateTime bitis)
        {
            var sorunlar = new List<string>();
            void Kontrol(string ad, DateTime? tarih)
            {
                if (tarih is DateTime t && t.Date < bitis.Date)
                    sorunlar.Add($"{ad} ({t:dd.MM.yyyy})");
            }
            Kontrol("Trafik sigortası", arac.TrafikSigortasiBitis);
            Kontrol("Kasko", arac.KaskoBitis);
            Kontrol("Muayene", arac.MuayeneBitis);

            if (sorunlar.Count > 0)
                throw new IsKuraliException(
                    $"{arac.Marka} {arac.Model} kiralanamaz: {string.Join(", ", sorunlar)} süresi bu kiralama tarihlerinden önce doluyor ya da dolmuş.");
        }

        /// <summary>Kategorinin sürücü şartı: Lüks için 25 yaş / 3 yıl, diğerleri için 21 yaş / 1 yıl. Ekranlar da buradan okur.</summary>
        public static SurucuSarti SurucuSartiGetir(string? kategoriAdi) => LuksMu(kategoriAdi) ? new(25, 3) : new(21, 1);

        private static bool LuksMu(string? kategoriAdi) =>
            string.Equals(kategoriAdi?.Trim(), LuksKategori, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Sürücü şartı: Lüks kategori için en az 25 yaş ve 3 yıllık ehliyet; diğer kategoriler için 21 yaş ve 1 yıllık ehliyet.
        /// Yaş ve ehliyet süresi alış gününe göre hesaplanır.
        /// </summary>
        public static void SurucuKontrol(Musteri musteri, string? kategoriAdi, DateTime alisGunu)
        {
            bool luks = LuksMu(kategoriAdi);
            var (enAzYas, enAzEhliyetYili) = SurucuSartiGetir(kategoriAdi);

            int? yas = musteri.YasHesapla(alisGunu);
            if (yas is null)
                throw new IsKuraliException("Sürücünün doğum tarihi kayıtlı değil. Lütfen doğum tarihini tamamlayın.");
            if (yas < enAzYas)
                throw new IsKuraliException(
                    $"{(luks ? "Lüks" : "Bu")} kategorideki araçlar için sürücü en az {enAzYas} yaşında olmalıdır (sürücü {yas} yaşında).");

            int ehliyetYili = musteri.EhliyetYiliHesapla(alisGunu);
            if (ehliyetYili < enAzEhliyetYili)
                throw new IsKuraliException(
                    $"{(luks ? "Lüks" : "Bu")} kategorideki araçlar için ehliyet en az {enAzEhliyetYili} yıllık olmalıdır (ehliyet {ehliyetYili} yıllık).");
        }
    }
}
