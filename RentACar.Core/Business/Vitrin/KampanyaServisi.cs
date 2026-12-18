namespace RentACar.Business.Vitrin
{
    /// <summary>Kampanya listesi ve sorguları. Web ve masaüstü aynı servisi kullanır.</summary>
    public class KampanyaServisi
    {
        // Veriler uygulama boyunca bir kez okunur
        private static readonly Lazy<List<Kampanya>> Tumu = new(() => GomuluJsonOkuyucu.Oku<Kampanya>("kampanyalar.json"));

        public IReadOnlyList<Kampanya> Listele() => Tumu.Value;

        /// <summary>Tür: "Bireysel" / "Kurumsal"; null ya da boşsa hepsi.</summary>
        public IEnumerable<Kampanya> TureGoreListele(string? tur) =>
            string.IsNullOrWhiteSpace(tur) ? Tumu.Value : Tumu.Value.Where(k => k.Tur == tur);

        public Kampanya? Bul(string? id) => Tumu.Value.FirstOrDefault(k => k.Id == id);

        public Kampanya? KodaGoreBul(string? kod) =>
            string.IsNullOrWhiteSpace(kod) ? null : Tumu.Value.FirstOrDefault(k => !k.OtomatikUygulanir && string.Equals(k.Kod, kod.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
