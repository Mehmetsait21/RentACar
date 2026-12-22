using DevExpress.XtraBars.Helpers;
using DevExpress.XtraBars.Ribbon;
using DevExpress.XtraEditors;
using DevExpress.XtraLayout;

namespace RentACar.UI
{
    /// <summary>
    /// Görünüm sayfası: DevExpress'in hazır tema ve renk paleti galerileri.
    /// Seçim yapılınca tema tüm uygulamaya anında uygulanır ve sonraki açılışta hatırlanır.
    /// </summary>
    public class GorunumForm : XtraForm
    {
        public GorunumForm()
        {
            Text = "Görünüm";

            var temaGalerisi = new GalleryControl();
            var paletGalerisi = new GalleryControl();
            SkinHelper.InitSkinGallery(temaGalerisi);
            SkinHelper.InitSkinPaletteGallery(paletGalerisi);

            var panel = new LayoutControl { Dock = DockStyle.Fill };
            panel.BeginUpdate();
            try
            {
                Ekle(panel, "Renk Paleti", paletGalerisi);
                Ekle(panel, "Tema", temaGalerisi);
            }
            finally
            {
                panel.EndUpdate();
            }
            Controls.Add(panel);
            Olcek.Uygula(this);
        }

        // Galeriyi başlığı üstte olacak şekilde panele ekler
        private static void Ekle(LayoutControl panel, string baslik, Control galeri)
        {
            var oge = panel.AddItem(baslik, galeri);
            oge.TextLocation = DevExpress.Utils.Locations.Top;
        }
    }
}