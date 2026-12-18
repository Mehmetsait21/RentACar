using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RentACar.Business;
using RentACar.Entities;
using RentACar.Business.Vitrin;
using RentACar.Web.Veri;

namespace RentACar.Web.Pages
{
    /// <summary>"Rezervasyon Talebi Gönder" formundaki alanlar. Bu bilgiler hiçbir yere kaydedilmez veya gönderilmez (demo).</summary>
    public class TalepFormu
    {
        [Required(ErrorMessage = "Lütfen adınızı ve soyadınızı yazın.")]
        [StringLength(80, MinimumLength = 3, ErrorMessage = "Ad soyad en az 3 karakter olmalıdır.")]
        public string? AdSoyad { get; set; }

        [Required(ErrorMessage = "Lütfen telefon numaranızı yazın.")]
        [RegularExpression(@"^[0-9 ()+\-]{10,18}$", ErrorMessage = "Geçerli bir telefon numarası yazın (ör. 0532 000 00 00).")]
        public string? Telefon { get; set; }

        [Required(ErrorMessage = "Lütfen e-posta adresinizi yazın.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yazın.")]
        public string? Eposta { get; set; }
    }

    /// <summary>
    /// Araç detayı ve rezervasyon talebi. Tarih ve ek hizmet seçilince fiyat özeti sayfa yenilenmeden güncellenir;
    /// araç ücretini KiralamaServisi üzerinden IFiyatHesaplayici hesaplar, ek hizmetler günlük ücret x gün olarak eklenir.
    /// </summary>
    public class AracDetayModel : PageModel
    {
        private readonly AracServisi _aracServisi;
        private readonly KiralamaServisi _kiralamaServisi;
        private readonly VeriDeposu _veri;

        public AracDetayModel(AracServisi aracServisi, KiralamaServisi kiralamaServisi, VeriDeposu veri)
        {
            _aracServisi = aracServisi;
            _kiralamaServisi = kiralamaServisi;
            _veri = veri;
        }

        // Hero kutusundan taşınan bilgiler
        [BindProperty(SupportsGet = true)] public string? AlisSube { get; set; }
        [BindProperty(SupportsGet = true)] public string? DonusSube { get; set; }
        [BindProperty(SupportsGet = true)] public string? AlisSaati { get; set; }
        [BindProperty(SupportsGet = true)] public string? DonusSaati { get; set; }
        [BindProperty(SupportsGet = true)] public int? SurucuYasi { get; set; }
        [BindProperty(SupportsGet = true)] public DateTime? Baslangic { get; set; }
        [BindProperty(SupportsGet = true)] public DateTime? Bitis { get; set; }

        // Talep formunun gizli alanları: seçilen ek hizmetler (virgülle ayrılmış kimlikler)
        [BindProperty] public string? Hizmetler { get; set; }
        [BindProperty] public TalepFormu Talep { get; set; } = new();

        public Arac Arac { get; private set; } = null!;
        public IReadOnlyList<WebEkHizmet> EkHizmetler => _veri.EkHizmetler;
        public Sube? AlisSubesi => _veri.SubeBul(AlisSube);
        public Sube? DonusSubesi => _veri.SubeBul(string.IsNullOrEmpty(DonusSube) ? AlisSube : DonusSube);

        /// <summary>Talep gönderildiyse gösterilen demo onay metni.</summary>
        public string? OnayMesaji { get; private set; }

        public IActionResult OnGet(int id)
        {
            if (!AraciYukle(id)) return NotFound();
            VarsayilanTarihler();
            return Page();
        }

        /// <summary>Talep formu: bilgiler doğrulanır, sadece onay mesajı gösterilir. Hiçbir şey kaydedilmez.</summary>
        public IActionResult OnPostTalep(int id)
        {
            if (!AraciYukle(id)) return NotFound();
            VarsayilanTarihler();

            // Sadece form alanları doğrulanır (diğer bağlanan alanlar hata sayılmaz)
            foreach (var anahtar in ModelState.Keys.Where(k => !k.StartsWith("Talep.")).ToList())
                ModelState.Remove(anahtar);

            if (!ModelState.IsValid)
                return Page();

            string ozet = string.Empty;
            try
            {
                var hesap = Hesapla(id, Baslangic!.Value, Bitis!.Value, Hizmetler);
                ozet = $" {hesap.GunSayisi} günlük kiralama için tahmini toplam: {Bicim.Para(hesap.GenelToplam)}.";
            }
            catch (Exception ex) when (ex is IsKuraliException || ex is ArgumentException)
            {
                ozet = " (" + ex.Message + ")";
            }

            OnayMesaji = $"Teşekkürler {Talep.AdSoyad}! Bu bir demo site olduğu için talebiniz kaydedilmedi ve kimseye iletilmedi.{ozet}";
            ModelState.Clear();
            Talep = new TalepFormu();
            return Page();
        }

        /// <summary>Canlı fiyat özeti: JavaScript bu adresi çağırır ve JSON alır.</summary>
        public JsonResult OnGetFiyat(int id, DateTime baslangic, DateTime bitis, string? hizmetler)
        {
            try
            {
                var h = Hesapla(id, baslangic, bitis, hizmetler);
                var o = h.Ozet;
                bool musait = _aracServisi.MusaitMi(id, baslangic, bitis);

                return new JsonResult(new
                {
                    ok = true,
                    musait,
                    gunSayisi = o.GunSayisi,
                    gunlukUcret = Bicim.Para(o.GunlukUcret),
                    araTutar = Bicim.Para(o.AraTutar),
                    kategoriAciklama = o.KategoriAciklama,
                    kategoriFarki = o.KategoriFarki == 0
                        ? "Standart fiyat"
                        : (o.KategoriFarki > 0 ? "+" : "") + Bicim.Para(o.KategoriFarki),
                    kategoriIndirim = o.KategoriFarki < 0,
                    uzunDonem = o.UzunDonemUygulandi
                        ? "-" + Bicim.Para(o.UzunDonemIndirimi)
                        : "Yok (7 günden uzun kiralamalarda %10)",
                    uzunDonemVar = o.UzunDonemUygulandi,
                    aracToplam = Bicim.Para(o.Toplam),
                    hizmetSatirlari = h.Hizmetler.Select(x => new { ad = x.Ad, tutar = Bicim.Para(x.GunlukUcret * o.GunSayisi), detay = $"{Bicim.Para(x.GunlukUcret)} x {o.GunSayisi} gün" }),
                    toplam = Bicim.Para(h.GenelToplam)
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

        // Araç ücreti (IFiyatHesaplayici) + seçilen ek hizmetlerin günlük ücreti x gün sayısı
        private (Business.FiyatHesaplama.FiyatOzeti Ozet, List<WebEkHizmet> Hizmetler, decimal GenelToplam, int GunSayisi) Hesapla(
            int aracId, DateTime baslangic, DateTime bitis, string? hizmetKimlikleri)
        {
            var ozet = _kiralamaServisi.FiyatOzetiHesapla(aracId, baslangic, bitis);

            var secilen = (hizmetKimlikleri ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(kimlik => _veri.EkHizmetler.FirstOrDefault(x => x.Id == kimlik))
                .Where(x => x != null)
                .Select(x => x!)
                .DistinctBy(x => x.Id)
                .ToList();

            decimal toplam = ozet.Toplam + secilen.Sum(x => x.GunlukUcret * ozet.GunSayisi);
            return (ozet, secilen, toplam, ozet.GunSayisi);
        }

        private bool AraciYukle(int id)
        {
            Arac? arac = _aracServisi.Getir(id);
            if (arac == null) return false;
            Arac = arac;
            return true;
        }

        private void VarsayilanTarihler()
        {
            Baslangic ??= DateTime.Today;
            Bitis ??= Baslangic.Value.AddDays(3);
        }
    }
}
