using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.Web.Pages
{
    /// <summary>
    /// Araç detayı. Tarih seçilince fiyat özeti sayfa yenilenmeden (JavaScript ile) güncellenir;
    /// hesabı KiralamaServisi üzerinden IFiyatHesaplayici yapar.
    /// </summary>
    public class AracDetayModel : PageModel
    {
        private readonly AracServisi _aracServisi;
        private readonly KiralamaServisi _kiralamaServisi;

        public AracDetayModel(AracServisi aracServisi, KiralamaServisi kiralamaServisi)
        {
            _aracServisi = aracServisi;
            _kiralamaServisi = kiralamaServisi;
        }

        [BindProperty(SupportsGet = true)] public DateTime? Baslangic { get; set; }
        [BindProperty(SupportsGet = true)] public DateTime? Bitis { get; set; }

        public Arac Arac { get; private set; } = null!;

        public IActionResult OnGet(int id)
        {
            Arac? arac = _aracServisi.Getir(id);
            if (arac == null)
                return NotFound();

            Arac = arac;
            Baslangic ??= DateTime.Today;
            Bitis ??= Baslangic.Value.AddDays(3);
            return Page();
        }

        /// <summary>Canlı fiyat özeti: JavaScript bu adresi çağırır ve JSON alır.</summary>
        public JsonResult OnGetFiyat(int id, DateTime baslangic, DateTime bitis)
        {
            try
            {
                var ozet = _kiralamaServisi.FiyatOzetiHesapla(id, baslangic, bitis);
                bool musait = _aracServisi.MusaitMi(id, baslangic, bitis);

                return new JsonResult(new
                {
                    ok = true,
                    musait,
                    gunSayisi = ozet.GunSayisi,
                    gunlukUcret = Bicim.Para(ozet.GunlukUcret),
                    araTutar = Bicim.Para(ozet.AraTutar),
                    kategoriAciklama = ozet.KategoriAciklama,
                    kategoriFarki = ozet.KategoriFarki == 0
                        ? "Standart fiyat"
                        : (ozet.KategoriFarki > 0 ? "+" : "") + Bicim.Para(ozet.KategoriFarki),
                    kategoriIndirim = ozet.KategoriFarki < 0,
                    uzunDonem = ozet.UzunDonemUygulandi
                        ? "-" + Bicim.Para(ozet.UzunDonemIndirimi)
                        : "Yok (7 günden uzun kiralamalarda %10)",
                    uzunDonemVar = ozet.UzunDonemUygulandi,
                    toplam = Bicim.Para(ozet.Toplam)
                });
            }
            catch (Exception ex) when (ex is IsKuraliException || ex is ArgumentException)
            {
                // Geçmiş tarih, bitiş < başlangıç gibi durumlar kullanıcıya Türkçe iletilir
                return new JsonResult(new { ok = false, hata = ex.Message });
            }
            catch (Exception)
            {
                return new JsonResult(new { ok = false, hata = "Fiyat hesaplanırken beklenmeyen bir hata oluştu." });
            }
        }
    }
}
