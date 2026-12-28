using Microsoft.EntityFrameworkCore;
using RentACar.Business.FiyatHesaplama;
using RentACar.Business.Vitrin;
using RentACar.DataAccess;
using RentACar.Entities;

namespace RentACar.Business
{
    /// <summary>
    /// Sunum için örnek kayıtlar yükler: 10 uydurma müşteri ve son 60 güne yayılmış 25 kiralama.
    /// Geçmiş tarihli kayıt KiralamaServisi ile açılamaz (geçmişe kiralama yasaktır); bu yüzden kayıtlar burada kurulur,
    /// ama aynı kurallar uygulanır: sürücü şartı, poliçe, bakım, tarih çakışması ve fiyat dökümü.
    /// </summary>
    public class DemoVeriServisi : ServisBase
    {
        private enum Tur { Tamamlandi, Aktif, Ileri, Iptal }

        /// <summary>Tek kiralamanın planı. Baslangic: bugüne göre gün (−60 = 60 gün önce). OdemeOrani: ödenen kısım (1 = tamamı).</summary>
        private sealed record Plan(string Kategori, int Baslangic, int Gun, Tur Tur = Tur.Tamamlandi, decimal OdemeOrani = 1m, int GecikmeGunu = 0);

        // 17 tamamlanmış + 3 aktif + 1 bugün dönecek + 1 gecikmiş + 2 ileri tarihli + 1 iptal = 25
        private static readonly Plan[] Planlar =
        {
            new("Ekonomik", -60, 3), new("Orta Sınıf", -57, 5), new("SUV", -54, 2), new("Lüks", -50, 7),
            new("Ekonomik", -47, 4), new("Orta Sınıf", -44, 3, GecikmeGunu: 1), new("SUV", -41, 10), new("Ekonomik", -37, 2),
            new("Orta Sınıf", -34, 5), new("SUV", -31, 4), new("Lüks", -28, 3), new("Ekonomik", -25, 6),
            new("Orta Sınıf", -22, 4), new("SUV", -18, 5), new("Ekonomik", -15, 2), new("Lüks", -11, 4), new("Orta Sınıf", -7, 3),

            new("Ekonomik", -10, 3, Tur.Iptal, 0m),
            new("SUV", -7, 5, Tur.Aktif, 0m),             // gecikmiş: iadesi 2 gün önceydi
            new("Orta Sınıf", -3, 3, Tur.Aktif, 0.5m),    // bugün dönecek
            new("Ekonomik", -2, 5, Tur.Aktif),            // aktif, tamamı ödenmiş
            new("Lüks", -1, 4, Tur.Aktif, 0.5m),          // aktif, yarısı ödenmiş
            new("SUV", 0, 3, Tur.Aktif, 0m),              // aktif, bugün başladı
            new("Orta Sınıf", 3, 4, Tur.Ileri, 0m),
            new("Lüks", 9, 7, Tur.Ileri, 0m)
        };

        // Kişiler, telefonlar ve kimlik numaraları uydurmadır. TC numaraları aynı zamanda "demo yüklendi mi" işaretidir (şema değişmez)
        private static readonly (string Ad, string Soyad, int DogumYili, int EhliyetYili)[] Kisiler =
        {
            ("Elif", "Aksoy", 1990, 2011), ("Burak", "Şahin", 1985, 2006), ("Selin", "Koç", 1994, 2015), ("Emre", "Güneş", 1988, 2009),
            ("Derya", "Yıldız", 1979, 2001), ("Kerem", "Aydın", 1996, 2017), ("Gizem", "Çınar", 1992, 2013), ("Onur", "Özdemir", 1983, 2004),
            ("İrem", "Uçar", 1997, 2018), ("Tolga", "Ergün", 1975, 1996)
        };

        private readonly DateTime _bugun = DateTime.Today;

        public DemoVeriServisi() : this(PaylasilanBaglam)
        {
        }

        public DemoVeriServisi(RentACarDbContext context) : base(context)
        {
        }

        /// <summary>Demo müşterilerinden biri kayıtlıysa veriler daha önce yüklenmiştir.</summary>
        public bool YukluMu()
        {
            var numaralar = Enumerable.Range(0, Kisiler.Length).Select(DemoTc).ToList();
            return _context.Set<Musteri>().Any(m => numaralar.Contains(m.TCKimlikNo));
        }

        /// <summary>
        /// Verileri yükler ve eklenen kiralama sayısını döndürür. Önce tüm plan bellekte kurulup denetlenir;
        /// tek SaveChanges ile kaydedildiği için ya hepsi yazılır ya hiçbiri.
        /// </summary>
        public int Yukle()
        {
            if (YukluMu())
                throw new IsKuraliException("Demo verileri daha önce yüklenmiş; ikinci kez yüklenemez.");

            // Bugünkü kayıtlarla çakışmayı görebilmek için mevcut kiralamalar da okunur
            List<Arac> araclar = _context.Set<Arac>().Include(a => a.Kategori).Where(a => a.Durum != AracDurumu.Bakimda).OrderBy(a => a.Id).ToList();
            List<Kiralama> tumu = _context.Set<Kiralama>().Where(k => k.Durum != KiralamaDurumu.Iptal).ToList();
            List<GuvencePaketi> paketler = _context.Set<GuvencePaketi>().OrderBy(p => p.Sira).ToList();
            List<EkHizmet> ekHizmetler = _context.Set<EkHizmet>().OrderBy(h => h.Id).ToList();
            List<Musteri> musteriler = Kisiler.Select((_, i) => MusteriOlustur(i)).ToList();
            var yeniler = new List<Kiralama>();

            try
            {
                foreach (Plan p in Planlar.OrderBy(p => p.Baslangic))
                {
                    Kiralama k = KiralamaOlustur(p, yeniler.Count, araclar, musteriler, tumu, yeniler, paketler, ekHizmetler);
                    yeniler.Add(k);
                    if (k.Durum != KiralamaDurumu.Iptal) tumu.Add(k);
                }
                NumaralariVer(yeniler);
                foreach (Musteri m in musteriler)   // müşteri, ilk kiralamasından önce kaydolmuş olmalı
                    m.OlusturmaTarihi = yeniler.Where(k => k.Musteri == m).Select(k => k.OlusturmaTarihi).DefaultIfEmpty(_bugun).Min().AddHours(-1);

                _context.AddRange(yeniler);   // bağlı müşteri, ödeme ve ek hizmet satırları da birlikte eklenir
                _context.SaveChanges();
                return yeniler.Count;
            }
            catch
            {
                // Yarım kalan nesneler ortak bağlamda kalmasın; araçların km/durum değişikliği de geri alınsın
                foreach (var kayit in _context.ChangeTracker.Entries().Where(e => e.State == EntityState.Added).ToList())
                    kayit.State = EntityState.Detached;
                araclar.ForEach(DegisiklikleriGeriAl);
                throw;
            }
        }

        // ---------------------------------------------------------------- Kiralama kurulumu

        private Kiralama KiralamaOlustur(Plan p, int sira, List<Arac> araclar, List<Musteri> musteriler, List<Kiralama> tumu,
            List<Kiralama> yeniler, List<GuvencePaketi> paketler, List<EkHizmet> ekHizmetler)
        {
            DateTime baslangic = _bugun.AddDays(p.Baslangic), bitis = baslangic.AddDays(p.Gun);
            DateTime donus = bitis.AddDays(p.GecikmeGunu);

            Arac arac = AracSec(p, baslangic, donus, araclar, tumu, yeniler);
            Musteri musteri = MusteriSec(arac, baslangic, donus, musteriler, yeniler);
            GuvencePaketi? guvence = paketler.Count == 0 ? null : paketler[sira % paketler.Count];
            // Her üç kiralamadan birinde ek hizmet var
            List<EkHizmet> ekler = sira % 3 == 0 && ekHizmetler.Count > 0 ? new() { ekHizmetler[sira % ekHizmetler.Count] } : new();

            var kiralama = new Kiralama
            {
                Arac = arac, Musteri = musteri, GuvencePaketi = guvence,
                BaslangicTarihi = baslangic, BitisTarihi = bitis,
                AlisKm = arac.Kilometre,
                // İleri tarihli rezervasyonlar dün, diğerleri alıştan iki gün önce yapılmış sayılır
                OlusturmaTarihi = (p.Tur == Tur.Ileri ? _bugun.AddDays(-1) : baslangic.AddDays(-2)).AddHours(9 + sira % 8)
            };
            IReadOnlyList<Sube> subeler = new SubeServisi().Listele();
            kiralama.AlisSubesi = kiralama.IadeSubesi = subeler[sira % subeler.Count].Id;

            // Fiyat, sihirbazdakiyle aynı hesaptan gelir
            FiyatDokumu dokum = FiyatDokumuFabrikasi.Hesapla(new FiyatTalebi { Arac = arac, GunSayisi = kiralama.GunSayisi, Guvence = guvence, EkHizmetler = ekler });
            kiralama.ToplamUcret = dokum.Toplam;
            kiralama.IndirimTutari = dokum.IndirimToplami;
            foreach (EkHizmet h in ekler)
                kiralama.EkHizmetler.Add(new KiralamaEkHizmet { EkHizmet = h, GunlukUcret = h.GunlukUcret });

            DurumuUygula(p, kiralama, arac, donus);

            if (p.OdemeOrani > 0)
                kiralama.Odemeler.Add(new Odeme
                {
                    Tutar = Math.Round(kiralama.ToplamUcret * p.OdemeOrani, 2),
                    OdemeTipi = sira % 3 == 1 ? OdemeTipi.Nakit : OdemeTipi.Kart,
                    // Tamamlananlar iadede, sürenler alışta öder
                    OdemeTarihi = (p.Tur == Tur.Tamamlandi ? donus : baslangic).AddHours(10 + sira % 7)
                });
            return kiralama;
        }

        private static void DurumuUygula(Plan p, Kiralama kiralama, Arac arac, DateTime donus)
        {
            switch (p.Tur)
            {
                case Tur.Tamamlandi:
                    kiralama.ToplamUcret += FiyatHesaplayiciFabrikasi.Olustur(arac.Kategori).GecikmeUcretiHesapla(arac.GunlukUcret, p.GecikmeGunu);
                    kiralama.Durum = KiralamaDurumu.Tamamlandi;
                    kiralama.TeslimTarihi = donus;
                    arac.Kilometre += kiralama.GunSayisi * 140;   // günde ortalama 140 km
                    kiralama.IadeKm = arac.Kilometre;
                    break;
                case Tur.Aktif:
                    arac.Durum = AracDurumu.Kirada;   // başlamış kiralama: araç dışarıda
                    break;
                case Tur.Iptal:
                    kiralama.Durum = KiralamaDurumu.Iptal;
                    break;
            }
        }

        // Kategorideki boş araçlardan demo içinde en az kullanılanı seçer (kayıtlar tek araca yığılmasın)
        private static Arac AracSec(Plan p, DateTime baslangic, DateTime donus, List<Arac> araclar, List<Kiralama> tumu, List<Kiralama> yeniler) =>
            araclar.Where(a => a.Kategori.Ad == p.Kategori
                               && (p.Tur != Tur.Aktif || a.Durum == AracDurumu.Musait)
                               && PoliceUygun(a, baslangic, donus)
                               && !tumu.Any(k => (k.Arac == a || k.AracId == a.Id) && Cakisir(k, baslangic, donus)))
                .OrderBy(a => yeniler.Count(k => k.Arac == a))
                .FirstOrDefault()
            ?? throw new IsKuraliException($"Demo verileri yüklenemedi: \"{p.Kategori}\" kategorisinde {baslangic:dd.MM.yyyy} - {donus:dd.MM.yyyy} için boş araç yok.");

        // Sürücü şartını sağlayan ve o günlerde başka araç kullanmayan müşterilerden en az kiralaması olan
        private static Musteri MusteriSec(Arac arac, DateTime baslangic, DateTime donus, List<Musteri> musteriler, List<Kiralama> yeniler)
        {
            Musteri musteri = musteriler
                .Where(m => !yeniler.Any(k => k.Musteri == m && Cakisir(k, baslangic, donus)))
                .OrderBy(m => yeniler.Count(k => k.Musteri == m))
                .FirstOrDefault() ?? throw new IsKuraliException("Demo verileri yüklenemedi: uygun müşteri bulunamadı.");
            KiralamaKurallari.SurucuKontrol(musteri, arac.Kategori.Ad, baslangic);   // yaş ve ehliyet kuralı
            return musteri;
        }

        private static bool Cakisir(Kiralama k, DateTime baslangic, DateTime donus)
        {
            DateTime bitis = (k.TeslimTarihi ?? k.BitisTarihi).Date;
            // Teslim alınmamış araç, iade günü geçse bile hâlâ müşteridedir
            if (k.Durum == KiralamaDurumu.Aktif && k.BaslangicTarihi.Date <= DateTime.Today && bitis < DateTime.Today) bitis = DateTime.Today;
            return k.BaslangicTarihi.Date <= donus.Date && baslangic.Date <= bitis;
        }

        private static bool PoliceUygun(Arac arac, DateTime baslangic, DateTime bitis)
        {
            try { KiralamaKurallari.PoliceKontrol(arac, baslangic, bitis); return true; }
            catch (IsKuraliException) { return false; }
        }

        // ---------------------------------------------------------------- Numara ve müşteri

        // Rezervasyon numarası yıl içinde artar; yılbaşından önceki kayıtlar kendi yılının sırasını kullanır
        private void NumaralariVer(List<Kiralama> yeniler)
        {
            var mevcut = _context.Set<Kiralama>().Where(k => k.RezervasyonNo != null).Select(k => k.RezervasyonNo!).ToList();
            foreach (var yil in yeniler.OrderBy(k => k.OlusturmaTarihi).GroupBy(k => k.OlusturmaTarihi.Year))
            {
                string onek = $"TRC-{yil.Key}-";
                int sonuncu = mevcut.Where(n => n.StartsWith(onek)).Select(n => int.TryParse(n[onek.Length..], out int x) ? x : 0).DefaultIfEmpty(0).Max();
                foreach (Kiralama k in yil) k.RezervasyonNo = onek + (++sonuncu).ToString("000000");
            }
        }

        private static Musteri MusteriOlustur(int i)
        {
            var (ad, soyad, dogum, ehliyet) = Kisiler[i];
            return new Musteri
            {
                TCKimlikNo = DemoTc(i), Ad = ad, Soyad = soyad,
                Telefon = $"0500 000 00 {i + 10}",
                Eposta = $"demo{i + 1}@example.com",
                EhliyetNo = $"DEMO{i + 1:000}",
                DogumTarihi = new DateTime(dogum, i + 1, 10 + i), EhliyetTarihi = new DateTime(ehliyet, i + 1, 20)
            };
        }

        // "9000000" + sıra + kural gereği iki denetim hanesi
        private static string DemoTc(int i)
        {
            int[] h = $"9000000{i + 1:00}".Select(c => c - '0').ToArray();
            int tek = h[0] + h[2] + h[4] + h[6] + h[8], cift = h[1] + h[3] + h[5] + h[7];
            int onuncu = ((tek * 7 - cift) % 10 + 10) % 10;
            return string.Concat(h) + onuncu + (h.Sum() + onuncu) % 10;
        }
    }
}
