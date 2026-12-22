using Microsoft.Data.Sqlite;
using RentACar.DataAccess;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>Veritabanının %LocalAppData% klasörüne kopyalanması: veri kaybı olmamalı, var olanın üzerine yazılmamalı.</summary>
    public class UygulamaYollariTestleri : IDisposable
    {
        private readonly string _klasor = Path.Combine(Path.GetTempPath(), "taysi-yol-" + Guid.NewGuid());
        private string Eski => Path.Combine(_klasor, "eski", "rentacar.db");
        private string Yeni => Path.Combine(_klasor, "yeni", "rentacar.db");

        public UygulamaYollariTestleri() => Directory.CreateDirectory(Path.GetDirectoryName(Eski)!);

        public void Dispose() => Directory.Delete(_klasor, true);

        private static void Yaz(string dosya, string deger)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(dosya)!);
            using var b = new SqliteConnection($"Data Source={dosya};Pooling=False");
            b.Open();
            using var k = b.CreateCommand();
            k.CommandText = $"CREATE TABLE Deneme(Ad TEXT); INSERT INTO Deneme VALUES('{deger}'); PRAGMA user_version = 2;";
            k.ExecuteNonQuery();
        }

        private static string Oku(string dosya, string sorgu)
        {
            using var b = new SqliteConnection($"Data Source={dosya};Pooling=False");
            b.Open();
            using var k = b.CreateCommand();
            k.CommandText = sorgu;
            return k.ExecuteScalar()!.ToString()!;
        }

        [Fact]
        public void EskiVeritabani_VerisiVeSurumuyleKopyalanir_EskisiSilinmez()
        {
            Yaz(Eski, "eski kayıt");

            Assert.True(UygulamaYollari.VeritabaniniTasi(Yeni, new[] { Path.Combine(_klasor, "yok.db"), Eski }));

            Assert.Equal("eski kayıt", Oku(Yeni, "SELECT Ad FROM Deneme"));
            Assert.Equal("2", Oku(Yeni, "PRAGMA user_version"));
            Assert.True(File.Exists(Eski));
        }

        [Fact]
        public void YeniKonumdaVeritabaniVarsa_UzerineYazilmaz()
        {
            Yaz(Eski, "eski");
            Yaz(Yeni, "yeni");

            Assert.False(UygulamaYollari.VeritabaniniTasi(Yeni, new[] { Eski }));
            Assert.Equal("yeni", Oku(Yeni, "SELECT Ad FROM Deneme"));
        }

        [Fact]
        public void EskiVeritabaniYoksa_YalnizcaKlasorOlusur()
        {
            Assert.False(UygulamaYollari.VeritabaniniTasi(Yeni, new[] { Eski }));
            Assert.True(Directory.Exists(Path.GetDirectoryName(Yeni)));
            Assert.False(File.Exists(Yeni));
        }
    }
}
