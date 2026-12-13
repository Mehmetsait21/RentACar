using Microsoft.AspNetCore.Mvc.RazorPages;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.Web.Pages
{
    /// <summary>Ana Sayfa: arama formu, öne çıkan araçlar, kategoriler ve filo özeti (7 kart).</summary>
    public class IndexModel : PageModel
    {
        private readonly AnaSayfaServisi _ozetServisi;
        private readonly AracServisi _aracServisi;

        public IndexModel(AnaSayfaServisi ozetServisi, AracServisi aracServisi)
        {
            _ozetServisi = ozetServisi;
            _aracServisi = aracServisi;
        }

        public sealed record KategoriKarti(string Ad, int AracSayisi, decimal EnDusukUcret);

        public AnaSayfaOzeti? Ozet { get; private set; }
        public List<Arac> Araclar { get; private set; } = new();
        public List<Arac> OneCikanlar { get; private set; } = new();
        public List<KategoriKarti> Kategoriler { get; private set; } = new();
        public string? Hata { get; private set; }

        public void OnGet()
        {
            try
            {
                Ozet = _ozetServisi.OzetGetir();
                Araclar = _aracServisi.Listele();

                // Öne çıkanlar: müsait araçlardan en yeni model yıllıları
                OneCikanlar = Araclar
                    .Where(a => a.Durum == AracDurumu.Musait)
                    .OrderByDescending(a => a.Yil)
                    .ThenByDescending(a => a.GunlukUcret)
                    .Take(6)
                    .ToList();

                Kategoriler = Araclar
                    .GroupBy(a => a.Kategori.Ad)
                    .Select(g => new KategoriKarti(g.Key, g.Count(), g.Min(a => a.GunlukUcret)))
                    .OrderBy(k => k.EnDusukUcret)
                    .ToList();
            }
            catch (Exception ex)
            {
                // Veritabanına ulaşılamazsa sayfa çökmez, Türkçe mesaj gösterilir
                Hata = "Bilgiler yüklenirken bir hata oluştu: " + ex.Message;
            }
        }
    }
}
