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

        public const string Yeni = "svgimages/outlook%20inspired/new.svg";
        public const string Ekle = "devav/actions/add.svg";
        public const string Kaydet = "svgimages/save/save.svg";
        public const string Guncelle = "devav/actions/refresh.svg";
        public const string Sil = "svgimages/outlook%20inspired/delete.svg";
        public const string Temizle = "devav/actions/clear.svg";
        public const string Baslat = "svgimages/icon%20builder/actions_checkcircled.svg";
        public const string Iptal = "svgimages/icon%20builder/actions_deletecircled.svg";

        /// <summary>Adı verilen SVG simgesini getirir (bulunamazsa null; simgesiz çalışmaya devam edilir).</summary>
        public static SvgImage? Al(string ad) => ImageResourceCache.Default.GetSvgImage(ad);
    }
}
