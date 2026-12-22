using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>
    /// Bir müşterinin kiralama özeti: kaç kiralama yaptı, toplam ne kadar harcadı, kalan borcu ne.
    /// İptal edilen kiralamalar sayıya ve harcamaya katılmaz.
    /// </summary>
    public sealed class MusteriOzeti
    {
        public MusteriOzeti(Musteri musteri, IEnumerable<Kiralama> kiralamalar)
        {
            Musteri = musteri;
            var tumu = kiralamalar.ToList();
            var gecerli = tumu.Where(k => k.Durum != KiralamaDurumu.Iptal).ToList();

            KayitVar = tumu.Count > 0;
            KiralamaSayisi = gecerli.Count;
            ToplamHarcama = gecerli.Sum(k => k.ToplamUcret);
            KalanBorc = gecerli.Sum(k => k.KalanBorc);
            AktifKiralamaVar = gecerli.Any(k => k.Durum == KiralamaDurumu.Aktif);
        }

        public Musteri Musteri { get; }
        public int KiralamaSayisi { get; }
        public decimal ToplamHarcama { get; }
        public decimal KalanBorc { get; }
        public bool AktifKiralamaVar { get; }

        /// <summary>İptal edilenler dahil herhangi bir kiralama kaydı var mı? (varsa müşteri silinemez)</summary>
        public bool KayitVar { get; }

        /// <summary>Kayıt tarihi verilen günle aynı ay içinde mi? ("Bu Ay Yeni" kartı)</summary>
        public bool BuAyYeni(DateTime bugun) =>
            Musteri.OlusturmaTarihi.Year == bugun.Year && Musteri.OlusturmaTarihi.Month == bugun.Month;
    }
}
