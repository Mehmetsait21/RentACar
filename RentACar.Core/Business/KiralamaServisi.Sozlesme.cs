using RentACar.Business.FiyatHesaplama;
using RentACar.Business.Vitrin;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>Sözleşmeye yazılan tek ödeme satırı. Kart bilgisi içermez; yalnızca tarih, tip ve tutar.</summary>
    public sealed record SozlesmeOdemesi(DateTime Tarih, OdemeTipi Tip, decimal Tutar);

    /// <summary>
    /// PDF sözleşmeye yazılacak bilgiler. TC kimlik numarası buraya maskeli gelir;
    /// böylece rapor kodunun numaranın açık hâlini yazması mümkün olmaz.
    /// </summary>
    public sealed record SozlesmeBilgisi(
        string RezervasyonNo,
        string AdSoyad, string TcMaskeli, string Telefon, string? Eposta, string EhliyetNo, DateTime EhliyetTarihi,
        string Arac, string Plaka, string Kategori, int Yil, YakitTipi Yakit, VitesTipi Vites, int? AlisKm, int? IadeKm,
        DateTime Baslangic, DateTime Bitis, int GunSayisi, DateTime? TeslimTarihi, string AlisSubesi, string IadeSubesi,
        string? Guvence, decimal Muafiyet, IReadOnlyList<string> Kapsamlar,
        FiyatDokumu Fiyat, decimal Toplam, decimal Odenen, decimal Kalan,
        IReadOnlyList<SozlesmeOdemesi> Odemeler);

    // KiralamaServisi'nin sözleşme parçası
    public partial class KiralamaServisi
    {
        /// <summary>Kiralamanın sözleşme bilgilerini hazırlar. İptal edilmiş kiralama için sözleşme verilmez.</summary>
        public SozlesmeBilgisi SozlesmeBilgisiGetir(int kiralamaId)
        {
            Kiralama k = _kiralamaRepo
                .Find(x => x.Id == kiralamaId, x => x.Arac.Kategori, x => x.Musteri, x => x.GuvencePaketi!, x => x.Odemeler)
                .FirstOrDefault() ?? throw new IsKuraliException("Kiralama bulunamadı.");
            if (k.Durum == KiralamaDurumu.Iptal)
                throw new IsKuraliException("İptal edilmiş kiralama için sözleşme oluşturulamaz.");

            return new SozlesmeBilgisi(
                k.RezervasyonNo ?? $"Kayıt {k.Id}",
                k.Musteri.AdSoyad, MetinBicimi.TcMaskele(k.Musteri.TCKimlikNo), MetinBicimi.Telefon(k.Musteri.Telefon),
                k.Musteri.Eposta, k.Musteri.EhliyetNo, k.Musteri.EhliyetTarihi,
                $"{k.Arac.Marka} {k.Arac.Model}", k.Arac.Plaka, k.Arac.Kategori.Ad, k.Arac.Yil, k.Arac.YakitTipi, k.Arac.VitesTipi, k.AlisKm, k.IadeKm,
                k.BaslangicTarihi, k.BitisTarihi, k.GunSayisi, k.TeslimTarihi,
                SubeServisi.AdGetir(k.AlisSubesi), SubeServisi.AdGetir(k.IadeSubesi ?? k.AlisSubesi),
                k.GuvencePaketi?.Ad, k.GuvencePaketi?.MuafiyetHesapla(k.Arac.Kategori.Ad) ?? 0,
                k.GuvencePaketi?.KapsamListesi.ToList() ?? new List<string>(),
                KiralamaDokumuGetir(k.Id), k.ToplamUcret, k.OdenenTutar, k.KalanBorc,
                k.Odemeler.OrderBy(o => o.OdemeTarihi).Select(o => new SozlesmeOdemesi(o.OdemeTarihi, o.OdemeTipi, o.Tutar)).ToList());
        }
    }
}
