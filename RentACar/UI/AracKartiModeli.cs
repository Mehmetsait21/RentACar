using System.Drawing;
using System.Globalization;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Araç vitrininde bir kartı (ve liste görünümündeki bir satırı) besleyen ekrana özel model.
    /// Entity'deki değerler burada ekranda gösterilecek hazır metinlere çevrilir; kart şablonu bu alanları kullanır.
    /// </summary>
    public sealed class AracGorunumu
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        public AracGorunumu(Arac arac)
        {
            Arac = arac;
            (int koltuk, int bagaj) = KategoriDonanimi.Getir(arac.Kategori.Ad);
            Foto = AracFotografi.Getir(arac.Plaka);
            Baslik = $"{arac.Marka} {arac.Model}";
            KategoriAdi = arac.Kategori.Ad;
            DurumMetni = EnumYardimci.Metin(arac.Durum);
            YakitMetni = EnumYardimci.Metin(arac.YakitTipi);
            VitesMetni = EnumYardimci.Metin(arac.VitesTipi);
            KoltukMetni = $"{koltuk} Koltuk";
            BagajMetni = $"{bagaj} L Bagaj";
            FiyatMetni = arac.GunlukUcret.ToString("N0", Tr) + " ₺";
            PoliceDurumu = arac.PoliceDurumuHesapla(DateTime.Today);
            PoliceMetni = PoliceDurumu switch
            {
                PoliceDurumu.SuresiDoldu => "Poliçe Süresi Doldu",
                PoliceDurumu.Yaklasiyor => "Poliçe Yaklaşıyor",
                _ => string.Empty
            };
        }

        /// <summary>Kartın bağlı olduğu gerçek araç kaydı (düzenleme ve kiralama bunu kullanır).</summary>
        public Arac Arac { get; }

        // Liste (tablo) görünümü için alanlar
        public int Id => Arac.Id;
        public string Plaka => Arac.Plaka;
        public string Marka => Arac.Marka;
        public string Model => Arac.Model;
        public int Yil => Arac.Yil;
        public YakitTipi YakitTipi => Arac.YakitTipi;
        public VitesTipi VitesTipi => Arac.VitesTipi;
        public decimal GunlukUcret => Arac.GunlukUcret;
        public int Kilometre => Arac.Kilometre;
        public AracDurumu Durum => Arac.Durum;

        // Kart şablonu için hazır metinler
        public Image Foto { get; }
        public string Baslik { get; }
        public string KategoriAdi { get; }
        public string DurumMetni { get; }
        public string YakitMetni { get; }
        public string VitesMetni { get; }
        public string KoltukMetni { get; }
        public string BagajMetni { get; }
        public string FiyatMetni { get; }

        /// <summary>Belge (trafik sigortası, kasko, muayene) durumu; süresi dolmuş araç kiralanamaz.</summary>
        public PoliceDurumu PoliceDurumu { get; }
        public string PoliceMetni { get; }
    }

    /// <summary>
    /// TileView kart şablonu (HTML + CSS). DevExpress, bu şablonu her araç için doldurur.
    /// Alanlar ${Alan} biçiminde yazılır; düğmeler "id" ile tanınır ve tıklamalar AracForm'da yakalanır.
    /// DevExpress CSS'i ".a.b" biçimindeki bitişik seçiciyi desteklemez; ek sınıflar tek başına (".b") yazılır.
    /// </summary>
    public static class AracKartiSablonu
    {
        public const int EnAzGenislik = 300;   // kart bundan dar olmaz; sütun sayısı buna göre seçilir
        public const int KartYukseklik = 372;
        public const int Bosluk = 12;           // kartlar arası boşluk
        public const string KartId = "kart";

        // Düğme ve rozet öğelerinin kimlikleri (AracForm bunlarla çalışır)
        public const string KiralaId = "kirala";
        public const string DuzenleId = "duzenle";
        public const string DurumRozetiId = "durumRozeti";
        public const string PoliceRozetiId = "police";

        public const string Html = @"
<div id='kart' class='kart'>
  <div class='foto'>
    <img class='resim' src='${Foto}' />
    <div class='rozet kategori'>${KategoriAdi}</div>
    <div id='durumRozeti' class='rozet durum'>${DurumMetni}</div>
    <div id='police' class='rozet police gizli'>${PoliceMetni}</div>
  </div>
  <div class='icerik'>
    <div class='baslik'>${Baslik}</div>
    <div class='benzeri'>veya benzeri</div>
    <div class='etiketler'>
      <div class='etiket'><img class='ikon' src='yakit' /><span>${YakitMetni}</span></div>
      <div class='etiket'><img class='ikon' src='vites' /><span>${VitesMetni}</span></div>
      <div class='etiket'><img class='ikon' src='koltuk' /><span>${KoltukMetni}</span></div>
      <div class='etiket'><img class='ikon' src='bagaj' /><span>${BagajMetni}</span></div>
    </div>
    <div class='alt'>
      <div class='fiyat'>${FiyatMetni}<span class='gun'> / gün</span></div>
      <div class='dugmeler'>
        <div id='duzenle' class='dugme'>Düzenle</div>
        <div id='kirala' class='dugme altin'>Kirala</div>
      </div>
    </div>
  </div>
</div>";

        public static string Css(int w)
        {
            w -= 4;                     // CSS genişliği çerçeveyi (2 + 2 px) içermez; düşülmezse sağ kenar kesilir
            int ic = w - 32;            // iç yazı alanı (16 px kenar boşlukları)
            int dugme = (ic - 10) / 2;   // iki eşit düğme
            return @"
.kart { width: " + w + @"px; margin: 0; border-radius: 14px; background-color: #26262a; border: 2px solid #3c3c42; }
.secili { border: 2px solid #c9a45c; }
.foto { position: relative; width: 100%; height: 190px; }
.resim { width: 100%; height: 190px; border-radius: 14px 14px 0 0; }
.rozet { position: absolute; top: 10px; padding: 4px 12px; border-radius: 12px; font-size: 9pt; font-weight: bold; color: #ffffff; }
.kategori { left: 10px; background-color: rgba(20, 20, 24, 0.80); }
.durum { right: 10px; background-color: #4cb078; }
.kirada { background-color: #e06060; }
.bakimda { background-color: #e8963c; color: #1c160a; }
.police { left: 10px; top: 152px; background-color: #e06060; }
.yaklasiyor { background-color: #e8963c; color: #1c160a; }
.icerik { padding: 12px 16px; }
.baslik { font-size: 15pt; font-weight: bold; color: #ffffff; }
.benzeri { font-size: 9pt; color: #a0a0a5; margin-bottom: 8px; }
.etiketler { display: flex; flex-wrap: wrap; margin-bottom: 8px; }
.etiket { display: flex; align-items: center; margin-right: 12px; margin-bottom: 4px; font-size: 9pt; color: #c8c8cd; }
.ikon { width: 14px; height: 14px; margin-right: 4px; }
.alt { margin-top: 4px; padding-bottom: 4px; }
.fiyat { font-size: 19pt; font-weight: bold; color: #c9a45c; margin-bottom: 8px; }
.gun { font-size: 9pt; font-weight: normal; color: #a0a0a5; }
.dugmeler { display: flex; width: " + ic + @"px; }
.dugme { width: " + dugme + @"px; text-align: center; padding: 10px 0; margin-right: 10px; border-radius: 8px; border: 1px solid #55555c; color: #ffffff; font-size: 10pt; font-weight: bold; }
.dugme:hover { background-color: #3a3a40; }
.altin { width: " + dugme + @"px; margin-right: 0; background-color: #c9a45c; border: 1px solid #c9a45c; color: #1c160a; }
.altin:hover { background-color: #dcb870; }
.tam { width: " + ic + @"px; }
.gizli { display: none; }
.pasif { background-color: #3a3a3e; border: 1px solid #3a3a3e; color: #77777c; }
.pasif:hover { background-color: #3a3a3e; }
";
        }
    }
}
