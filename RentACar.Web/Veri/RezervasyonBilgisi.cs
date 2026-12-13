namespace RentACar.Web.Veri
{
    /// <summary>
    /// Hero kutusundan gelen arama bilgileri (şubeler, tarih/saat, sürücü yaşı).
    /// Sayfalar arasında (liste → detay) taşınır; rota değerlerine çevrilebilir.
    /// </summary>
    public sealed class RezervasyonBilgisi
    {
        public const int EnDusukYas = 21;
        public const int LuksEnDusukYas = 25;

        public string? AlisSube { get; set; }
        public string? DonusSube { get; set; }
        public DateTime? Baslangic { get; set; }
        public DateTime? Bitis { get; set; }
        public string? AlisSaati { get; set; }
        public string? DonusSaati { get; set; }
        public int? SurucuYasi { get; set; }

        /// <summary>Linklere eklenecek rota değerleri (boş olanlar atlanır).</summary>
        public Dictionary<string, string?> Rota()
        {
            var r = new Dictionary<string, string?>();
            void Ekle(string ad, string? deger) { if (!string.IsNullOrWhiteSpace(deger)) r[ad] = deger; }
            Ekle("AlisSube", AlisSube);
            Ekle("DonusSube", DonusSube);
            Ekle("Baslangic", Baslangic?.ToString("yyyy-MM-dd"));
            Ekle("Bitis", Bitis?.ToString("yyyy-MM-dd"));
            Ekle("AlisSaati", AlisSaati);
            Ekle("DonusSaati", DonusSaati);
            Ekle("SurucuYasi", SurucuYasi?.ToString());
            return r;
        }
    }
}
