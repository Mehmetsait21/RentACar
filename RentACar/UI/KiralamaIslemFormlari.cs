using System.Drawing;
using System.Globalization;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using DevExpress.XtraLayout;
using RentACar.Business;
using RentACar.Business.Odemeler;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Ödeme Al / Teslim Al gibi küçük işlem pencerelerinin ortak temeli: üstte bilgi yazısı, ortada alanlar,
    /// altta Vazgeç ve ana düğme. Alt sınıf alanlarını verir ve Uygula'yı yazar (şablon metot).
    /// </summary>
    public abstract class KucukIslemFormu : XtraForm
    {
        private static readonly CultureInfo Tr = new("tr-TR");
        protected static string Para(decimal tutar) => tutar.ToString("N2", Tr) + " ₺";
        protected static string Soluk(string metin) => $"<color={ColorTranslator.ToHtml(Tema.SolukYazi)}>{metin}</color>";
        protected static string Renkli(string metin, Color renk) => $"<color={ColorTranslator.ToHtml(renk)}>{metin}</color>";

        protected LabelControl Bilgi { get; }
        protected SimpleButton AnaDugme { get; private set; } = null!;
        protected DXErrorProvider Hata { get; } = new();

        protected KucukIslemFormu(string baslik, int bilgiYuksekligi)
        {
            Text = baslik;
            Icon = UygulamaSimgesi.Al();
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            Hata.ContainerControl = this;

            Bilgi = new LabelControl
            {
                Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = bilgiYuksekligi,
                AllowHtmlString = true, Padding = new Padding(20, 14, 20, 0)
            };
            Bilgi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;
            Bilgi.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        }

        /// <summary>Alanları ve düğmeleri kurar; pencere yüksekliği alan sayısına göre hesaplanır.</summary>
        protected void Kur(string anaDugmeYazisi, params (string Etiket, Control Alan)[] alanlar)
        {
            var duzen = new LayoutControl { Dock = DockStyle.Fill };
            duzen.BeginUpdate();
            try { foreach (var (etiket, alan) in alanlar) duzen.AddItem(etiket, alan); }
            finally { duzen.EndUpdate(); }
            Kur(anaDugmeYazisi, duzen, 460);
        }

        /// <summary>Bölümleri kendisi kuran pencereler (ör. müşteri kartı) hazır düzenini verir.</summary>
        protected void Kur(string anaDugmeYazisi, LayoutControl duzen, int genislik)
        {
            duzen.Dock = DockStyle.Fill;
            AnaDugme = FormYardimci.Dugme(anaDugmeYazisi, Simgeler.Baslat, Tamam);
            AnaDugme.Dock = DockStyle.Fill;
            FormYardimci.DugmeyiOneCikar(AnaDugme);
            var vazgec = FormYardimci.Dugme("Vazgeç", Simgeler.Iptal, Close);
            vazgec.Dock = DockStyle.Left;
            vazgec.Width = 120;
            var alt = new Panel { Dock = DockStyle.Bottom, Height = 62, Padding = new Padding(16, 10, 16, 12) };
            alt.Controls.Add(AnaDugme);
            alt.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 10 });
            alt.Controls.Add(vazgec);

            Controls.Add(duzen);
            Controls.Add(Bilgi);
            Controls.Add(alt);
            AcceptButton = AnaDugme;
            Olcek.Uygula(this);   // önce ölçek: aşağıdaki yükseklikler artık gerçek pikseldir
            ClientSize = new Size(Olcek.Px(genislik), Bilgi.Height + duzen.Root.MinSize.Height + alt.Height + Olcek.Px(12));
            PencereYerlesimi.EkranaSigdir(this);   // sığmazsa küçülür, alanlar LayoutControl içinde kaydırılır
        }

        /// <summary>İşlemi yapar. false dönerse pencere açık kalır (alan hatası gösterilmiştir).</summary>
        protected abstract bool Uygula();

        private void Tamam()
        {
            try
            {
                if (Uygula()) DialogResult = DialogResult.OK;
            }
            catch (IsKuraliException ex) { FormYardimci.UyariGoster(ex.Message); }
            catch (ArgumentException ex) { FormYardimci.UyariGoster(ex.Message); }
            catch (Exception ex) { FormYardimci.HataGoster($"{Text} işlemi sırasında bir hata oluştu:\n" + ex.Message); }
        }
    }

    /// <summary>Kiralamaya ödeme alma penceresi; tutar kalan borçla dolu gelir, daha azı da alınabilir.</summary>
    public sealed class OdemeAlForm : KucukIslemFormu
    {
        private readonly OdemeServisi _servis = new();
        private readonly Kiralama _kiralama;
        private readonly SpinEdit _tutar = new();
        private readonly ImageComboBoxEdit _tip = new();

        /// <summary>Alınan ödeme (pencere onaylandıysa dolu).</summary>
        public Odeme? Odeme { get; private set; }

        public OdemeAlForm(Kiralama kiralama) : base("Ödeme Al", 134)
        {
            _kiralama = kiralama;
            decimal kalan = _servis.KalanBorcHesapla(kiralama.Id);
            string ust = $"<size=12><b>{kiralama.Musteri.AdSoyad}</b></size><br>{Soluk($"{kiralama.Arac.Marka} {kiralama.Arac.Model} · {kiralama.RezervasyonNo ?? "—"}")}<br>" +
                         $"Toplam: <b>{Para(kiralama.ToplamUcret)}</b>   Kalan borç: <b>{Renkli(Para(kalan), Tema.Uyari)}</b>";

            _tutar.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            _tutar.Properties.DisplayFormat.FormatString = "#,##0.00 ₺";
            _tutar.Properties.Mask.EditMask = "N2";
            _tutar.Properties.MinValue = 0.01m;
            _tutar.Properties.MaxValue = Math.Max(kalan, 0.01m);   // kalan borçtan fazlası yazılamaz
            _tutar.Value = Math.Max(kalan, 0.01m);
            EnumYardimci.Doldur(_tip.Properties, Enum.GetValues<OdemeTipi>(), EnumYardimci.Metin);

            Kur("Ödemeyi Al", ("Tutar", _tutar), ("Ödeme Tipi", _tip));
            // Açıklama ve düğme yazısı seçilen yöntemin kendisinden gelir; burada "kart mı?" diye tip karşılaştırması yapılmaz
            _tip.EditValueChanged += (s, e) =>
            {
                IOdemeYontemi yontem = SeciliYontem();
                Bilgi.Text = $"{ust}<br>{Soluk(yontem.Aciklama)}";
                AnaDugme.Text = yontem.KartBilgisiGerekir ? "Kart Ekranına Geç" : "Ödemeyi Al";
            };
            _tip.EditValue = OdemeTipi.Nakit;
        }

        private IOdemeYontemi SeciliYontem() => OdemeYontemiFabrikasi.Olustur((OdemeTipi)_tip.EditValue!);

        protected override bool Uygula()
        {
            IOdemeYontemi yontem = SeciliYontem();
            if (!yontem.KartBilgisiGerekir)
            {
                Kaydet(yontem);
                return true;
            }
            using var kartEkrani = new KartOdemeForm(_tutar.Value, Kaydet);   // kart onaylanırsa Kaydet çalışır
            return kartEkrani.ShowDialog(this) == DialogResult.OK;
        }

        private void Kaydet(IOdemeYontemi yontem) => Odeme = _servis.OdemeEkle(_kiralama.Id, _tutar.Value, yontem);
    }

    /// <summary>Araç teslim alma penceresi: tarih ve kilometre girilir, gecikme ücreti kaydetmeden önce gösterilir.</summary>
    public sealed class TeslimAlForm : KucukIslemFormu
    {
        private readonly KiralamaServisi _servis = new();
        private readonly Kiralama _kiralama;
        private readonly DateEdit _tarih = new();
        private readonly SpinEdit _km = new();

        /// <summary>Uygulanan gecikme ücreti (gecikme yoksa 0).</summary>
        public decimal GecikmeUcreti { get; private set; }

        public TeslimAlForm(Kiralama kiralama) : base("Teslim Al", 128)
        {
            _kiralama = kiralama;
            _tarih.Properties.MinValue = kiralama.BaslangicTarihi.Date;
            _tarih.Properties.MaxValue = DateTime.Today;
            _tarih.Properties.Mask.EditMask = "dd.MM.yyyy";
            _tarih.Properties.Mask.UseMaskAsDisplayFormat = true;
            _tarih.EditValue = DateTime.Today;
            _km.Properties.IsFloatValue = false;
            _km.Properties.MinValue = kiralama.Arac.Kilometre;   // km geriye gidemez
            _km.Properties.MaxValue = 2_000_000;
            _km.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
            _km.Properties.DisplayFormat.FormatString = "#,##0 km";
            _km.Value = kiralama.Arac.Kilometre;

            Kur("Teslim Al", ("Teslim Tarihi", _tarih), ("Teslim Kilometresi", _km));
            _tarih.EditValueChanged += (s, e) => OnizlemeyiYaz();
            OnizlemeyiYaz();
        }

        // Seçilen tarihe göre gecikme ve yeni toplam; hiçbir şey kaydetmez
        private void OnizlemeyiYaz()
        {
            string ust = $"<size=12><b>{_kiralama.Arac.Marka} {_kiralama.Arac.Model}</b></size>  {Soluk(_kiralama.Arac.Plaka)}<br>" +
                         $"{Soluk($"{_kiralama.Musteri.AdSoyad} · planlanan iade {_kiralama.BitisTarihi:dd.MM.yyyy}")}<br>";
            try
            {
                if (_tarih.EditValue is not DateTime tarih) { Bilgi.Text = ust; AnaDugme.Enabled = false; return; }
                TeslimOnizlemesi o = _servis.TeslimOnizle(_kiralama.Id, tarih);
                Bilgi.Text = ust + (o.GecikmeGunu == 0
                    ? Renkli("Zamanında teslim: ek ücret yok.", Tema.Basarili)
                    : Renkli($"{o.GecikmeGunu} gün gecikme, ek ücret: <b>{Para(o.GecikmeUcreti)}</b>", Tema.Tehlike)) +
                    $"<br>Yeni toplam: <b>{Para(o.YeniToplam)}</b>";
                AnaDugme.Enabled = true;
            }
            catch (IsKuraliException ex)
            {
                Bilgi.Text = ust + Renkli(ex.Message, Tema.Uyari);
                AnaDugme.Enabled = false;
            }
        }

        protected override bool Uygula()
        {
            if (_tarih.EditValue is not DateTime tarih)
            {
                Hata.SetError(_tarih, "Teslim tarihini seçin.", ErrorType.Warning);
                return false;
            }
            GecikmeUcreti = _servis.TeslimAl(_kiralama.Id, tarih, (int)_km.Value);
            return true;
        }
    }
}
