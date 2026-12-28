namespace RentACar.Business
{
    /// <summary>Ana pencerenin sol menüsündeki öğeler. Hangi rolün hangisini göreceğini oturum sınıfları belirler.</summary>
    public enum MenuOgesi
    {
        AnaSayfa,
        Araclar,
        Kirala,
        Kiralamalar,
        Musteriler,
        Kategoriler,
        Kampanyalar,
        Subelerimiz,
        AracAsistani,
        Gorunum,
        Rezervasyonlarim,
        Profilim
    }

    /// <summary>Oturumun izin verebileceği işlemler (menüden bağımsız, ekran içindeki yetkiler).</summary>
    public enum Islem
    {
        AracEkleDuzenleSil,       // Yeni Araç / Düzenle / Sil
        MusteriAdinaKiralamaBaslat,   // yönetici: müşteri seçerek kiralama başlatır
        KendiAdinaKiralamaBaslat,     // müşteri: kendi hesabıyla kiralama başlatır
        YonetimOzetiniGor,         // Ana Sayfa'daki tahsilat, grafik ve tüm kiralamalar
        DemoVeriYukle              // Ana Sayfa'daki "Demo Verilerini Yükle" düğmesi
    }

    /// <summary>
    /// Bir oturumun (kimin, hangi yetkiyle) arayüzü. Üç sınıf bu arayüzü uygular:
    /// YoneticiOturumu, MusteriOturumu, MisafirOturumu. Arayüz kodu rolü kontrol etmez ("if rol == ...");
    /// sadece oturuma "bunu görebilir misin / yapabilir misin?" diye sorar. (Çok biçimlilik)
    /// </summary>
    public interface IOturum
    {
        /// <summary>Menünün altında görünen ad (misafirde "Misafir").</summary>
        string GorunenAd { get; }

        /// <summary>"Yönetici", "Müşteri" veya "Misafir".</summary>
        string RolAdi { get; }

        bool GirisYapildi { get; }

        /// <summary>Müşteri hesabında bağlı müşteri kaydının Id'si; diğerlerinde null.</summary>
        int? MusteriId { get; }

        /// <summary>Oturum açılınca ilk gösterilecek sayfa.</summary>
        MenuOgesi BaslangicSayfasi { get; }

        bool MenuGorebilir(MenuOgesi oge);

        bool Yapabilir(Islem islem);
    }
}
