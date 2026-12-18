using RentACar.Entities;

namespace RentACar.Business.FiyatHesaplama
{
    /// <summary>Doğrulanmış kampanya kodunun fiyata etkisi.</summary>
    public sealed record KampanyaSonucu(string Kod, string Baslik, decimal IndirimOrani, bool NavigasyonUcretsiz);

    /// <summary>Bir fiyat dökümü isteği: hangi araç, kaç gün, hangi güvence, hangi ek hizmetler, hangi kampanya.</summary>
    public sealed class FiyatTalebi
    {
        public required Arac Arac { get; init; }
        public required int GunSayisi { get; init; }
        public GuvencePaketi? Guvence { get; init; }
        public IReadOnlyList<EkHizmet> EkHizmetler { get; init; } = Array.Empty<EkHizmet>();
        public KampanyaSonucu? Kampanya { get; init; }
    }

    /// <summary>
    /// Decorator deseninin ortak arayüzü (component). Hem temel hesap hem de onu saran her decorator bunu uygular;
    /// çağıran taraf hangisiyle konuştuğunu bilmek zorunda değildir.
    /// </summary>
    public interface IFiyatDokumuUretici
    {
        FiyatDokumu Uret(FiyatTalebi talep);
    }

    /// <summary>
    /// Temel bileşen: MEVCUT IFiyatHesaplayici'yi (kategori farkı + uzun dönem indirimi) olduğu gibi kullanır,
    /// sonucunu kalemlere böler. Eski hesap hiç değişmez.
    /// </summary>
    public sealed class KiraFiyatDokumuUretici : IFiyatDokumuUretici
    {
        public FiyatDokumu Uret(FiyatTalebi talep)
        {
            IFiyatHesaplayici hesaplayici = FiyatHesaplayiciFabrikasi.Olustur(talep.Arac.Kategori);
            FiyatOzeti ozet = hesaplayici.OzetHesapla(talep.Arac.GunlukUcret, talep.GunSayisi);

            var kalemler = new List<FiyatKalemi>
            {
                new(KalemTuru.AracKirasi, $"Araç kirası ({ozet.GunSayisi} gün × {ozet.GunlukUcret:N0} ₺)", ozet.AraTutar)
            };
            if (ozet.KategoriFarki != 0)
                kalemler.Add(new(KalemTuru.KategoriFarki, ozet.KategoriAciklama, ozet.KategoriFarki));
            if (ozet.UzunDonemUygulandi)
                kalemler.Add(new(KalemTuru.UzunDonemIndirimi, "Uzun dönem indirimi", -ozet.UzunDonemIndirimi));

            return new FiyatDokumu(ozet.GunSayisi, kalemler);
        }
    }

    /// <summary>
    /// Decorator'ların ortak atası: içindeki (sarılan) üreticiyi tutar, önce onun sonucunu alır.
    /// Alt sınıflar sadece kendi ekleyeceği kalemleri yazar.
    /// </summary>
    public abstract class FiyatDokumuDecorator : IFiyatDokumuUretici
    {
        private readonly IFiyatDokumuUretici _ic;

        protected FiyatDokumuDecorator(IFiyatDokumuUretici ic) => _ic = ic;

        public FiyatDokumu Uret(FiyatTalebi talep) => Genislet(_ic.Uret(talep), talep);

        /// <summary>İçteki dökümü alıp yeni kalemler eklenmiş döküm döndürür.</summary>
        protected abstract FiyatDokumu Genislet(FiyatDokumu ic, FiyatTalebi talep);
    }

    /// <summary>Kampanya indirimini ekler. YALNIZCA araç kirasına (kira + kategori farkı − uzun dönem) uygulanır; güvence ve ek hizmetlere uygulanmaz.</summary>
    public sealed class KampanyaKoduDecorator : FiyatDokumuDecorator
    {
        public KampanyaKoduDecorator(IFiyatDokumuUretici ic) : base(ic) { }

        protected override FiyatDokumu Genislet(FiyatDokumu ic, FiyatTalebi talep)
        {
            if (talep.Kampanya is not { IndirimOrani: > 0 } k)
                return ic;

            decimal indirim = Math.Round(ic.KiraAraToplami * k.IndirimOrani, 2);
            return ic.Ekle(new FiyatKalemi(KalemTuru.KampanyaIndirimi, $"Kampanya indirimi ({k.Kod}, %{k.IndirimOrani * 100:0.##})", -indirim));
        }
    }

    /// <summary>Güvence paketinin günlük ücretini gün sayısıyla çarpıp ekler (Lüks'te paket ücreti 2 katıdır).</summary>
    public sealed class GuvencePaketiDecorator : FiyatDokumuDecorator
    {
        public GuvencePaketiDecorator(IFiyatDokumuUretici ic) : base(ic) { }

        protected override FiyatDokumu Genislet(FiyatDokumu ic, FiyatTalebi talep)
        {
            if (talep.Guvence is not { } paket)
                return ic;

            decimal gunluk = paket.GunlukUcretHesapla(talep.Arac.Kategori?.Ad);
            decimal tutar = Math.Round(gunluk * talep.GunSayisi, 2);
            string ad = gunluk == 0 ? $"{paket.Ad} (kira bedeline dahil)" : $"{paket.Ad} ({talep.GunSayisi} gün × {gunluk:N0} ₺)";
            return ic.Ekle(new FiyatKalemi(KalemTuru.Guvence, ad, tutar));
        }
    }

    /// <summary>Seçilen her ek hizmeti ayrı kalem olarak ekler. Kampanya navigasyonu ücretsiz yapıyorsa o kalem 0 ₺ olur.</summary>
    public sealed class EkHizmetDecorator : FiyatDokumuDecorator
    {
        public const string NavigasyonAdi = "Navigasyon";

        public EkHizmetDecorator(IFiyatDokumuUretici ic) : base(ic) { }

        protected override FiyatDokumu Genislet(FiyatDokumu ic, FiyatTalebi talep)
        {
            var kalemler = new List<FiyatKalemi>();
            foreach (EkHizmet h in talep.EkHizmetler)
            {
                bool ucretsiz = talep.Kampanya is { NavigasyonUcretsiz: true } &&
                                string.Equals(h.Ad, NavigasyonAdi, StringComparison.OrdinalIgnoreCase);
                decimal tutar = ucretsiz ? 0 : Math.Round(h.GunlukUcret * talep.GunSayisi, 2);
                string ad = ucretsiz
                    ? $"{h.Ad} (kampanya: ücretsiz)"
                    : $"{h.Ad} ({talep.GunSayisi} gün × {h.GunlukUcret:N0} ₺)";
                kalemler.Add(new FiyatKalemi(KalemTuru.EkHizmet, ad, tutar));
            }
            return kalemler.Count == 0 ? ic : ic.Ekle(kalemler.ToArray());
        }
    }

    /// <summary>
    /// Decorator zincirini kurar: temel hesap → kampanya → güvence → ek hizmetler.
    /// Her sarmalayıcı bir öncekini içine alır; sırayı tek yerde toplamak için fabrika kullanılır.
    /// </summary>
    public static class FiyatDokumuFabrikasi
    {
        public static IFiyatDokumuUretici Olustur()
        {
            IFiyatDokumuUretici uretici = new KiraFiyatDokumuUretici();
            uretici = new KampanyaKoduDecorator(uretici);
            uretici = new GuvencePaketiDecorator(uretici);
            uretici = new EkHizmetDecorator(uretici);
            return uretici;
        }

        public static FiyatDokumu Hesapla(FiyatTalebi talep) => Olustur().Uret(talep);
    }
}
