using System.IO;
using Microsoft.EntityFrameworkCore;
using RentACar.Entities;

namespace RentACar.DataAccess
{
    /// <summary>
    /// Entity Framework Core veritabanı bağlamı.
    /// Her DbSet veritabanında bir tabloya karşılık gelir.
    /// </summary>
    public class RentACarDbContext : DbContext
    {
        // Veritabanı dosyası uygulamanın çalıştığı klasörde (bin\...) tutulur
        // Varsayılan: uygulama klasörü. Web projesi gibi başka uygulamalar başlangıçta bunu değiştirebilir.
        public static string VeritabaniYolu { get; set; } =
            Path.Combine(AppContext.BaseDirectory, "rentacar.db");

        public DbSet<Kategori> Kategoriler => Set<Kategori>();
        public DbSet<Arac> Araclar => Set<Arac>();
        public DbSet<Musteri> Musteriler => Set<Musteri>();
        public DbSet<Kiralama> Kiralamalar => Set<Kiralama>();
        public DbSet<Odeme> Odemeler => Set<Odeme>();
        public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
        public DbSet<GuvencePaketi> GuvencePaketleri => Set<GuvencePaketi>();
        public DbSet<EkHizmet> EkHizmetler => Set<EkHizmet>();
        public DbSet<KiralamaEkHizmet> KiralamaEkHizmetleri => Set<KiralamaEkHizmet>();
        public DbSet<HasarKaydi> HasarKayitlari => Set<HasarKaydi>();

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // SQLite kullanılıyor; dosya yoksa EnsureCreated ile oluşturulur
            if (!optionsBuilder.IsConfigured)
                optionsBuilder.UseSqlite($"Data Source={VeritabaniYolu}");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // --- Kategori ---
            modelBuilder.Entity<Kategori>(e =>
            {
                e.Property(k => k.Ad).IsRequired().HasMaxLength(50);
            });

            // --- Araç ---
            modelBuilder.Entity<Arac>(e =>
            {
                e.Property(a => a.Plaka).IsRequired().HasMaxLength(15);
                e.HasIndex(a => a.Plaka).IsUnique();          // Plaka benzersiz
                e.Property(a => a.Marka).IsRequired().HasMaxLength(50);
                e.Property(a => a.Model).IsRequired().HasMaxLength(50);

                // Enum'lar veritabanında okunabilir olsun diye metin olarak saklanır
                e.Property(a => a.YakitTipi).HasConversion<string>();
                e.Property(a => a.VitesTipi).HasConversion<string>();
                e.Property(a => a.Durum).HasConversion<string>();

                // Araçları olan bir kategori silinemez
                e.HasOne(a => a.Kategori)
                 .WithMany(k => k.Araclar)
                 .HasForeignKey(a => a.KategoriId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // --- Müşteri ---
            modelBuilder.Entity<Musteri>(e =>
            {
                e.Property(m => m.TCKimlikNo).IsRequired().HasMaxLength(11);
                e.HasIndex(m => m.TCKimlikNo).IsUnique();     // TC Kimlik No benzersiz
                e.Property(m => m.Ad).IsRequired().HasMaxLength(50);
                e.Property(m => m.Soyad).IsRequired().HasMaxLength(50);
                e.Property(m => m.Telefon).IsRequired().HasMaxLength(20);
                e.Property(m => m.Eposta).HasMaxLength(100);
                e.Property(m => m.EhliyetNo).IsRequired().HasMaxLength(20);
                e.Ignore(m => m.AdSoyad);                      // Hesaplanan alan, tabloya yazılmaz
            });

            // --- Kiralama ---
            modelBuilder.Entity<Kiralama>(e =>
            {
                e.Property(k => k.Durum).HasConversion<string>();
                e.Ignore(k => k.GunSayisi);                    // Hesaplanan alan
                e.Ignore(k => k.OdenenTutar);                  // Hesaplanan alan
                e.Ignore(k => k.KalanBorc);                    // Hesaplanan alan

                e.Property(k => k.RezervasyonNo).HasMaxLength(20);
                e.HasIndex(k => k.RezervasyonNo).IsUnique();   // rezervasyon numarası benzersiz (boş olanlar sayılmaz)

                // Kullanılmış güvence paketi silinemez
                e.HasOne(k => k.GuvencePaketi)
                 .WithMany()
                 .HasForeignKey(k => k.GuvencePaketiId)
                 .OnDelete(DeleteBehavior.Restrict);

                // Kiralama geçmişi olan araç/müşteri silinemez
                e.HasOne(k => k.Arac)
                 .WithMany(a => a.Kiralamalar)
                 .HasForeignKey(k => k.AracId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasOne(k => k.Musteri)
                 .WithMany(m => m.Kiralamalar)
                 .HasForeignKey(k => k.MusteriId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // --- Kullanıcı (giriş hesapları) ---
            modelBuilder.Entity<Kullanici>(e =>
            {
                e.Property(k => k.KullaniciAdi).IsRequired().HasMaxLength(100);
                e.HasIndex(k => k.KullaniciAdi).IsUnique();   // aynı kullanıcı adı / e-posta ikinci kez kayıt olamaz
                e.Property(k => k.ParolaHash).IsRequired();
                e.Property(k => k.ParolaTuzu).IsRequired();
                e.Property(k => k.Rol).HasConversion<string>();

                // Müşteri hesabı bir müşteri kaydına bağlıdır; hesabı olan müşteri silinemez
                e.HasOne(k => k.Musteri)
                 .WithMany()
                 .HasForeignKey(k => k.MusteriId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            // --- Güvence paketi ---
            modelBuilder.Entity<GuvencePaketi>(e =>
            {
                e.Property(g => g.Ad).IsRequired().HasMaxLength(50);
                e.Property(g => g.Aciklama).HasMaxLength(300);
                e.Property(g => g.Kapsamlar).HasMaxLength(500);
                e.HasIndex(g => g.Ad).IsUnique();
                e.Ignore(g => g.KapsamListesi);
            });

            // --- Ek hizmet ve çoka-çok ara tablo ---
            modelBuilder.Entity<EkHizmet>(e =>
            {
                e.Property(h => h.Ad).IsRequired().HasMaxLength(50);
                e.HasIndex(h => h.Ad).IsUnique();
            });

            modelBuilder.Entity<KiralamaEkHizmet>(e =>
            {
                // Kiralama silinirse satırları da silinir; kullanılmış ek hizmet silinemez
                e.HasOne(x => x.Kiralama).WithMany(k => k.EkHizmetler).HasForeignKey(x => x.KiralamaId).OnDelete(DeleteBehavior.Cascade);
                e.HasOne(x => x.EkHizmet).WithMany(h => h.Kiralamalar).HasForeignKey(x => x.EkHizmetId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.KiralamaId, x.EkHizmetId }).IsUnique();   // aynı hizmet bir kiralamaya iki kez eklenmez
            });

            // --- Hasar kaydı ---
            modelBuilder.Entity<HasarKaydi>(e =>
            {
                e.Property(h => h.Tur).HasConversion<string>();
                e.Property(h => h.Durum).HasConversion<string>();
                e.Property(h => h.HasarliParcalar).HasMaxLength(300);
                e.Property(h => h.Aciklama).HasMaxLength(1000);
                e.HasOne(h => h.Kiralama).WithMany(k => k.HasarKayitlari).HasForeignKey(h => h.KiralamaId).OnDelete(DeleteBehavior.Cascade);
            });

            // --- Ödeme ---
            modelBuilder.Entity<Odeme>(e =>
            {
                e.Property(o => o.OdemeTipi).HasConversion<string>();

                // Kiralama silinirse ödemeleri de silinir
                e.HasOne(o => o.Kiralama)
                 .WithMany(k => k.Odemeler)
                 .HasForeignKey(o => o.KiralamaId)
                 .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
