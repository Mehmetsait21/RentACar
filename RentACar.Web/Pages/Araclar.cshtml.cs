using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RentACar.Business;
using RentACar.Entities;
using RentACar.Business.Vitrin;
using RentACar.Web.Veri;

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

        private readonly VeriDeposu _veri;

        public AraclarModel(AracServisi servis, VeriDeposu veri)
        {
            _servis = servis;
            _veri = veri;
        }

        // Hero rezervasyon kutusundan gelen bilgiler
        [BindProperty(SupportsGet = true)] public string? AlisSube { get; set; }
        [BindProperty(SupportsGet = true)] public string? DonusSube { get; set; }
        [BindProperty(SupportsGet = true)] public string? AlisSaati { get; set; }
        [BindProperty(SupportsGet = true)] public string? DonusSaati { get; set; }
        [BindProperty(SupportsGet = true)] public int? SurucuYasi { get; set; }

        /// <summary>Linklere taşınacak rezervasyon bilgisi (şube, tarih, saat, yaş).</summary>
        public RezervasyonBilgisi Rez => new()
        {
            AlisSube = AlisSube,
            DonusSube = DonusSube,
            AlisSaati = AlisSaati,
            DonusSaati = DonusSaati,
            SurucuYasi = SurucuYasi,
            Baslangic = Baslangic,
            Bitis = Bitis
        };

        public Sube? AlisSubesi => _veri.SubeBul(AlisSube);
        public Sube? DonusSubesi => _veri.SubeBul(string.IsNullOrEmpty(DonusSube) ? AlisSube : DonusSube);
        public string? YasUyarisi { get; private set; }
        public string? SaatUyarisi { get; private set; }

        [BindProperty(SupportsGet = true)] public DateTime? Baslangic { get; set; }
        [BindProperty(SupportsGet = true)] public DateTime? Bitis { get; set; }
        [BindProperty(SupportsGet = true)] public string? Ara { get; set; }
        [BindProperty(SupportsGet = true)] public string? Kategori { get; set; }
        [BindProperty(SupportsGet = true)] public YakitTipi? Yakit { get; set; }
        [BindProperty(SupportsGet = true)] public VitesTipi? Vites { get; set; }
        [BindProperty(SupportsGet = true)] public string? Sirala { get; set; }
        [BindProperty(SupportsGet = true)] public decimal? FiyatMin { get; set; }
        [BindProperty(SupportsGet = true)] public decimal? FiyatMax { get; set; }

        /// <summary>Filodaki en düşük ve en yüksek günlük ücret (fiyat aralığı alanlarında ipucu olarak gösterilir).</summary>
        public (decimal Min, decimal Max) FiloFiyatAraligi { get; private set; }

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
                if (hepsi.Count > 0)
                    FiloFiyatAraligi = (hepsi.Min(a => a.GunlukUcret), hepsi.Max(a => a.GunlukUcret));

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

                // Sürücü yaşı kuralları (Kiralama Koşulları sayfasıyla aynı): en az 21, lüks araçlarda en az 25
                if (SurucuYasi.HasValue)
                {
                    if (SurucuYasi < RezervasyonBilgisi.EnDusukYas)
                    {
                        YasUyarisi = $"Araç kiralamak için en az {RezervasyonBilgisi.EnDusukYas} yaşında olmanız gerekir.";
                        sorgu = Enumerable.Empty<Arac>();
                    }
                    else if (SurucuYasi < RezervasyonBilgisi.LuksEnDusukYas)
                    {
                        YasUyarisi = $"Lüks kategorideki araçlar için en az {RezervasyonBilgisi.LuksEnDusukYas} yaşında olmanız gerekir; bu araçlar listelenmedi.";
                        sorgu = sorgu.Where(a => a.Kategori.Ad != "Lüks");
                    }
                }

                // Aynı gün teslimde dönüş saati alış saatinden önce olamaz
                if (Baslangic.HasValue && Bitis.HasValue && Baslangic.Value.Date == Bitis.Value.Date
                    && !string.IsNullOrEmpty(AlisSaati) && !string.IsNullOrEmpty(DonusSaati)
                    && string.CompareOrdinal(DonusSaati, AlisSaati) < 0)
                {
                    SaatUyarisi = "Aynı gün içinde dönüş saati, alış saatinden önce olamaz.";
                }

                if (!string.IsNullOrWhiteSpace(Ara))
                {
                    string aranan = Ara.Trim();
                    sorgu = sorgu.Where(a => Icerir(a.Marka, aranan) || Icerir(a.Model, aranan) || Icerir(a.Kategori.Ad, aranan));
                }
                if (Yakit.HasValue) sorgu = sorgu.Where(a => a.YakitTipi == Yakit.Value);
                if (FiyatMin.HasValue) sorgu = sorgu.Where(a => a.GunlukUcret >= FiyatMin.Value);
                if (FiyatMax.HasValue) sorgu = sorgu.Where(a => a.GunlukUcret <= FiyatMax.Value);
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
