using System.Drawing;
using DevExpress.XtraEditors;

namespace RentACar.UI
{
    /// <summary>
    /// Markanın renk ve yazı tipi sabitleri. Uygulamadaki her renk/yazı tipi buradan alınır;
    /// görünümü değiştirmek için sadece bu dosyayı düzenlemek yeterlidir.
    /// </summary>
    public static class Tema
    {
        // Koyu DevExpress teması: WXI + "Darkness" paleti
        public const string SkinAdi = "WXI";
        public const string PaletAdi = "Darkness";

        // Marka renkleri
        public static readonly Color Altin = ColorTranslator.FromHtml("#C9A45C");   // vurgu rengi
        public static readonly Color KoyuZemin = Color.FromArgb(24, 24, 26);        // açılış ekranı, yer tutucu
        public static readonly Color PanelZemin = Color.FromArgb(38, 38, 42);
        public static readonly Color AcikYazi = Color.White;
        public static readonly Color SolukYazi = Color.FromArgb(160, 160, 165);
        public static readonly Color AltinUstuYazi = Color.FromArgb(28, 22, 10);    // altın zemin üzerindeki yazı

        // Durum renkleri
        public static readonly Color Basarili = Color.FromArgb(76, 175, 120);
        public static readonly Color Uyari = Color.FromArgb(232, 150, 60);
        public static readonly Color Tehlike = Color.FromArgb(224, 96, 96);

        // Listelerde vurgulanan satırlar
        public static readonly Color KiradaZemin = Color.FromArgb(74, 61, 34);
        public static readonly Color KiradaYazi = Color.FromArgb(240, 213, 150);
        public static readonly Color AktifZemin = Color.FromArgb(36, 72, 52);
        public static readonly Color AktifYazi = Color.FromArgb(190, 235, 205);

        // Windows 11'de "Segoe UI Variable" vardır; yoksa klasik "Segoe UI" kullanılır
        public static readonly string YaziTipiAdi = YaziTipiSec("Segoe UI Variable Text", "Segoe UI");
        public static readonly string BaslikYaziTipiAdi = YaziTipiSec("Segoe UI Variable Display", "Segoe UI");

        /// <summary>Normal metinler için yazı tipi.</summary>
        public static Font Yazi(float boyut, FontStyle stil = FontStyle.Regular) => new(YaziTipiAdi, boyut, stil);

        /// <summary>Başlık ve büyük rakamlar için yazı tipi.</summary>
        public static Font Baslik(float boyut, FontStyle stil = FontStyle.Bold) => new(BaslikYaziTipiAdi, boyut, stil);

        /// <summary>Altın vurgu rengini ve yazı tipini tüm DevExpress kontrollerine uygular (formlardan önce çağrılır).</summary>
        public static void Uygula()
        {
            WindowsFormsSettings.TrackWindowsAccentColor = DevExpress.Utils.DefaultBoolean.False;
            WindowsFormsSettings.SetAccentColor(Altin);
            WindowsFormsSettings.DefaultFont = Yazi(9.75F);
            WindowsFormsSettings.DefaultMenuFont = Yazi(9.75F);
        }

        // Bilgisayarda yüklü olan ilk yazı tipini seçer
        private static string YaziTipiSec(string tercih, string yedek)
        {
            using var yazi = new Font(tercih, 10F);
            return yazi.Name == tercih ? tercih : yedek;
        }
    }
}
