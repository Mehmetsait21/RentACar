using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.Web.Pages
{
    /// <summary>Araç listesi: arama, kategori/durum/yakıt/vites süzgeçleri ve fiyata göre sıralama.</summary>
    public class AraclarModel : PageModel
    {
        private static readonly CultureInfo Tr = new("tr-TR");
        private readonly AracServisi _servis;

        public AraclarModel(AracServisi servis) => _servis = servis;

        [BindProperty(SupportsGet = true)] public string? Ara { get; set; }
        [BindProperty(SupportsGet = true)] public string? Kategori { get; set; }
        [BindProperty(SupportsGet = true)] public AracDurumu? Durum { get; set; }
        [BindProperty(SupportsGet = true)] public YakitTipi? Yakit { get; set; }
        [BindProperty(SupportsGet = true)] public VitesTipi? Vites { get; set; }
        [BindProperty(SupportsGet = true)] public string? Sirala { get; set; }

        public List<Arac> Araclar { get; private set; } = new();
        public List<string> KategoriAdlari { get; private set; } = new();
        public string? Hata { get; private set; }

        public void OnGet()
        {
            try
            {
                List<Arac> hepsi = _servis.Listele();
                KategoriAdlari = hepsi.Select(a => a.Kategori.Ad).Distinct().OrderBy(k => k).ToList();

                IEnumerable<Arac> sorgu = hepsi;

                if (!string.IsNullOrWhiteSpace(Ara))
                {
                    string aranan = Ara.Trim();
                    sorgu = sorgu.Where(a =>
                        Icerir(a.Plaka, aranan) || Icerir(a.Marka, aranan) ||
                        Icerir(a.Model, aranan) || Icerir(a.Kategori.Ad, aranan));
                }
                if (!string.IsNullOrWhiteSpace(Kategori))
                    sorgu = sorgu.Where(a => a.Kategori.Ad == Kategori);
                if (Durum.HasValue) sorgu = sorgu.Where(a => a.Durum == Durum.Value);
                if (Yakit.HasValue) sorgu = sorgu.Where(a => a.YakitTipi == Yakit.Value);
                if (Vites.HasValue) sorgu = sorgu.Where(a => a.VitesTipi == Vites.Value);

                sorgu = Sirala switch
                {
                    "ucret-artan" => sorgu.OrderBy(a => a.GunlukUcret),
                    "ucret-azalan" => sorgu.OrderByDescending(a => a.GunlukUcret),
                    "yil" => sorgu.OrderByDescending(a => a.Yil),
                    _ => sorgu.OrderBy(a => a.Marka).ThenBy(a => a.Model)
                };

                Araclar = sorgu.ToList();
            }
            catch (Exception ex)
            {
                Hata = "Araçlar yüklenirken bir hata oluştu: " + ex.Message;
            }
        }

        // Türkçe harflere duyarlı, büyük/küçük harf fark etmeyen arama
        private static bool Icerir(string metin, string aranan) =>
            Tr.CompareInfo.IndexOf(metin, aranan, CompareOptions.IgnoreCase) >= 0;
    }
}
