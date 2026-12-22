using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>Kiralamalar sayfasının üstündeki rakamlar. Görünür durum, Rezervasyonlarım ile aynı metottan gelir.</summary>
    public sealed record KiralamaYonetimOzeti(int Aktif, int BugunDonecek, int Geciken, decimal TahsilEdilecek)
    {
        public static KiralamaYonetimOzeti Hesapla(IEnumerable<Kiralama> kiralamalar, DateTime bugun)
        {
            var liste = kiralamalar.ToList();
            return new KiralamaYonetimOzeti(
                Aktif: liste.Count(k => k.Durum == KiralamaDurumu.Aktif),
                BugunDonecek: liste.Count(k => KiralamaServisi.GorunurDurumuHesapla(k, bugun) == GorunurDurum.Kullanimda && k.BitisTarihi.Date == bugun.Date),
                Geciken: liste.Count(k => KiralamaServisi.GorunurDurumuHesapla(k, bugun) == GorunurDurum.Gecikmis),
                TahsilEdilecek: liste.Sum(k => k.KalanBorc));   // iptal edilenlerin borcu zaten 0'dır
        }
    }
}
