using System.Drawing;
using RentACar.Business;

namespace RentACar.UI
{
    /// <summary>
    /// Görünür kiralama durumunun ekrandaki yazısı ve rengi. Müşterinin Rezervasyonlarım sayfası ile yöneticinin
    /// Kiralamalar sayfası aynı renkleri kullansın diye tek yerdedir (durumun kendisini KiralamaServisi hesaplar).
    /// </summary>
    public static class DurumGorunumu
    {
        /// <summary>Müşteriye gösterilen uzun metin.</summary>
        public static string Metin(GorunurDurum d) => d switch
        {
            GorunurDurum.TeslimBekliyor => "Onaylandı – teslim bekleniyor",
            GorunurDurum.Kullanimda => "Kullanımda",
            GorunurDurum.Gecikmis => "Gecikmiş",
            GorunurDurum.Tamamlandi => "Tamamlandı",
            _ => "İptal edildi"
        };

        /// <summary>Yönetim listesindeki dar rozete sığan kısa metin.</summary>
        public static string KisaMetin(GorunurDurum d) => d switch
        {
            GorunurDurum.TeslimBekliyor => "Teslim Bekliyor",
            GorunurDurum.Iptal => "İptal",
            _ => Metin(d)
        };

        /// <summary>HTML şablonlarındaki rozet sınıfı ("durum" + renk).</summary>
        public static string CssSinifi(GorunurDurum d) => d switch
        {
            GorunurDurum.TeslimBekliyor => "durum bekliyor",
            GorunurDurum.Kullanimda => "durum kullanimda",
            GorunurDurum.Tamamlandi => "durum tamam",
            _ => "durum kirmizi"
        };

        public static Color Renk(GorunurDurum d) => d switch
        {
            GorunurDurum.TeslimBekliyor => ColorTranslator.FromHtml("#6fa0e6"),
            GorunurDurum.Kullanimda => Tema.Basarili,
            GorunurDurum.Tamamlandi => Tema.SolukYazi,
            _ => Tema.Tehlike
        };

        // DevExpress CSS'i bitişik seçiciyi (".durum.tamam") desteklemez; her renk tek sınıfla yazılır
        public const string Css = @"
.durum { padding: 3px 12px; border-radius: 10px; font-size: 9pt; font-weight: bold; color: #ffffff; text-align: center; }
.bekliyor { background-color: #4a7cc4; }
.kullanimda { background-color: #4cb078; }
.tamam { background-color: #6b6b72; }
.kirmizi { background-color: #e06060; }
";

        /// <summary>Araç durumunun rengi: Müsait yeşil, Kirada kırmızı, Bakımda turuncu (kart, detay ve grafik aynı rengi kullanır).</summary>
        public static Color AracRengi(Entities.AracDurumu d) => d switch
        {
            Entities.AracDurumu.Musait => Tema.Basarili,
            Entities.AracDurumu.Kirada => Tema.Tehlike,
            _ => Tema.Uyari
        };
    }
}
