using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>
    /// "Araç müsait mi?" sorusunun tek cevabı. Ana Sayfa, Kategoriler, araç listeleri, sihirbaz, asistan ve web sitesi
    /// bu sınıfı kullanır; kural burada değişirse her yerde değişir.
    /// Bakımda, kirada ya da belgesi (trafik sigortası, kasko, muayene) geçmiş araç müsait sayılmaz.
    /// </summary>
    public sealed class MusaitlikHesabi
    {
        private readonly ILookup<int, Kiralama> _aktifler;   // araç Id'si -> aktif kiralamaları
        private readonly DateTime _bugun;

        public MusaitlikHesabi(IEnumerable<Kiralama> kiralamalar, DateTime bugun)
        {
            _aktifler = kiralamalar.Where(k => k.Durum == KiralamaDurumu.Aktif).ToLookup(k => k.AracId);
            _bugun = bugun.Date;
        }

        /// <summary>
        /// Araç bugün müşteride mi? Durum alanına ek olarak kiralamalara da bakılır: ileri tarihli rezervasyonun
        /// günü geldiğinde Durum alanı kendiliğinden "Kirada" olmaz.
        /// </summary>
        public bool KiradaMi(Arac arac) =>
            arac.Durum == AracDurumu.Kirada || (arac.Durum != AracDurumu.Bakimda && CakismaVar(arac.Id, _bugun, _bugun));

        /// <summary>Araç bugün kiralamaya hazır mı?</summary>
        public bool BugunMusait(Arac arac) =>
            arac.Durum == AracDurumu.Musait && !KiradaMi(arac) && arac.SuresiGecenBelgeler(_bugun).Count == 0;

        /// <summary>
        /// Araç verilen tarihlerde kiralanabilir mi? Bugün kirada olan araç, dönüşünden sonraki tarihler için müsaittir.
        /// Belgeler kiralamanın son gününe kadar geçerli olmalıdır.
        /// </summary>
        public bool TarihteMusait(Arac arac, DateTime baslangic, DateTime bitis) =>
            arac.Durum != AracDurumu.Bakimda
            && arac.SuresiGecenBelgeler(bitis).Count == 0
            && !CakismaVar(arac.Id, baslangic, bitis);

        /// <summary>İki aralık çakışır: mevcut başlangıç &lt;= yeni bitiş VE yeni başlangıç &lt;= mevcut bitiş.</summary>
        public bool CakismaVar(int aracId, DateTime baslangic, DateTime bitis) =>
            _aktifler[aracId].Any(k => k.BaslangicTarihi.Date <= bitis.Date && baslangic.Date <= SonGun(k));

        // İadesi geciken araç hâlâ müşteridedir: teslim alınana kadar en az bugüne kadar dolu sayılır
        private DateTime SonGun(Kiralama k) => k.BitisTarihi.Date < _bugun ? _bugun : k.BitisTarihi.Date;
    }
}
