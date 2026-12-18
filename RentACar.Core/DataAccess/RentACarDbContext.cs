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
