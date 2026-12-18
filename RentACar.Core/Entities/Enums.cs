namespace RentACar.Entities
{
    // Enum'lar sabit seçenekleri tip güvenli şekilde tutar (yanlış değer girilemez).

    /// <summary>Aracın o anki durumu.</summary>
    public enum AracDurumu
    {
        Musait,
        Kirada,
        Bakimda
    }

    /// <summary>Kiralama işleminin durumu.</summary>
    public enum KiralamaDurumu
    {
        Aktif,
        Tamamlandi,
        Iptal
    }

    /// <summary>Aracın yakıt tipi.</summary>
    public enum YakitTipi
    {
        Benzin,
        Dizel,
        LPG,
        Hibrit,
        Elektrik
    }

    /// <summary>Aracın vites tipi.</summary>
    public enum VitesTipi
    {
        Manuel,
        Otomatik
    }

    /// <summary>Ödemenin yapılış şekli.</summary>
    public enum OdemeTipi
    {
        Nakit,
        Kart
    }
}

namespace RentACar.Entities
{
    /// <summary>Giriş yapan kullanıcının rolü (misafir veritabanında tutulmaz; giriş yapmamış kişidir).</summary>
    public enum KullaniciRolu
    {
        Yonetici,
        Musteri
    }
}
