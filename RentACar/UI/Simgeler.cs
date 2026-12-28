using System.IO;
using DevExpress.Images;
using DevExpress.Utils.Svg;

namespace RentACar.UI
{
    /// <summary>
    /// DevExpress'in hazır SVG simge galerisinden simge getirir.
    /// Simge adları tek yerde toplanır; formlar sadece buradaki sabitleri kullanır.
    /// </summary>
    public static class Simgeler
    {
        public const string Arac = "svgimages/outlook%20inspired/shipmenttransit.svg";
        public const string Kategori = "svgimages/scheduling/categorize.svg";
        public const string Musteri = "svgimages/outlook%20inspired/customers.svg";
        public const string Kiralama = "svgimages/scheduling/calendar.svg";
        public const string AnaSayfa = "svgimages/icon%20builder/actions_home.svg";
        public const string Asistan = "svgimages/icon%20builder/business_idea.svg";

        // Sol menüde kullanılan ek simgeler
        public const string Kirala = "svgimages/icon%20builder/security_key.svg";   // araç anahtarı
        public const string Kampanya = "svgimages/icon%20builder/shopping_percent.svg";
        public const string Sube = "svgimages/icon%20builder/travel_mappointer.svg";
        public const string Gorunum = "svgimages/diagramicons/palette.svg";   // palet simgesi
        public const string Kullanici = "svgimages/outlook%20inspired/employeeprofile.svg";
        public const string Logo = "svgimages/icon%20builder/travel_car.svg";

        public const string Yeni = "svgimages/outlook%20inspired/new.svg";
        public const string Ekle = "devav/actions/add.svg";
        public const string Kaydet = "svgimages/save/save.svg";
        public const string Guncelle = "devav/actions/refresh.svg";
        public const string Sil = "svgimages/outlook%20inspired/delete.svg";
        public const string Temizle = "devav/actions/clear.svg";
        public const string Baslat = "svgimages/icon%20builder/actions_checkcircled.svg";
        public const string Pdf = "svgimages/export/exporttopdf.svg";
        public const string Yazdir = "svgimages/print/print.svg";
        public const string Geri = "svgimages/arrows/prev.svg";   // sol ok
        public const string Ileri = "svgimages/arrows/next.svg";   // sağ ok
        public const string YeniMusteri = "svgimages/outlook%20inspired/newcustomer.svg";
        public const string Gonder = "svgimages/icon%20builder/actions_send.svg";
        public const string Iptal = "svgimages/icon%20builder/actions_deletecircled.svg";

        /// <summary>Adı verilen SVG simgesini getirir (bulunamazsa null; simgesiz çalışmaya devam edilir).</summary>
        public static SvgImage? Al(string ad) => ImageResourceCache.Default.GetSvgImage(ad);

        /// <summary>
        /// Simgenin tüm dolgu renklerini verilen renge çevirir (renkli zeminde görünsün diye).
        /// SVG bir metin (XML) dosyası olduğu için renk kodları değiştirilip simge yeniden yüklenir.
        /// </summary>
        public static SvgImage Boya(SvgImage simge, System.Drawing.Color renk)
        {
            using var akis = new MemoryStream();
            simge.Save(akis);
            string svg = System.Text.Encoding.UTF8.GetString(akis.ToArray());
            svg = System.Text.RegularExpressions.Regex.Replace(svg, "(fill\\s*[=:]\\s*[\"']?)#[0-9a-fA-F]{3,8}", $"${{1}}#{renk.R:X2}{renk.G:X2}{renk.B:X2}");
            return SvgImage.FromStream(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(svg)));
        }
    }
}
