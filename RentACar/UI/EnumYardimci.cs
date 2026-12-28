using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.Repository;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Enum değerlerini ekranda Türkçe karakterli göstermek için yardımcı sınıf.
    /// (Kodda "Musait" yazılır, kullanıcı "Müsait" görür.)
    /// </summary>
    public static class EnumYardimci
    {
        public static string Metin(AracDurumu durum) => durum switch
        {
            AracDurumu.Musait => "Müsait",
            AracDurumu.Kirada => "Kirada",
            AracDurumu.Bakimda => "Bakımda",
            _ => durum.ToString()
        };

        public static string Metin(KiralamaDurumu durum) => durum switch
        {
            KiralamaDurumu.Aktif => "Aktif",
            KiralamaDurumu.Tamamlandi => "Tamamlandı",
            KiralamaDurumu.Iptal => "İptal",
            _ => durum.ToString()
        };

        public static string Metin(OdemeTipi tip) => tip.ToString();   // Nakit, Kart, Havale

        public static string Metin(YakitTipi yakit) => yakit.ToString();   // Benzin, Dizel, LPG... zaten Türkçe

        public static string Metin(VitesTipi vites) => vites.ToString();   // Manuel, Otomatik

        /// <summary>
        /// Verilen ImageComboBox ayarına, enum değerlerini Türkçe yazılarıyla ekler.
        /// Hem düzenleme panelindeki editörde hem de grid sütununda aynı yöntem kullanılır.
        /// </summary>
        public static void Doldur<T>(RepositoryItemImageComboBox ayar, IEnumerable<T> degerler, Func<T, string> metin)
            where T : struct, Enum
        {
            ayar.Items.Clear();
            foreach (T deger in degerler)
                ayar.Items.Add(new ImageComboBoxItem(metin(deger), deger, -1));
        }
    }
}
