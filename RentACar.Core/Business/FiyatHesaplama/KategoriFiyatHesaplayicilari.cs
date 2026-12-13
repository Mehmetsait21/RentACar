namespace RentACar.Business.FiyatHesaplama
{
    // Her sınıf FiyatHesaplayiciBase'den türer ve sadece kendi katsayısını override eder.
    // Aynı Hesapla() çağrısı, nesnenin gerçek tipine göre farklı sonuç verir (çok biçimlilik).

    /// <summary>Ekonomik sınıf: %10 indirimli.</summary>
    public class EkonomikFiyatHesaplayici : FiyatHesaplayiciBase
    {
        protected override decimal KategoriKatsayisi => 0.90m;
        public override string Aciklama => "Ekonomik: %10 indirimli";
    }

    /// <summary>Orta sınıf: standart fiyat (indirim / ek ücret yok).</summary>
    public class OrtaSinifFiyatHesaplayici : FiyatHesaplayiciBase
    {
        protected override decimal KategoriKatsayisi => 1.00m;
        public override string Aciklama => "Orta Sınıf: standart fiyat";
    }

    /// <summary>SUV: %10 ek ücretli.</summary>
    public class SuvFiyatHesaplayici : FiyatHesaplayiciBase
    {
        protected override decimal KategoriKatsayisi => 1.10m;
        public override string Aciklama => "SUV: %10 ek ücretli";
    }

    /// <summary>Lüks: %20 ek ücretli.</summary>
    public class LuksFiyatHesaplayici : FiyatHesaplayiciBase
    {
        protected override decimal KategoriKatsayisi => 1.20m;
        public override string Aciklama => "Lüks: %20 ek ücretli";
    }
}
