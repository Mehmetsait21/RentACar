namespace RentACar.Business
{
    /// <summary>
    /// Oturumların ortak soyut sınıfı (kalıtım). Alt sınıflar sadece "hangi menüler" ve "hangi işlemler"
    /// kümelerini bildirir; kontrol mantığı burada tek yerde yazılır.
    /// </summary>
    public abstract class Oturum : IOturum
    {
        public abstract string GorunenAd { get; }
        public abstract string RolAdi { get; }
        public virtual bool GirisYapildi => true;
        public virtual int? MusteriId => null;
        public abstract MenuOgesi BaslangicSayfasi { get; }

        // Her rol kendi izinlerini kendisi belirler
        protected abstract IReadOnlySet<MenuOgesi> GorunenMenuler { get; }
        protected abstract IReadOnlySet<Islem> IzinliIslemler { get; }

        public bool MenuGorebilir(MenuOgesi oge) => GorunenMenuler.Contains(oge);

        public bool Yapabilir(Islem islem) => IzinliIslemler.Contains(islem);
    }

    /// <summary>Yönetici: tüm menüleri görür, araç ve müşteri yönetimi yapabilir.</summary>
    public sealed class YoneticiOturumu : Oturum
    {
        private static readonly IReadOnlySet<MenuOgesi> Menuler = new HashSet<MenuOgesi>
        {
            MenuOgesi.AnaSayfa, MenuOgesi.Araclar, MenuOgesi.Kirala, MenuOgesi.Kiralamalar, MenuOgesi.Musteriler,
            MenuOgesi.Kategoriler, MenuOgesi.Kampanyalar, MenuOgesi.Subelerimiz, MenuOgesi.AracAsistani, MenuOgesi.Gorunum
        };

        private static readonly IReadOnlySet<Islem> Islemler = new HashSet<Islem>
        {
            Islem.AracEkleDuzenleSil, Islem.MusteriAdinaKiralamaBaslat, Islem.YonetimOzetiniGor, Islem.DemoVeriYukle
        };

        private readonly string _kullaniciAdi;

        public YoneticiOturumu(string kullaniciAdi) => _kullaniciAdi = kullaniciAdi;

        public override string GorunenAd => _kullaniciAdi;
        public override string RolAdi => "Yönetici";
        public override MenuOgesi BaslangicSayfasi => MenuOgesi.AnaSayfa;
        protected override IReadOnlySet<MenuOgesi> GorunenMenuler => Menuler;
        protected override IReadOnlySet<Islem> IzinliIslemler => Islemler;
    }

    /// <summary>Müşteri: araçlara bakar, kendi adına kiralar, sadece kendi rezervasyonlarını ve profilini görür.</summary>
    public sealed class MusteriOturumu : Oturum
    {
        private static readonly IReadOnlySet<MenuOgesi> Menuler = new HashSet<MenuOgesi>
        {
            MenuOgesi.AnaSayfa, MenuOgesi.Araclar, MenuOgesi.Kirala, MenuOgesi.Kampanyalar, MenuOgesi.Subelerimiz,
            MenuOgesi.AracAsistani, MenuOgesi.Rezervasyonlarim, MenuOgesi.Profilim
        };

        private static readonly IReadOnlySet<Islem> Islemler = new HashSet<Islem> { Islem.KendiAdinaKiralamaBaslat };

        private readonly string _adSoyad;
        private readonly int _musteriId;

        public MusteriOturumu(string adSoyad, int musteriId)
        {
            _adSoyad = adSoyad;
            _musteriId = musteriId;
        }

        public override string GorunenAd => _adSoyad;
        public override string RolAdi => "Müşteri";
        public override int? MusteriId => _musteriId;
        public override MenuOgesi BaslangicSayfasi => MenuOgesi.AnaSayfa;
        protected override IReadOnlySet<MenuOgesi> GorunenMenuler => Menuler;
        protected override IReadOnlySet<Islem> IzinliIslemler => Islemler;
    }

    /// <summary>Misafir: giriş yapmamış ziyaretçi. Sadece vitrini gezebilir; kiralamak için giriş yapmalıdır.</summary>
    public sealed class MisafirOturumu : Oturum
    {
        private static readonly IReadOnlySet<MenuOgesi> Menuler = new HashSet<MenuOgesi>
        {
            MenuOgesi.Araclar, MenuOgesi.Kampanyalar, MenuOgesi.Subelerimiz, MenuOgesi.AracAsistani
        };

        private static readonly IReadOnlySet<Islem> Islemler = new HashSet<Islem>();

        public override string GorunenAd => "Misafir";
        public override string RolAdi => "Misafir";
        public override bool GirisYapildi => false;
        public override MenuOgesi BaslangicSayfasi => MenuOgesi.Araclar;
        protected override IReadOnlySet<MenuOgesi> GorunenMenuler => Menuler;
        protected override IReadOnlySet<Islem> IzinliIslemler => Islemler;
    }
}
