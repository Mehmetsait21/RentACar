using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RentACar.Business.Vitrin;
using RentACar.Web.Veri;

namespace RentACar.Web.Pages
{
    /// <summary>Tek bir kampanyanın detay sayfası (içerik Data/kampanyalar.json dosyasından gelir).</summary>
    public class KampanyaModel : PageModel
    {
        private readonly VeriDeposu _veri;

        public KampanyaModel(VeriDeposu veri) => _veri = veri;

        public Kampanya Kampanya { get; private set; } = null!;
        public IReadOnlyList<Kampanya> Digerleri => _veri.Kampanyalar.Where(k => k.Id != Kampanya.Id).ToList();

        public IActionResult OnGet(string id)
        {
            Kampanya? k = _veri.KampanyaBul(id);
            if (k == null)
                return NotFound();

            Kampanya = k;
            return Page();
        }
    }
}
