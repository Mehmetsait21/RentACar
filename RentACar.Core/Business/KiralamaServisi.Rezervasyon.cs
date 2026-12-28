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

    /// <summary>Geç iade edilmiş kiralamanın gecikme günü ve tahsil edilen gecikme ücreti.</summary>
    public sealed record IadeGecikmesi(int Gun, decimal Ucret);

    public partial class KiralamaServisi
    {
        /// <summary>Kiralama geç iade edildiyse gecikme günü ve ücreti; zamanında iade edildiyse ya da araç hâlâ müşterideyse null.</summary>
        public IadeGecikmesi? IadeGecikmesiGetir(Kiralama k)
        {
            if (k.TeslimTarihi is not DateTime teslim || teslim.Date <= k.BitisTarihi.Date) return null;
            // Ücret, detaydaki fiyat dökümünün "Gecikme ücreti" kalemidir; iki yerde farklı tutar yazmaz
            return new IadeGecikmesi((teslim.Date - k.BitisTarihi.Date).Days,
                KiralamaDokumuGetir(k.Id).TurToplami(KalemTuru.GecikmeUcreti));
        }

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
        /// Kampanya indirimi ve (varsa) gecikme ücreti kayıtlı tutarlardan satır olarak eklenir. Tüm tutarlar uygulamadaki hesaptan gelir.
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

            // Kampanya indirimi: kayıtlı indirim toplamından uzun dönem indirimi çıkarılır
            decimal kampanya = k.IndirimTutari - dokum.UzunDonemIndirimi;
            if (!string.IsNullOrWhiteSpace(k.KampanyaKodu) && kampanya > 0)
                dokum = dokum.Ekle(new FiyatKalemi(KalemTuru.KampanyaIndirimi, $"Kampanya ({k.KampanyaKodu})", -kampanya));

            // Kalemlerin toplamı her zaman kayıtlı tutarı versin: geç teslimde aradaki fark gecikme ücretidir
            decimal fark = k.ToplamUcret - dokum.Toplam;
            bool gecTeslim = k.TeslimTarihi is DateTime t && t.Date > k.BitisTarihi.Date;
            if (fark != 0)
                dokum = dokum.Ekle(gecTeslim && fark > 0
                    ? new FiyatKalemi(KalemTuru.GecikmeUcreti, "Gecikme ücreti", fark)
                    : fark < 0 && !string.IsNullOrWhiteSpace(k.KampanyaKodu)   // ör. LUKS3GUN: ücretsiz navigasyon
                    ? new FiyatKalemi(KalemTuru.KampanyaIndirimi, $"Kampanya ({k.KampanyaKodu})", fark)
                    : new FiyatKalemi(KalemTuru.FiyatFarki, "Kiralama anındaki fiyat farkı", fark));
            return dokum;
        }

        /// <summary>Kartta gösterilecek ek hizmet adları (kiralama anında seçilenler).</summary>
        public List<string> EkHizmetAdlari(int kiralamaId) =>
            _context.Set<KiralamaEkHizmet>().Include(e => e.EkHizmet)
                .Where(e => e.KiralamaId == kiralamaId).Select(e => e.EkHizmet.Ad).ToList();
    }
}
