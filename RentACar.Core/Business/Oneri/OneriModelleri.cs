using RentACar.Business.FiyatHesaplama;
using RentACar.Entities;

namespace RentACar.Business.Oneri
{
    /// <summary>Sohbetteki mesajın sahibi.</summary>
    public enum SohbetRolu
    {
        Kullanici,
        Asistan
    }

    /// <summary>Sohbet geçmişindeki tek mesaj. Yalnızca bellekte tutulur, hiçbir yere kaydedilmez.</summary>
    public sealed record SohbetMesaji(SohbetRolu Rol, string Metin);

    /// <summary>
    /// Kullanıcının isteği: serbest yazı, kiralama tarihleri ve (varsa) önceki sohbet mesajları.
    /// Müşteri bilgisi içermez.
    /// </summary>
    public sealed record OneriIstegi(string Metin, DateTime Baslangic, DateTime Bitis,
        IReadOnlyList<SohbetMesaji>? Gecmis = null)
    {
        /// <summary>Yapay zekâya bağlam olarak en fazla bu kadar önceki mesaj gönderilir.</summary>
        public const int BaglamMesajSayisi = 6;

        /// <summary>Kiralamadaki gün hesabıyla aynı kural kullanılır.</summary>
        public int GunSayisi =>
            new Kiralama { BaslangicTarihi = Baslangic.Date, BitisTarihi = Bitis.Date }.GunSayisi;

        /// <summary>Bağlam olarak kullanılacak son mesajlar (en eskiden en yeniye).</summary>
        public IReadOnlyList<SohbetMesaji> SonMesajlar =>
            (Gecmis ?? Array.Empty<SohbetMesaji>()).TakeLast(BaglamMesajSayisi).ToList();

        /// <summary>Sohbetteki tüm kullanıcı yazıları (önceki + şimdiki); kural tabanlı motor ve yolculuk analizi bunu kullanır.</summary>
        public string KullaniciMetinleri =>
            string.Join(" ", SonMesajlar.Where(m => m.Rol == SohbetRolu.Kullanici).Select(m => m.Metin).Append(Metin));
    }

    /// <summary>Hangi motorun öneri ürettiği.</summary>
    public enum OneriMotoru
    {
        Gemini,
        KuralTabanli
    }

    /// <summary>Tek bir öneri: araç, uyum puanı, gerekçeler ve önerilen güvence paketi adı.</summary>
    public sealed record AracOnerisi(Arac Arac, string Gerekce, decimal ToplamUcret)
    {
        /// <summary>0-100 arası uyum puanı.</summary>
        public int UyumPuani { get; init; }

        /// <summary>2-3 maddelik gerekçe listesi (Gerekce, bunların tek metne birleşmiş halidir).</summary>
        public IReadOnlyList<string> Gerekceler { get; init; } = Array.Empty<string>();

        /// <summary>Önerilen güvence paketinin adı (Temel/Standart/Tam Güvence); boşsa varsayılan kullanılır.</summary>
        public string? OnerilenGuvence { get; init; }

        /// <summary>
        /// Ücreti yapay zekâya sormayız; kiralamada kullanılan IFiyatHesaplayici ile biz hesaplarız.
        /// </summary>
        public static AracOnerisi Olustur(Arac arac, string gerekce, OneriIstegi istek) =>
            new(arac, gerekce, FiyatHesapla(arac, istek));

        public static decimal FiyatHesapla(Arac arac, OneriIstegi istek) =>
            FiyatHesaplayiciFabrikasi.Olustur(arac.Kategori).Hesapla(arac.GunlukUcret, istek.GunSayisi);
    }

    /// <summary>Öneri listesi, kullanılan motor ve (varsa) kullanıcıya gösterilecek bilgi notu.</summary>
    public sealed record OneriSonucu(IReadOnlyList<AracOnerisi> Oneriler, OneriMotoru Motor, string? Not = null,
        string? ModelAdi = null)
    {
        /// <summary>Kısa açıklama metni (sohbette önerilerin üstünde gösterilir).</summary>
        public string? Aciklama { get; init; }

        /// <summary>Sohbetin devamı için çip önerileri ("Daha ekonomik" gibi).</summary>
        public IReadOnlyList<string> DevamOnerileri { get; init; } = Array.Empty<string>();

        /// <summary>Gemini denendi ama hata/kota/zaman aşımı nedeniyle kural tabanlı motora geçildiyse true.</summary>
        public bool YedegeGecildi { get; init; }

        // Gemini kullanıldıysa hangi modelin yanıt verdiği de yazılır: "Gemini (gemini-3.8-flash)"
        public string MotorAdi => Motor == OneriMotoru.Gemini
            ? (string.IsNullOrEmpty(ModelAdi) ? "Gemini" : $"Gemini ({ModelAdi})")
            : "Kural tabanlı";
    }
}
