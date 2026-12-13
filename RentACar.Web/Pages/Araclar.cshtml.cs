using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.Web.Pages
{
    /// <summary>Araç listesi: plaka, marka, model veya kategoriye göre aranabilir; duruma göre süzülebilir.</summary>
    public class AraclarModel : PageModel
    {
        private static readonly CultureInfo Tr = new("tr-TR");
        private readonly AracServisi _servis;

        public AraclarModel(AracServisi servis) => _servis = servis;

        [BindProperty(SupportsGet = true)] public string? Ara { get; set; }
        [BindProperty(SupportsGet = true)] public AracDurumu? Durum { get; set; }

        public List<Arac> Araclar { get; private set; } = new();
        public string? Hata { get; private set; }

        public void OnGet()
        {
            try
            {
                IEnumerable<Arac> sorgu = _servis.Listele();

                if (!string.IsNullOrWhiteSpace(Ara))
                {
                    string aranan = Ara.Trim();
                    sorgu = sorgu.Where(a =>
                        Icerir(a.Plaka, aranan) || Icerir(a.Marka, aranan) ||
                        Icerir(a.Model, aranan) || Icerir(a.Kategori.Ad, aranan));
                }
                if (Durum.HasValue)
                    sorgu = sorgu.Where(a => a.Durum == Durum.Value);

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
