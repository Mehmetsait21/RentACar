using DevExpress.XtraLayout;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Müşteri ekleme ve düzenleme penceresi: Kimlik, İletişim ve Ehliyet bölümleri. Alanlar ve doğrulama
    /// Profilim ile ortak olan MusteriAlanlari'ndan gelir; hatalar alanın yanında görünür.
    /// Müşteriler sayfası ve kiralama sihirbazındaki "Yeni müşteri ekle" aynı pencereyi açar.
    /// </summary>
    public sealed class MusteriDuzenleForm : KucukIslemFormu
    {
        private readonly MusteriServisi _servis = new();
        private readonly MusteriAlanlari _alanlar;
        private readonly Musteri? _duzenlenen;

        /// <summary>Kaydedilen müşteri (pencere onaylanmadıysa null).</summary>
        public Musteri? Musteri { get; private set; }

        public MusteriDuzenleForm(Musteri? duzenlenen = null)
            : base(duzenlenen == null ? "Yeni Müşteri" : "Müşteriyi Düzenle", 46)
        {
            _duzenlenen = duzenlenen;
            _alanlar = new MusteriAlanlari(this);
            Bilgi.Text = duzenlenen == null ? Soluk("Kiralama için doğum ve ehliyet tarihleri gereklidir.") : $"<b>{duzenlenen.AdSoyad}</b>";

            var duzen = new LayoutControl();
            duzen.BeginUpdate();
            try
            {
                duzen.Root.GroupBordersVisible = false;
                Bolum(duzen, "Kimlik", ("Ad", _alanlar.Ad), ("Soyad", _alanlar.Soyad), ("TC Kimlik No", _alanlar.Tc), ("Doğum Tarihi", _alanlar.DogumTarihi));
                Bolum(duzen, "İletişim", ("Telefon", _alanlar.Telefon), ("E-posta", _alanlar.Eposta));
                Bolum(duzen, "Ehliyet", ("Ehliyet No", _alanlar.EhliyetNo), ("Ehliyet Alış Tarihi", _alanlar.EhliyetTarihi));
            }
            finally { duzen.EndUpdate(); }

            Kur(duzenlenen == null ? "Müşteriyi Ekle" : "Kaydet", duzen, 520);
            if (duzenlenen != null) _alanlar.Doldur(duzenlenen);
        }

        private static void Bolum(LayoutControl duzen, string ad, params (string Etiket, Control Alan)[] alanlar)
        {
            LayoutControlGroup grup = duzen.Root.AddGroup(ad);
            foreach (var (etiket, alan) in alanlar) grup.AddItem(etiket, alan);
        }

        protected override bool Uygula()
        {
            if (_alanlar.Dogrula() is not { } taslak) return false;   // hatalar alanların yanında
            try
            {
                if (_duzenlenen == null)
                {
                    _servis.Ekle(taslak);
                    Musteri = taslak;
                }
                else
                {
                    MusteriAlanlari.Aktar(taslak, _duzenlenen);
                    _servis.Guncelle(_duzenlenen);   // kural bozulursa servis eski değerleri geri yükler
                    Musteri = _duzenlenen;
                }
                return true;
            }
            catch (IsKuraliException ex)
            {
                _alanlar.TcHatasi(ex.Message);   // tek iş kuralı: aynı TC ile ikinci müşteri olamaz
                return false;
            }
        }
    }
}
