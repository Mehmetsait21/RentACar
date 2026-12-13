using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RentACar.Business;
using RentACar.Business.FiyatHesaplama;
using RentACar.Entities;

namespace RentACar.Web.Pages
{
    /// <summary>
    /// Fiyat hesaplama: araç ve tarihler seçilince fiyat özeti gösterilir.
    /// Hesabı KiralamaServisi üzerinden IFiyatHesaplayici yapar (masaüstüyle aynı kural).
    /// </summary>
    public class FiyatHesaplaModel : PageModel
    {
        private readonly AracServisi _aracServisi;
        private readonly KiralamaServisi _kiralamaServisi;

        public FiyatHesaplaModel(AracServisi aracServisi, KiralamaServisi kiralamaServisi)
        {
            _aracServisi = aracServisi;
            _kiralamaServisi = kiralamaServisi;
        }

        [BindProperty(SupportsGet = true)] public int? AracId { get; set; }
        [BindProperty(SupportsGet = true)] public DateTime? Baslangic { get; set; }
        [BindProperty(SupportsGet = true)] public DateTime? Bitis { get; set; }

        public List<Arac> Araclar { get; private set; } = new();
        public Arac? SeciliArac { get; private set; }
        public FiyatOzeti? Ozet { get; private set; }
        public string? Uyari { get; private set; }

        public void OnGet()
        {
            try
            {
                Araclar = _aracServisi.Listele();

                // Tarihler boşsa makul varsayılanlar: bugün - 3 gün sonrası
                Baslangic ??= DateTime.Today;
                Bitis ??= Baslangic.Value.AddDays(3);

                if (AracId is not int aracId)
                    return;

                SeciliArac = Araclar.FirstOrDefault(a => a.Id == aracId);
                Ozet = _kiralamaServisi.FiyatOzetiHesapla(aracId, Baslangic.Value, Bitis.Value);
            }
            catch (Exception ex) when (ex is IsKuraliException || ex is ArgumentException)
            {
                // Geçmiş tarih, bitiş < başlangıç gibi kural ihlalleri kullanıcıya yazılır
                Uyari = ex.Message;
            }
            catch (Exception ex)
            {
                Uyari = "Fiyat hesaplanırken beklenmeyen bir hata oluştu: " + ex.Message;
            }
        }
    }
}
