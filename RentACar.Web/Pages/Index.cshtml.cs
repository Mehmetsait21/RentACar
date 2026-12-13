using Microsoft.AspNetCore.Mvc.RazorPages;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.Web.Pages
{
    /// <summary>Ana Sayfa: hero arama kutusu, öne çıkan araçlar ve kategoriler (sadece okuma).</summary>
    public class IndexModel : PageModel
    {
        private readonly AracServisi _aracServisi;

        public IndexModel(AracServisi aracServisi) => _aracServisi = aracServisi;

        public sealed record KategoriKarti(string Ad, int AracSayisi, decimal EnDusukUcret);

        public List<Arac> OneCikanlar { get; private set; } = new();
        public List<KategoriKarti> Kategoriler { get; private set; } = new();
        public string? Hata { get; private set; }

        public void OnGet()
        {
            try
            {
                List<Arac> araclar = _aracServisi.Listele();

                // Öne çıkanlar: bakımda olmayan araçlardan en yeni model yıllıları
                OneCikanlar = araclar
                    .Where(a => a.Durum != AracDurumu.Bakimda)
                    .OrderByDescending(a => a.Yil)
                    .ThenByDescending(a => a.GunlukUcret)
                    .Take(6)
                    .ToList();

                Kategoriler = araclar
                    .GroupBy(a => a.Kategori.Ad)
                    .Select(g => new KategoriKarti(g.Key, g.Count(), g.Min(a => a.GunlukUcret)))
                    .OrderBy(k => k.EnDusukUcret)
                    .ToList();
            }
            catch (Exception ex)
            {
                // Veritabanına ulaşılamazsa sayfa çökmez, Türkçe mesaj gösterilir
                Hata = "Araçlar yüklenirken bir hata oluştu: " + ex.Message;
            }
        }
    }
}
