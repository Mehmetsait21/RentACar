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
        Kart,
        Havale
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

namespace RentACar.Entities
{
    /// <summary>Hasar kaydının türü.</summary>
    public enum HasarTuru
    {
        Kaza,
        Hasar,
        CamLastik,
        Hirsizlik
    }

    /// <summary>Hasar kaydının işlem durumu.</summary>
    public enum HasarDurumu
    {
        Bildirildi,
        Acik,
        SigortayaBildirildi,
        Kapandi
    }
}

namespace RentACar.Entities
{
    /// <summary>Aracın poliçe / muayene belgelerinin genel durumu.</summary>
    public enum PoliceDurumu
    {
        Gecerli,
        Yaklasiyor,     // 30 gün içinde bitecek
        SuresiDoldu
    }
}
