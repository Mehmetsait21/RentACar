using System.Drawing;
using DevExpress.XtraEditors;
using RentACar.Business;

namespace RentACar.UI
{
    /// <summary>
    /// Müşterinin "Rezervasyonlarım" sayfası: yalnızca KENDİ kiralamaları listelenir.
    /// Kiralamalar oturumdaki müşteri Id'sine göre servisten süzülür.
    /// </summary>
    public class RezervasyonlarimForm : XtraForm, ISayfa
    {
        private readonly KiralamaServisi _servis = new();
        private readonly IOturum _oturum;
        private readonly SonKiralamalarListesi _liste = new();

        public RezervasyonlarimForm(IOturum oturum)
        {
            _oturum = oturum;
            Text = "Rezervasyonlarım";

            var baslik = new LabelControl
            {
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.None,
                Height = 64,
                Padding = new Padding(20, 0, 0, 0),
                Text = "Rezervasyonlarım"
            };
            baslik.Appearance.Font = Tema.Baslik(20F);
            baslik.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

            var liste = _liste.Olustur();
            liste.Dock = DockStyle.Fill;
            var kap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 0, 20, 20) };
            kap.Controls.Add(liste);

            Controls.Add(kap);
            Controls.Add(baslik);

            // Yeni kiralama yapılınca / durum değişince liste yenilenir
            FormBildirici.KiralamaDegisti += Yenile;
            FormBildirici.OdemeDegisti += Yenile;
            FormClosed += (s, e) =>
            {
                FormBildirici.KiralamaDegisti -= Yenile;
                FormBildirici.OdemeDegisti -= Yenile;
            };
            Yenile();
        }

        public void SayfaGosterildi() => Yenile();

        private void Yenile()
        {
            try
            {
                if (_oturum.MusteriId is int id)
                    _liste.Yaz(_servis.MusteriKiralamalari(id));
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Rezervasyonlar yüklenirken bir hata oluştu:\n" + ex.Message);
            }
        }
    }
}
