using Microsoft.EntityFrameworkCore;
using RentACar.Business.FiyatHesaplama;
using RentACar.DataAccess;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>Teslim öncesi gösterilen hesap: gecikme günü, ek ücret ve yeni toplam ücret.</summary>
    public sealed record TeslimOnizlemesi(int GecikmeGunu, decimal GecikmeUcreti, decimal YeniToplam);

    /// <summary>Kiralama başlatma, teslim alma ve iptal işlemleri.</summary>
    public class KiralamaServisi : ServisBase
    {
        // Ehliyet en az bu kadar yıllık olmalı
        public const int MinimumEhliyetYili = 1;

        private readonly IRepository<Kiralama> _kiralamaRepo;
        private readonly IRepository<Arac> _aracRepo;
        private readonly IRepository<Musteri> _musteriRepo;
        private readonly IRepository<Odeme> _odemeRepo;

        public KiralamaServisi() : this(PaylasilanBaglam)
        {
        }

        /// <summary>Verilen bağlamla çalışır (web: her istek kendi bağlamını kullanır).</summary>
        public KiralamaServisi(RentACarDbContext context) : base(context)
        {
            _kiralamaRepo = new Repository<Kiralama>(_context);
            _aracRepo = new Repository<Arac>(_context);
            _musteriRepo = new Repository<Musteri>(_context);
            _odemeRepo = new Repository<Odeme>(_context);
        }

        // ---------------- Listeleme ----------------

        /// <summary>Tüm kiralamalar, araç ve müşteri bilgileriyle, en yeniden eskiye.</summary>
        public List<Kiralama> Listele()
        {
            return _kiralamaRepo.GetAll(k => k.Arac, k => k.Musteri, k => k.Odemeler)
                .OrderByDescending(k => k.BaslangicTarihi)
                .ToList();
        }

        /// <summary>Bir müşterinin kendi kiralamaları (Rezervasyonlarım ekranı), en yeniden eskiye.</summary>
        public List<Kiralama> MusteriKiralamalari(int musteriId)
        {
            return _kiralamaRepo.Find(k => k.MusteriId == musteriId, k => k.Arac, k => k.Musteri, k => k.Odemeler)
                .OrderByDescending(k => k.BaslangicTarihi)
                .ToList();
        }

        /// <summary>Henüz teslim alınmamış (aktif) kiralamalar.</summary>
        public List<Kiralama> AktifKiralamalariListele()
        {
            return _kiralamaRepo.Find(k => k.Durum == KiralamaDurumu.Aktif, k => k.Arac, k => k.Musteri)
                .OrderBy(k => k.BitisTarihi)
                .ToList();
        }

        public Kiralama? Getir(int id)
        {
            return _kiralamaRepo
                .Find(k => k.Id == id, k => k.Arac.Kategori, k => k.Musteri)
                .FirstOrDefault();
        }

        // ---------------- Ücret ----------------

        /// <summary>
        /// Kiralama başlatmadan önce formda ücreti göstermek için kullanılır.
        /// </summary>
        public decimal TahminiUcretHesapla(int aracId, DateTime baslangic, DateTime bitis)
        {
            TarihleriKontrolEt(baslangic, bitis);
            Arac arac = AraciKategorisiyleGetir(aracId);

            // Kiralama nesnesi sadece gün sayısını hesaplamak için oluşturulur, kaydedilmez
            var gecici = new Kiralama { BaslangicTarihi = baslangic.Date, BitisTarihi = bitis.Date };
            return UcretHesapla(arac, gecici.GunSayisi);
        }

        /// <summary>
        /// Formdaki "fiyat özeti" için hesabın dökümünü verir (kaydetmez).
        /// Tarihler geçersizse IsKuraliException fırlatır.
        /// </summary>
        public FiyatOzeti FiyatOzetiHesapla(int aracId, DateTime baslangic, DateTime bitis)
        {
            TarihleriKontrolEt(baslangic, bitis);
            Arac arac = AraciKategorisiyleGetir(aracId);

            var gecici = new Kiralama { BaslangicTarihi = baslangic.Date, BitisTarihi = bitis.Date };
            IFiyatHesaplayici hesaplayici = FiyatHesaplayiciFabrikasi.Olustur(arac.Kategori);
            return hesaplayici.OzetHesapla(arac.GunlukUcret, gecici.GunSayisi);
        }

        private static decimal UcretHesapla(Arac arac, int gunSayisi)
        {
            // Çok biçimlilik: fabrika kategoriye göre farklı bir sınıf döndürür,
            // biz sadece IFiyatHesaplayici arayüzünü kullanırız
            IFiyatHesaplayici hesaplayici = FiyatHesaplayiciFabrikasi.Olustur(arac.Kategori);
            return hesaplayici.Hesapla(arac.GunlukUcret, gunSayisi);
        }

        // ---------------- Kiralama başlat ----------------

        public Kiralama KiralamaBaslat(int musteriId, int aracId, DateTime baslangic, DateTime bitis)
        {
            // 1) Tarihler mantıklı mı?
            TarihleriKontrolEt(baslangic, bitis);

            // 2) Araç var mı ve müsait mi?
            Arac arac = AraciKategorisiyleGetir(aracId);
            if (arac.Durum == AracDurumu.Kirada)
                throw new IsKuraliException($"{arac} şu anda kirada.");
            if (arac.Durum == AracDurumu.Bakimda)
                throw new IsKuraliException($"{arac} bakımda olduğu için kiralanamaz.");

            // 3) Müşteri var mı ve ehliyeti en az 1 yıllık mı?
            Musteri musteri = KayitGetir(_musteriRepo, musteriId, "Müşteri");
            DateTime ehliyetYeterliOlacagiTarih = musteri.EhliyetTarihi.Date.AddYears(MinimumEhliyetYili);
            if (ehliyetYeterliOlacagiTarih > baslangic.Date)
                throw new IsKuraliException(
                    $"Müşterinin ehliyeti en az {MinimumEhliyetYili} yıllık olmalıdır. " +
                    $"Bu müşteri {ehliyetYeterliOlacagiTarih:dd.MM.yyyy} tarihinden itibaren araç kiralayabilir.");

            // 4) Aynı araç için bu tarihlerle çakışan aktif kiralama var mı?
            //    İki aralık çakışır: mevcut başlangıç <= yeni bitiş VE yeni başlangıç <= mevcut bitiş
            DateTime yeniBaslangic = baslangic.Date;
            DateTime yeniBitis = bitis.Date;
            bool cakismaVar = _kiralamaRepo.Find(k =>
                    k.AracId == aracId &&
                    k.Durum == KiralamaDurumu.Aktif &&
                    k.BaslangicTarihi <= yeniBitis &&
                    yeniBaslangic <= k.BitisTarihi)
                .Any();
            if (cakismaVar)
                throw new IsKuraliException("Bu araç seçilen tarihlerde başka bir kiralamada.");

            // 5) Kiralamayı oluştur ve ücreti hesapla
            var kiralama = new Kiralama
            {
                AracId = arac.Id,
                MusteriId = musteri.Id,
                BaslangicTarihi = yeniBaslangic,
                BitisTarihi = yeniBitis,
                Durum = KiralamaDurumu.Aktif
            };
            kiralama.ToplamUcret = UcretHesapla(arac, kiralama.GunSayisi);

            // 6) Kiralama kaydı ve aracın "Kirada" yapılması birlikte yapılır:
            //    transaction sayesinde biri başarısız olursa ikisi de geri alınır
            using var islem = _context.Database.BeginTransaction();
            try
            {
                _kiralamaRepo.Add(kiralama);

                arac.Durum = AracDurumu.Kirada;
                _aracRepo.Update(arac);

                islem.Commit();
            }
            catch
            {
                islem.Rollback();
                _context.Entry(kiralama).State = EntityState.Detached;
                DegisiklikleriGeriAl(arac);
                throw;
            }

            return kiralama;
        }

        // ---------------- Teslim al ----------------

        /// <summary>
        /// Teslim almadan önce formda gösterilecek önizleme: gecikme günü, ek ücret ve yeni toplam.
        /// Hiçbir şey kaydetmez; sadece hesaplar.
        /// </summary>
        public TeslimOnizlemesi TeslimOnizle(int kiralamaId, DateTime teslimTarihi)
        {
            Kiralama kiralama = AktifKiralamayiGetir(kiralamaId);
            TeslimTarihiniKontrolEt(kiralama, teslimTarihi);
            return GecikmeHesapla(kiralama, teslimTarihi);
        }

        /// <summary>
        /// Aracı teslim alır. Geç teslimde ek ücret toplam ücrete eklenir.
        /// Dönüş değeri: uygulanan gecikme ücreti (gecikme yoksa 0).
        /// </summary>
        public decimal TeslimAl(int kiralamaId, DateTime teslimTarihi, int teslimKilometresi)
        {
            Kiralama kiralama = AktifKiralamayiGetir(kiralamaId);
            Arac arac = kiralama.Arac;

            TeslimTarihiniKontrolEt(kiralama, teslimTarihi);
            if (teslimKilometresi < arac.Kilometre)
                throw new IsKuraliException(
                    $"Teslim kilometresi, aracın mevcut kilometresinden ({arac.Kilometre:N0} km) az olamaz.");

            // Gecikme: planlanan bitişten sonraki her gün için ek ücret
            decimal gecikmeUcreti = GecikmeHesapla(kiralama, teslimTarihi).GecikmeUcreti;

            using var islem = _context.Database.BeginTransaction();
            try
            {
                kiralama.TeslimTarihi = teslimTarihi;
                kiralama.ToplamUcret += gecikmeUcreti;
                kiralama.Durum = KiralamaDurumu.Tamamlandi;
                _kiralamaRepo.Update(kiralama);

                arac.Kilometre = teslimKilometresi;
                arac.Durum = AracDurumu.Musait;
                _aracRepo.Update(arac);

                islem.Commit();
            }
            catch
            {
                islem.Rollback();
                DegisiklikleriGeriAl(kiralama);
                DegisiklikleriGeriAl(arac);
                throw;
            }

            return gecikmeUcreti;
        }

        // ---------------- İptal ----------------

        /// <summary>Müşterinin KENDİ kiralamasını iptal etmesi: kiralama başka birine aitse işlem reddedilir.</summary>
        public void MusteriKiralamasiniIptalEt(int musteriId, int kiralamaId)
        {
            Kiralama? kiralama = _kiralamaRepo.GetById(kiralamaId);
            if (kiralama == null || kiralama.MusteriId != musteriId)
                throw new IsKuraliException("Bu rezervasyon size ait değil.");

            IptalEt(kiralamaId);   // başlamış ya da ödemesi alınmış kiralama kuralları orada işletilir
        }

        public void IptalEt(int kiralamaId)
        {
            Kiralama kiralama = AktifKiralamayiGetir(kiralamaId);

            // Başlamış kiralama iptal edilmez; araç kullanıldıysa teslim alınmalıdır
            if (kiralama.BaslangicTarihi.Date < DateTime.Today)
                throw new IsKuraliException(
                    "Başlamış bir kiralama iptal edilemez. Aracı teslim alma işlemini kullanın.");

            // İade işlemleri bu projenin kapsamında değil; ödeme alınmışsa iptal engellenir
            if (_odemeRepo.Find(o => o.KiralamaId == kiralamaId).Any())
                throw new IsKuraliException("Ödemesi alınmış kiralama iptal edilemez.");

            using var islem = _context.Database.BeginTransaction();
            try
            {
                kiralama.Durum = KiralamaDurumu.Iptal;
                _kiralamaRepo.Update(kiralama);

                kiralama.Arac.Durum = AracDurumu.Musait;
                _aracRepo.Update(kiralama.Arac);

                islem.Commit();
            }
            catch
            {
                islem.Rollback();
                DegisiklikleriGeriAl(kiralama);
                DegisiklikleriGeriAl(kiralama.Arac);
                throw;
            }
        }

        // ---------------- Yardımcılar ----------------

        private static void TarihleriKontrolEt(DateTime baslangic, DateTime bitis)
        {
            if (baslangic.Date < DateTime.Today)
                throw new IsKuraliException("Kiralama başlangıç tarihi geçmiş bir tarih olamaz.");
            if (bitis.Date < baslangic.Date)
                throw new IsKuraliException("Bitiş tarihi başlangıç tarihinden önce olamaz.");
        }

        // Teslim tarihi kuralları hem önizlemede hem teslim almada aynıdır
        private static void TeslimTarihiniKontrolEt(Kiralama kiralama, DateTime teslimTarihi)
        {
            if (teslimTarihi.Date < kiralama.BaslangicTarihi.Date)
                throw new IsKuraliException("Teslim tarihi kiralama başlangıcından önce olamaz.");
            if (teslimTarihi.Date > DateTime.Today)
                throw new IsKuraliException("Teslim tarihi ileri bir tarih olamaz.");
        }

        // Gecikme günü ve ek ücret hesabı (kayıt yapmaz)
        private static TeslimOnizlemesi GecikmeHesapla(Kiralama kiralama, DateTime teslimTarihi)
        {
            Arac arac = kiralama.Arac;
            int gecikmeGunu = Math.Max(0, (teslimTarihi.Date - kiralama.BitisTarihi.Date).Days);
            IFiyatHesaplayici hesaplayici = FiyatHesaplayiciFabrikasi.Olustur(arac.Kategori);
            decimal gecikmeUcreti = hesaplayici.GecikmeUcretiHesapla(arac.GunlukUcret, gecikmeGunu);
            return new TeslimOnizlemesi(gecikmeGunu, gecikmeUcreti, kiralama.ToplamUcret + gecikmeUcreti);
        }

        private Arac AraciKategorisiyleGetir(int aracId)
        {
            // Ücret hesabı için kategori de yüklenir
            return _aracRepo.Find(a => a.Id == aracId, a => a.Kategori).FirstOrDefault()
                ?? throw new IsKuraliException("Araç bulunamadı.");
        }

        private Kiralama AktifKiralamayiGetir(int kiralamaId)
        {
            Kiralama kiralama = Getir(kiralamaId)
                ?? throw new IsKuraliException("Kiralama bulunamadı.");

            if (kiralama.Durum != KiralamaDurumu.Aktif)
                throw new IsKuraliException(
                    $"Bu kiralama zaten {(kiralama.Durum == KiralamaDurumu.Iptal ? "iptal edilmiş" : "tamamlanmış")}.");

            return kiralama;
        }
    }
}
