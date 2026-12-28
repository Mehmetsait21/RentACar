namespace RentACar.Business.Vitrin
{
    /// <summary>Şube listesi ve şehre göre arama. Web ve masaüstü aynı servisi kullanır.</summary>
    public class SubeServisi
    {
        private static readonly Lazy<List<Sube>> Tumu = new(() => GomuluJsonOkuyucu.Oku<Sube>("subeler.json"));

        public IReadOnlyList<Sube> Listele() => Tumu.Value;

        public Sube? Bul(string? id) => Tumu.Value.FirstOrDefault(s => s.Id == id);

        /// <summary>Kiralamada saklanan şube Id'sinin ekranda gösterilecek adı ("istanbul-kadikoy" → "İstanbul Kadıköy Şubesi"); boşsa "—".</summary>
        public static string AdGetir(string? id) =>
            string.IsNullOrWhiteSpace(id) ? "—" : Tumu.Value.FirstOrDefault(s => s.Id == id)?.Ad ?? id;

        /// <summary>Ad, şehir ya da adreste arar (büyük/küçük harf ve Türkçe karakter duyarsız).</summary>
        public IEnumerable<Sube> Ara(string? aranan)
        {
            if (string.IsNullOrWhiteSpace(aranan))
                return Tumu.Value;

            var tr = new System.Globalization.CultureInfo("tr-TR");
            string a = aranan.Trim();
            return Tumu.Value.Where(s =>
                tr.CompareInfo.IndexOf(s.Ad, a, System.Globalization.CompareOptions.IgnoreCase) >= 0 ||
                tr.CompareInfo.IndexOf(s.Sehir, a, System.Globalization.CompareOptions.IgnoreCase) >= 0 ||
                tr.CompareInfo.IndexOf(s.Adres, a, System.Globalization.CompareOptions.IgnoreCase) >= 0);
        }
    }
}
