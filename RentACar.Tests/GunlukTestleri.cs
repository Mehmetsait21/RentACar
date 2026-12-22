using RentACar.Business;
using Xunit;

namespace RentACar.Tests
{
    /// <summary>Günlük dosyası: hata yazılmalı ama anahtar ve kişisel bilgi yazılmamalı.</summary>
    public class GunlukTestleri
    {
        [Fact]
        public void HataYaz_AyrintiyiYazar_KisiselBilgiyiYildizlar()
        {
            string klasor = Path.Combine(Path.GetTempPath(), "taysi-gunluk-" + Guid.NewGuid());
            try
            {
                var hata = new InvalidOperationException("Kayıt bozuk: 11345678992, 0505 123 45 67, ali.veli@ornek.com, ?key=gizliDeger1 AIzaSyDENEME1234567890");
                string? dosya = Gunluk.HataYaz("Deneme", hata, klasor);

                string metin = File.ReadAllText(dosya!);
                Assert.Contains("InvalidOperationException", metin);
                Assert.Contains("Kayıt bozuk", metin);
                foreach (string gizli in new[] { "11345678992", "123 45 67", "ali.veli", "gizliDeger1", "AIza" })
                    Assert.DoesNotContain(gizli, metin);
            }
            finally { Directory.Delete(klasor, true); }
        }

        [Fact]
        public void HataYaz_KlasoreYazilamazsa_HataFirlatmaz()
        {
            string dosya = Path.GetTempFileName();   // klasör yerine dosya: içine yazılamaz
            try { Assert.Null(Gunluk.HataYaz("Deneme", new Exception("x"), dosya)); }
            finally { File.Delete(dosya); }
        }
    }
}
