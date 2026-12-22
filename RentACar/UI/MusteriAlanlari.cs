using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraEditors.Mask;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Müşteri bilgilerinin giriş alanları ve doğrulaması. Profilim sayfası ile müşteri ekle/düzenle penceresi
    /// aynı alanları kullanır. Her alan, Musteri'nin property set bloğunda denenir; hata alanın yanında gösterilir.
    /// </summary>
    public sealed class MusteriAlanlari
    {
        private readonly DXErrorProvider _hata = new();

        public TextEdit Ad { get; } = new();
        public TextEdit Soyad { get; } = new();
        public TextEdit Tc { get; } = new();
        public TextEdit Telefon { get; } = new();
        public TextEdit Eposta { get; } = new();
        public DateEdit DogumTarihi { get; } = new();
        public TextEdit EhliyetNo { get; } = new();
        public DateEdit EhliyetTarihi { get; } = new();

        public MusteriAlanlari(ContainerControl sahip)
        {
            _hata.ContainerControl = sahip;

            Tc.Properties.MaxLength = 11;
            Tc.Properties.Mask.MaskType = MaskType.RegEx;
            Tc.Properties.Mask.EditMask = "\\d{0,11}";   // yalnızca rakam
            Telefon.Properties.MaxLength = 20;
            Ipucu(Telefon, "0505 123 45 67");
            Telefon.Leave += (s, e) => Telefon.Text = MetinBicimi.Telefon(Telefon.Text);   // alandan çıkınca tek biçime çevrilir
            Eposta.Properties.MaxLength = 100;
            Ipucu(Eposta, "ornek@eposta.com (isteğe bağlı)");
            EhliyetNo.Properties.MaxLength = 20;

            TarihAyarla(DogumTarihi, DateTime.Today.AddYears(-18).AddDays(-1), "Doğum tarihini seçin");
            TarihAyarla(EhliyetTarihi, DateTime.Today, "Ehliyet alış tarihini seçin");

            // Alan değişince eski hata simgesi kalkar
            foreach (BaseEdit alan in Tumu)
                alan.EditValueChanged += (s, e) => _hata.SetError(alan, string.Empty);
        }

        private IEnumerable<BaseEdit> Tumu => new BaseEdit[] { Ad, Soyad, Tc, Telefon, Eposta, DogumTarihi, EhliyetNo, EhliyetTarihi };

        private static void Ipucu(TextEdit alan, string metin)
        {
            alan.Properties.NullValuePrompt = metin;
            alan.Properties.NullValuePromptShowForEmptyValue = true;
        }

        private static void TarihAyarla(DateEdit alan, DateTime enGec, string bosYazi)
        {
            alan.EditValue = null;
            alan.Properties.MaxValue = enGec;
            alan.Properties.NullText = bosYazi;
            alan.Properties.Mask.EditMask = "dd.MM.yyyy";
            alan.Properties.Mask.UseMaskAsDisplayFormat = true;
        }

        public void Doldur(Musteri m)
        {
            Ad.Text = m.Ad;
            Soyad.Text = m.Soyad;
            Tc.Text = m.TCKimlikNo;
            Telefon.Text = MetinBicimi.Telefon(m.Telefon);
            Eposta.Text = m.Eposta ?? string.Empty;
            DogumTarihi.EditValue = m.DogumTarihi;
            EhliyetNo.Text = m.EhliyetNo;
            EhliyetTarihi.EditValue = m.EhliyetTarihi;
            _hata.ClearErrors();
        }

        /// <summary>
        /// Tüm alanları geçici bir Musteri üzerinde dener; hatalıların yanına nedenini yazar.
        /// Hepsi geçerliyse taslağı, değilse null döndürür. Asıl kayda hata varken hiç dokunulmaz.
        /// </summary>
        public Musteri? Dogrula()
        {
            _hata.ClearErrors();
            var taslak = new Musteri();
            BaseEdit? ilkHatali = null;

            void Dene(BaseEdit alan, Action ata)
            {
                try { ata(); }
                catch (ArgumentException ex)
                {
                    _hata.SetError(alan, ex.Message, ErrorType.Warning);
                    ilkHatali ??= alan;
                }
            }

            Dene(Ad, () => taslak.Ad = Ad.Text);
            Dene(Soyad, () => taslak.Soyad = Soyad.Text);
            Dene(Tc, () => taslak.TCKimlikNo = Tc.Text);
            Dene(DogumTarihi, () => taslak.DogumTarihi = Tarih(DogumTarihi, "Doğum tarihi seçilmelidir."));
            Dene(Telefon, () => taslak.Telefon = MetinBicimi.Telefon(Telefon.Text));
            Dene(Eposta, () => taslak.Eposta = Eposta.Text);
            Dene(EhliyetNo, () => taslak.EhliyetNo = EhliyetNo.Text);
            Dene(EhliyetTarihi, () => taslak.EhliyetTarihi = Tarih(EhliyetTarihi, "Ehliyet tarihi seçilmelidir."));

            ilkHatali?.Focus();
            return ilkHatali == null ? taslak : null;
        }

        private static DateTime Tarih(DateEdit alan, string bosMesaji) =>
            alan.EditValue is DateTime t ? t.Date : throw new ArgumentException(bosMesaji);

        /// <summary>Doğrulanmış değerleri kayıtlı müşteriye aktarır.</summary>
        public static void Aktar(Musteri kaynak, Musteri hedef)
        {
            hedef.TCKimlikNo = kaynak.TCKimlikNo;
            hedef.Ad = kaynak.Ad;
            hedef.Soyad = kaynak.Soyad;
            hedef.Telefon = kaynak.Telefon;
            hedef.Eposta = kaynak.Eposta;
            hedef.DogumTarihi = kaynak.DogumTarihi;
            hedef.EhliyetNo = kaynak.EhliyetNo;
            hedef.EhliyetTarihi = kaynak.EhliyetTarihi;
        }

        /// <summary>İş kuralı hatasını ilgili alanın yanında gösterir (ör. aynı TC ile başka müşteri).</summary>
        public void TcHatasi(string mesaj)
        {
            _hata.SetError(Tc, mesaj, ErrorType.Warning);
            Tc.Focus();
        }
    }
}
