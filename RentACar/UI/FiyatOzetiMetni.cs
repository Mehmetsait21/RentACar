using System.Drawing;
using System.Globalization;
using RentACar.Business.FiyatHesaplama;

namespace RentACar.UI
{
    /// <summary>
    /// FiyatOzeti'ni (hesabın dökümü) ekranda gösterilecek renkli HTML metne çevirir.
    /// Kiralama onayı ve araç detay sayfası aynı gösterimi kullanır; hesabı IFiyatHesaplayici yapar, burada sadece biçimlenir.
    /// </summary>
    public static class FiyatOzetiMetni
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        public static string Olustur(FiyatOzeti ozet)
        {
            string soluk = ColorTranslator.ToHtml(Tema.SolukYazi);
            string metin = $"<size=10><color={soluk}>{ozet.GunSayisi} gün × {ozet.GunlukUcret.ToString("N0", Tr)} ₺</color></size>  <b>{ozet.AraTutar.ToString("N0", Tr)} ₺</b><br>";
            if (ozet.KategoriFarki != 0)
                metin += $"<size=10><color={soluk}>{ozet.KategoriAciklama}</color></size>  {ozet.KategoriFarki.ToString("+#,##0;-#,##0", Tr)} ₺<br>";
            if (ozet.UzunDonemUygulandi)
                metin += $"<size=10><color={soluk}>Uzun dönem indirimi</color></size>  -{ozet.UzunDonemIndirimi.ToString("N0", Tr)} ₺<br>";
            metin += $"<br><size=10><color={soluk}>Toplam</color></size><br><size=24><b><color={ColorTranslator.ToHtml(Tema.Altin)}>{ozet.Toplam.ToString("N0", Tr)} ₺</color></b></size>";
            return metin;
        }
    }
}
