namespace RentACar.Business.FiyatHesaplama
{
    /// <summary>Fiyat dökümündeki satırın türü.</summary>
    public enum KalemTuru
    {
        AracKirasi,
        KategoriFarki,
        UzunDonemIndirimi,
        KampanyaIndirimi,
        Guvence,
        EkHizmet,
        GecikmeUcreti,   // yalnızca geç teslim edilmiş kayıtlı kiralamalarda
        FiyatFarki       // araç ücreti kiralamadan sonra değiştiyse, kayıtlı toplamla farkı
    }

    /// <summary>Fiyat dökümünün tek satırı. İndirimler negatif tutarlıdır.</summary>
    public sealed record FiyatKalemi(KalemTuru Tur, string Ad, decimal Tutar);

    /// <summary>
    /// Fiyat hesabının sonuç nesnesi: kalem kalem döküm ve toplam.
    /// Decorator'lar bu dökümü sarar ve yeni kalemler ekleyerek yeni bir döküm üretir (nesne değişmezdir).
    /// </summary>
    public sealed class FiyatDokumu
    {
        public FiyatDokumu(int gunSayisi, IEnumerable<FiyatKalemi> kalemler)
        {
            GunSayisi = gunSayisi;
            Kalemler = kalemler.ToList();
        }

        public int GunSayisi { get; }
        public IReadOnlyList<FiyatKalemi> Kalemler { get; }

        /// <summary>Tüm kalemlerin toplamı (kuruş hassasiyetinde).</summary>
        public decimal Toplam => Math.Round(Kalemler.Sum(k => k.Tutar), 2);

        /// <summary>Verilen türdeki kalemlerin toplamı (yoksa 0).</summary>
        public decimal TurToplami(KalemTuru tur) => Kalemler.Where(k => k.Tur == tur).Sum(k => k.Tutar);

        public decimal AracKirasi => TurToplami(KalemTuru.AracKirasi);
        public decimal KategoriFarki => TurToplami(KalemTuru.KategoriFarki);
        public decimal UzunDonemIndirimi => -TurToplami(KalemTuru.UzunDonemIndirimi);
        public decimal KampanyaIndirimi => -TurToplami(KalemTuru.KampanyaIndirimi);
        public decimal Guvence => TurToplami(KalemTuru.Guvence);
        public decimal EkHizmetToplami => TurToplami(KalemTuru.EkHizmet);

        /// <summary>Tüm indirimlerin toplamı (pozitif sayı).</summary>
        public decimal IndirimToplami => UzunDonemIndirimi + KampanyaIndirimi;

        /// <summary>Araç kirası kısmı: kira + kategori farkı − uzun dönem indirimi (kampanya yalnızca buna uygulanır).</summary>
        public decimal KiraAraToplami => AracKirasi + KategoriFarki - UzunDonemIndirimi;

        /// <summary>Yeni kalem eklenmiş, yeni bir döküm üretir.</summary>
        public FiyatDokumu Ekle(params FiyatKalemi[] yeni) => new(GunSayisi, Kalemler.Concat(yeni));
    }
}
