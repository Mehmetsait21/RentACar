using Microsoft.AspNetCore.Mvc.RazorPages;
using RentACar.Business;

namespace RentACar.Web.Pages
{
    /// <summary>Ana Sayfa: masaüstü uygulamadaki 7 özet kart.</summary>
    public class IndexModel : PageModel
    {
        private readonly AnaSayfaServisi _servis;

        public IndexModel(AnaSayfaServisi servis) => _servis = servis;

        public AnaSayfaOzeti Ozet { get; private set; } = null!;
        public string? Hata { get; private set; }

        public void OnGet()
        {
            try
            {
                Ozet = _servis.OzetGetir();
            }
            catch (Exception ex)
            {
                // Veritabanına ulaşılamazsa sayfa çökmez, Türkçe mesaj gösterilir
                Hata = "Özet bilgileri yüklenirken bir hata oluştu: " + ex.Message;
            }
        }
    }
}
