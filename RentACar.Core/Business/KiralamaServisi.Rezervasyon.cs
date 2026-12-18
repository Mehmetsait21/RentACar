using Microsoft.EntityFrameworkCore;
using RentACar.Business.FiyatHesaplama;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>
    /// Müşterinin ekranda gördüğü rezervasyon durumu. Veritabanındaki KiralamaDurumu (Aktif/Tamamlandı/İptal) yetmediği için
    /// tarihlerden hesaplanır; şema değişmez.
    /// </summary>
    public enum GorunurDurum
    {
        TeslimBekliyor,   // onaylı, başlangıç tarihi henüz gelmedi
        Kullanimda,       // başlangıç geldi, iade tarihi geçmedi
        Gecikmis,         // iade tarihi geçti ama araç hâlâ teslim alınmadı
        Tamamlandi,
        Iptal
    }

    public partial class KiralamaServisi
    {
        /// <summary>
        /// Rezervasyonun görünür durumunu hesaplar. "Teslim edildi" = aracın müşteriye verildiği an (kiralama başlangıç günü);
        /// araç geri alınana (Tamamlandı) kadar iade tarihi geçerse "Gecikmiş" olur.
        /// </summary>
        public static GorunurDurum GorunurDurumuHesapla(Kiralama k, DateTime bugun)
        {
            if (k.Durum == KiralamaDurumu.Iptal) return GorunurDurum.Iptal;
            if (k.Durum == KiralamaDurumu.Tamamlandi) return GorunurDurum.Tamamlandi;
            if (k.BaslangicTarihi.Date > bugun.Date) return GorunurDurum.TeslimBekliyor;
            return k.BitisTarihi.Date < bugun.Date ? GorunurDurum.Gecikmis : GorunurDurum.Kullanimda;
        }

        /// <summary>Geri sayım metni: "Teslime 2 gün kaldı", "İadeye 1 gün kaldı", "3 gün gecikti". Tamamlanan/iptalde null.</summary>
        public static string? GeriSayimMetni(Kiralama k, DateTime bugun)
        {
            switch (GorunurDurumuHesapla(k, bugun))
            {
                case GorunurDurum.TeslimBekliyor:
                    int t = (k.BaslangicTarihi.Date - bugun.Date).Days;
                    return t == 0 ? "Teslim bugün" : $"Teslime {t} gün kaldı";
                case GorunurDurum.Kullanimda:
                    int i = (k.BitisTarihi.Date - bugun.Date).Days;
                    return i == 0 ? "İade bugün" : $"İadeye {i} gün kaldı";
                case GorunurDurum.Gecikmis:
                    return $"{(bugun.Date - k.BitisTarihi.Date).Days} gün gecikti";
                default:
                    return null;
            }
        }

        /// <summary>Başlamamış ve onaylı rezervasyon iptal edilebilir.</summary>
        public static bool IptalEdilebilirMi(Kiralama k, DateTime bugun) =>
            GorunurDurumuHesapla(k, bugun) == GorunurDurum.TeslimBekliyor;

        /// <summary>
        /// Kayıtlı bir kiralamanın fiyat dökümünü, kiralama anındaki bilgilerle (güvence, saklı ek hizmet fiyatları) yeniden kurar.
        /// Kampanya indirimi, kayıtlı toplamla aradaki farktan satır olarak eklenir. Tüm tutarlar uygulamadaki hesaptan gelir.
        /// </summary>
        public FiyatDokumu KiralamaDokumuGetir(int kiralamaId)
        {
            Kiralama k = _kiralamaRepo.Find(x => x.Id == kiralamaId, x => x.GuvencePaketi!, x => x.EkHizmetler).FirstOrDefault()
                         ?? throw new IsKuraliException("Rezervasyon bulunamadı.");
            _context.Set<KiralamaEkHizmet>().Include(e => e.EkHizmet).Where(e => e.KiralamaId == kiralamaId).Load();

            Arac arac = AraciKategorisiyleGetir(k.AracId);
            var ekler = k.EkHizmetler
                .Select(e => new EkHizmet { Id = e.EkHizmetId, Ad = e.EkHizmet.Ad, GunlukUcret = e.GunlukUcret })
                .ToList();

            FiyatDokumu dokum = FiyatDokumuFabrikasi.Hesapla(new FiyatTalebi
            {
                Arac = arac,
                GunSayisi = k.GunSayisi,
                Guvence = k.GuvencePaketi,
                EkHizmetler = ekler
            });

            decimal fark = dokum.Toplam - k.ToplamUcret;
            if (!string.IsNullOrWhiteSpace(k.KampanyaKodu) && fark > 0)
                dokum = dokum.Ekle(new FiyatKalemi(KalemTuru.KampanyaIndirimi, $"Kampanya ({k.KampanyaKodu})", -fark));
            return dokum;
        }

        /// <summary>Kartta gösterilecek ek hizmet adları (kiralama anında seçilenler).</summary>
        public List<string> EkHizmetAdlari(int kiralamaId) =>
            _context.Set<KiralamaEkHizmet>().Include(e => e.EkHizmet)
                .Where(e => e.KiralamaId == kiralamaId).Select(e => e.EkHizmet.Ad).ToList();
    }
}
