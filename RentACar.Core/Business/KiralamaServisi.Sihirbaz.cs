using Microsoft.EntityFrameworkCore;
using RentACar.Business.FiyatHesaplama;
using RentACar.Business.Odemeler;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>Kiralama sihirbazından gelen tam kiralama isteği.</summary>
    public sealed class KiralamaIstegi
    {
        public required int MusteriId { get; init; }
        public required int AracId { get; init; }
        public required DateTime Baslangic { get; init; }
        public required DateTime Bitis { get; init; }
        public int? GuvencePaketiId { get; init; }
        public IReadOnlyList<int> EkHizmetIdleri { get; init; } = Array.Empty<int>();
        public string? KampanyaKodu { get; init; }
        public string? AlisSubesi { get; init; }
        public string? IadeSubesi { get; init; }
    }

    // KiralamaServisi'nin ikinci parçası: sihirbazın kullandığı fiyat dökümü ve tam kiralama başlatma
    public partial class KiralamaServisi
    {
        /// <summary>
        /// Fiyat dökümünü hesaplar (kaydetmez). Tarih, güvence, ek hizmet ve kampanya kodu geçersizse IsKuraliException fırlatır.
        /// Kampanya kodu boşsa kampanya uygulanmaz. Müşteri/araç kuralları burada değil, kiralama başlatılırken denetlenir.
        /// </summary>
        public FiyatDokumu FiyatDokumuHesapla(int aracId, DateTime baslangic, DateTime bitis,
            int? guvencePaketiId = null, IEnumerable<int>? ekHizmetIdleri = null, string? kampanyaKodu = null)
        {
            TarihleriKontrolEt(baslangic, bitis);
            Arac arac = AraciKategorisiyleGetir(aracId);

            KampanyaSonucu? kampanya = string.IsNullOrWhiteSpace(kampanyaKodu)
                ? null
                : KampanyaKoduDogrulayici.Dogrula(kampanyaKodu, arac, baslangic, bitis, DateTime.Today);

            return FiyatDokumuFabrikasi.Hesapla(new FiyatTalebi
            {
                Arac = arac,
                GunSayisi = GunSayisi(baslangic, bitis),
                Guvence = guvencePaketiId is int gid ? GuvenceGetir(gid) : null,
                EkHizmetler = EkHizmetleriGetir(ekHizmetIdleri),
                Kampanya = kampanya
            });
        }

        public static int GunSayisi(DateTime baslangic, DateTime bitis) =>
            new Kiralama { BaslangicTarihi = baslangic.Date, BitisTarihi = bitis.Date }.GunSayisi;

        private GuvencePaketi GuvenceGetir(int id) =>
            _context.Set<GuvencePaketi>().Find(id) ?? throw new IsKuraliException("Güvence paketi bulunamadı.");

        private List<EkHizmet> EkHizmetleriGetir(IEnumerable<int>? idler)
        {
            var liste = idler?.Distinct().ToList() ?? new List<int>();
            if (liste.Count == 0) return new List<EkHizmet>();
            var bulunan = _context.Set<EkHizmet>().Where(h => liste.Contains(h.Id)).ToList();
            if (bulunan.Count != liste.Count)
                throw new IsKuraliException("Seçilen ek hizmetlerden biri bulunamadı.");
            return bulunan;
        }

        /// <summary>
        /// Aracın bu tarihlerde kiralanıp kiralanamayacağını denetler (bakım, poliçe, tarih çakışması).
        /// Çakışma, aracın Durum alanına değil aktif kiralamaların TARİH ARALIKLARINA bakılarak bulunur.
        /// </summary>
        public void AracKiralanabilirMi(Arac arac, DateTime baslangic, DateTime bitis)
        {
            if (arac.Durum == AracDurumu.Bakimda)
                throw new IsKuraliException($"{arac} bakımda olduğu için kiralanamaz.");

            KiralamaKurallari.PoliceKontrol(arac, baslangic, bitis);

            // İki aralık çakışır: mevcut başlangıç <= yeni bitiş VE yeni başlangıç <= mevcut bitiş
            DateTime yeniBaslangic = baslangic.Date;
            DateTime yeniBitis = bitis.Date;
            bool cakismaVar = _kiralamaRepo.Find(k =>
                    k.AracId == arac.Id &&
                    k.Durum == KiralamaDurumu.Aktif &&
                    k.BaslangicTarihi <= yeniBitis &&
                    yeniBaslangic <= k.BitisTarihi)
                .Any();
            if (cakismaVar)
                throw new IsKuraliException("Bu araç seçilen tarihlerde başka bir kiralamada.");
        }

        /// <summary>
        /// Tam kiralama: tüm kurallar denetlenir, fiyat dökümü hesaplanır, kiralama + ek hizmet satırları +
        /// rezervasyon numarası tek transaction'da kaydedilir.
        /// Ödeme yöntemi verilirse toplam tutar hemen tahsil edilir ve ödeme kaydı kiralamayla birlikte yazılır;
        /// tahsil edilemezse (ör. kart reddi) ne kiralama ne ödeme kaydı oluşur.
        /// </summary>
        public Kiralama KiralamaBaslat(KiralamaIstegi istek, IOdemeYontemi? odemeYontemi = null)
        {
            // 1) Tarihler mantıklı mı?
            TarihleriKontrolEt(istek.Baslangic, istek.Bitis);

            // 2) Araç: bakım, poliçe ve tarih çakışması
            Arac arac = AraciKategorisiyleGetir(istek.AracId);
            AracKiralanabilirMi(arac, istek.Baslangic, istek.Bitis);

            // 3) Sürücü: yaş ve ehliyet süresi (kategoriye göre)
            Musteri musteri = KayitGetir(_musteriRepo, istek.MusteriId, "Müşteri");
            KiralamaKurallari.SurucuKontrol(musteri, arac.Kategori.Ad, istek.Baslangic);

            // 4) Fiyat dökümü (kampanya kodu koşulları burada denetlenir)
            FiyatDokumu dokum = FiyatDokumuHesapla(istek.AracId, istek.Baslangic, istek.Bitis,
                istek.GuvencePaketiId, istek.EkHizmetIdleri, istek.KampanyaKodu);

            var kiralama = new Kiralama
            {
                AracId = arac.Id,
                MusteriId = musteri.Id,
                BaslangicTarihi = istek.Baslangic.Date,
                BitisTarihi = istek.Bitis.Date,
                Durum = KiralamaDurumu.Aktif,
                GuvencePaketiId = istek.GuvencePaketiId,
                AlisSubesi = istek.AlisSubesi,
                IadeSubesi = string.IsNullOrWhiteSpace(istek.IadeSubesi) ? istek.AlisSubesi : istek.IadeSubesi,
                KampanyaKodu = string.IsNullOrWhiteSpace(istek.KampanyaKodu) ? null : istek.KampanyaKodu.Trim().ToUpperInvariant(),
                IndirimTutari = dokum.IndirimToplami,
                AlisKm = arac.Kilometre,
                ToplamUcret = dokum.Toplam
            };

            // Ek hizmetler: çoka-çok ara tablo satırları; kiralama anındaki günlük ücret saklanır
            foreach (EkHizmet h in EkHizmetleriGetir(istek.EkHizmetIdleri))
                kiralama.EkHizmetler.Add(new KiralamaEkHizmet { EkHizmetId = h.Id, GunlukUcret = h.GunlukUcret });

            // 5) Ödeme: bütün kurallar geçtikten sonra, kayıttan önce tahsil edilir. Yalnızca tutar, tarih ve tip saklanır
            if (odemeYontemi != null)
            {
                odemeYontemi.TahsilEt(dokum.Toplam);
                kiralama.Odemeler.Add(new Odeme { Tutar = dokum.Toplam, OdemeTarihi = DateTime.Now, OdemeTipi = odemeYontemi.Tip });
            }

            // 6) Kiralama, ödeme ve (bugün başlıyorsa) aracın "Kirada" yapılması tek transaction'da kaydedilir
            using var islem = _context.Database.BeginTransaction();
            try
            {
                kiralama.RezervasyonNo = SiradakiRezervasyonNo();
                _kiralamaRepo.Add(kiralama);

                // Gelecekteki bir kiralama aracı hemen "Kirada" yapmaz: araç başka tarihler için hâlâ kiralanabilir
                if (kiralama.BaslangicTarihi.Date <= DateTime.Today)
                {
                    arac.Durum = AracDurumu.Kirada;
                    _aracRepo.Update(arac);
                }

                islem.Commit();
            }
            catch
            {
                islem.Rollback();
                // Bağlı satırlar da bağlamdan çıkarılır; yoksa sonraki bir kayıtta sahipsiz yazılmaya çalışılırlar
                foreach (BaseEntity bagli in kiralama.Odemeler.Cast<BaseEntity>().Concat(kiralama.EkHizmetler).ToList())
                    _context.Entry(bagli).State = EntityState.Detached;
                _context.Entry(kiralama).State = EntityState.Detached;
                DegisiklikleriGeriAl(arac);
                throw;
            }

            return kiralama;
        }

        /// <summary>TRC-2026-000123 biçiminde, yıl içinde artan benzersiz numara.</summary>
        private string SiradakiRezervasyonNo()
        {
            string onek = $"TRC-{DateTime.Today.Year}-";
            int enBuyuk = _kiralamaRepo.Find(k => k.RezervasyonNo != null && k.RezervasyonNo.StartsWith(onek))
                .Select(k => int.TryParse(k.RezervasyonNo!.Substring(onek.Length), out int n) ? n : 0)
                .DefaultIfEmpty(0)
                .Max();
            return onek + (enBuyuk + 1).ToString("000000");
        }
    }
}
