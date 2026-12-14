using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RentACar.Business;
using RentACar.Business.Oneri;

namespace RentACar.Web.Pages
{
    /// <summary>
    /// Akıllı Asistan: ziyaretçi ihtiyacını yazar, masaüstüyle AYNI öneri servisi araç önerir.
    /// Form POST ile gönderilir; böylece sayfa yenilenince yapay zekâ boş yere tekrar çağrılmaz.
    /// </summary>
    public class AkilliAsistanModel : PageModel
    {
        private readonly AracServisi _aracServisi;
        private readonly IAracOneriServisi _oneriServisi;
        private readonly ILogger<AkilliAsistanModel> _log;

        public AkilliAsistanModel(AracServisi aracServisi, IAracOneriServisi oneriServisi,
            ILogger<AkilliAsistanModel> log)
        {
            _aracServisi = aracServisi;
            _oneriServisi = oneriServisi;
            _log = log;
        }

        [BindProperty] public string? Istek { get; set; }
        [BindProperty] public DateTime? Baslangic { get; set; }
        [BindProperty] public DateTime? Bitis { get; set; }

        public OneriSonucu? Sonuc { get; private set; }
        public string? Uyari { get; private set; }

        public void OnGet() => VarsayilanTarihler();

        public async Task OnPostAsync(CancellationToken iptal)
        {
            VarsayilanTarihler();
            try
            {
                var istek = new OneriIstegi(Istek?.Trim() ?? string.Empty, Baslangic!.Value, Bitis!.Value);
                var araclar = _aracServisi.MusaitAraclariListele(istek.Baslangic, istek.Bitis);
                Sonuc = await _oneriServisi.OnerAsync(istek, araclar, iptal);
            }
            catch (Exception ex) when (ex is IsKuraliException || ex is ArgumentException)
            {
                Uyari = ex.Message;
            }
            catch (Exception ex) when (!iptal.IsCancellationRequested)
            {
                _log.LogError(ex, "Araç önerisi alınamadı.");
                Uyari = "Öneri alınırken beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.";
            }
        }

        private void VarsayilanTarihler()
        {
            Baslangic ??= DateTime.Today;
            Bitis ??= Baslangic.Value.AddDays(3);
        }
    }
}
