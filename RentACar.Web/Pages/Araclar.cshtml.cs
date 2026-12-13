using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.Web.Pages
{
    /// <summary>
    /// Araç listesi. Alış/dönüş tarihi verilirse sadece o tarihlerde MÜSAİT araçlar gelir;
    /// verilmezse tüm filo listelenir. Ayrıca arama, kategori, yakıt, vites süzgeçleri ve sıralama vardır.
    /// </summary>
    public class AraclarModel : PageModel
    {
        private static readonly CultureInfo Tr = new("tr-TR");
        private readonly AracServisi _servis;

        public AraclarModel(AracServisi servis) => _servis = servis;

        [BindProperty(SupportsGet = true)] public DateTime? Baslangic { get; set; }
        [BindProperty(SupportsGet = true)] public DateTime? Bitis { get; set; }
        [BindProperty(SupportsGet = true)] public string? Ara { get; set; }
        [BindProperty(SupportsGet = true)] public string? Kategori { get; set; }
        [BindProperty(SupportsGet = true)] public YakitTipi? Yakit { get; set; }
        [BindProperty(SupportsGet = true)] public VitesTipi? Vites { get; set; }
        [BindProperty(SupportsGet = true)] public string? Sirala { get; set; }

        public List<Arac> Araclar { get; private set; } = new();
        public List<string> KategoriAdlari { get; private set; } = new();
        public bool TarihModu => Baslangic.HasValue && Bitis.HasValue && Uyari == null;
        public string? Uyari { get; private set; }
        public string? Hata { get; private set; }

        public void OnGet()
        {
            try
            {
                List<Arac> hepsi = _servis.Listele();
                KategoriAdlari = hepsi.Select(a => a.Kategori.Ad).Distinct().OrderBy(k => k).ToList();

                IEnumerable<Arac> sorgu;
                if (Baslangic.HasValue && Bitis.HasValue)
                {
                    try
                    {
                        // O tarihlerde başka bir kiralamayla çakışmayan, bakımda olmayan araçlar
                        sorgu = _servis.MusaitAraclariListele(Baslangic.Value, Bitis.Value, Kategori);
                    }
                    catch (IsKuraliException ex)
                    {
                        // Geçmiş tarih gibi durumlarda uyarı gösterilir, tüm filo listelenir
                        Uyari = ex.Message;
                        sorgu = hepsi;
                    }
                }
                else
                {
                    sorgu = hepsi;
                    if (!string.IsNullOrWhiteSpace(Kategori))
                        sorgu = sorgu.Where(a => a.Kategori.Ad == Kategori);
                }

                if (!string.IsNullOrWhiteSpace(Ara))
                {
                    string aranan = Ara.Trim();
                    sorgu = sorgu.Where(a => Icerir(a.Marka, aranan) || Icerir(a.Model, aranan) || Icerir(a.Kategori.Ad, aranan));
                }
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
