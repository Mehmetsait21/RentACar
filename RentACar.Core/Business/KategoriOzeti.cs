using RentACar.Business.FiyatHesaplama;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>
    /// Kategoriler sayfasındaki bir kartın bilgileri. Fiyat kuralı ve sürücü şartı elle yazılmaz: fiyatı hesaplayan
    /// sınıftan ve sürücü kuralını uygulayan metottan okunur; kural değişirse kart da kendiliğinden değişir.
    /// </summary>
    public sealed class KategoriOzeti
    {
        // Sayfalardaki ortak kategori sırası; sonradan eklenen kategoriler sona gelir
        private static readonly string[] Siralama = { "Ekonomik", "Orta Sınıf", "SUV", "Lüks" };

        public KategoriOzeti(Kategori kategori, DateTime bugun)
        {
            Kategori = kategori;
            var araclar = kategori.Araclar;
            AracSayisi = araclar.Count;
            // Müsait: durumu uygun ve belgelerinin süresi dolmamış araçlar
            MusaitSayisi = araclar.Count(a => a.Durum == AracDurumu.Musait && a.PoliceDurumuHesapla(bugun) != PoliceDurumu.SuresiDoldu);
            EnDusukFiyat = araclar.Count == 0 ? null : araclar.Min(a => a.GunlukUcret);
            // Kartın fotoğrafı: kategorinin en yeni (eşitse en pahalı) aracı
            FotoPlaka = araclar.OrderByDescending(a => a.Yil).ThenByDescending(a => a.GunlukUcret).FirstOrDefault()?.Plaka;
        }

        public Kategori Kategori { get; }
        public int AracSayisi { get; }
        public int MusaitSayisi { get; }
        public decimal? EnDusukFiyat { get; }
        public string? FotoPlaka { get; }

        public string FiyatKurali => FiyatKuraliGetir(Kategori.Ad);
        public string SurucuSarti => KiralamaKurallari.SurucuSartiGetir(Kategori.Ad).Metin;

        /// <summary>Silinemiyorsa nedeni, silinebiliyorsa null.</summary>
        public string? SilmeEngeli => SilmeEngeliMetni(AracSayisi);

        internal static string? SilmeEngeliMetni(int aracSayisi) => aracSayisi == 0
            ? null
            : $"Bu kategoriye ait {aracSayisi} araç var. Önce araçları başka kategoriye taşıyın veya silin.";

        /// <summary>Kategori adına uygulanan fiyat kuralı (ör. "%10 indirimli"); hesaplayıcının kendi açıklamasından alınır.</summary>
        public static string FiyatKuraliGetir(string kategoriAdi) =>
            FiyatHesaplayiciFabrikasi.Olustur(kategoriAdi).Aciklama.Split(':', 2)[^1].Trim();

        /// <summary>Adı ortak sıraya göre konumlar (Ekonomik, Orta Sınıf, SUV, Lüks, diğerleri).</summary>
        public static int Sira(string kategoriAdi)
        {
            int i = Array.IndexOf(Siralama, kategoriAdi);
            return i < 0 ? int.MaxValue : i;
        }
    }
}
