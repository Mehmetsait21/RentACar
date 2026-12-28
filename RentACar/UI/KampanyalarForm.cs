using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using RentACar.Business.Vitrin;

namespace RentACar.UI
{
    /// <summary>
    /// Kampanyalar sayfası: üstte "Tüm Kampanyalar / Bireysel / Kurumsal" sekmeleri, altında büyük görselli kartlar.
    /// Veriyi KampanyaServisi verir (web sitesiyle aynı kaynak).
    /// </summary>
    public class KampanyalarForm : XtraForm
    {
        private readonly KampanyaServisi _servis = new();
        // Pencereye göre 1-5 sütun; kartlar genişliği eşit paylaşır
        private readonly KartIzgarasi _kartlar = new(enAzGenislik: 390, satirYuksekligi: KampanyaKarti.Yukseklik, aralik: 18, enCokSutun: 5) { Padding = new Padding(24, 8, 24, 8) };
        private string? _tur;   // null = hepsi

        public KampanyalarForm()
        {
            Text = "Kampanyalar";

            var baslik = new LabelControl
            {
                Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = 64,
                Padding = new Padding(24, 0, 0, 0), Text = "Kampanyalar"
            };
            baslik.Appearance.Font = Tema.Baslik(20F);
            baslik.Appearance.TextOptions.VAlignment = VertAlignment.Center;

            // Sekmeler: seçili olan altın renkli
            var sekmeler = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(24, 4, 0, 8) };
            foreach (var (yazi, tur) in new (string, string?)[] { ("Tüm Kampanyalar", null), ("Bireysel", "Bireysel"), ("Kurumsal", "Kurumsal") })
            {
                var dugme = new CheckButton { Text = yazi, GroupIndex = 21, Size = new Size(160, 38), Margin = new Padding(0, 0, 10, 0), Checked = tur == null };
                dugme.Appearance.Font = Tema.Yazi(10.5F, FontStyle.Bold);
                dugme.CheckedChanged += (s, e) =>
                {
                    if (!dugme.Checked) return;
                    _tur = tur;
                    Yukle();
                };
                sekmeler.Controls.Add(dugme);
            }

            // DevExpress kaydırma alanı: çubuğu koyu temaya uyar (standart panelin çubuğu beyaz kalıyordu)
            var kaydirma = new XtraScrollableControl { Dock = DockStyle.Fill };
            kaydirma.Controls.Add(_kartlar);

            // Fill olan önce, üste yaslananlar sonra (ters sırayla dizilir)
            Controls.Add(kaydirma);
            Controls.Add(sekmeler);
            Controls.Add(baslik);
            Olcek.Uygula(this);

            Yukle();
        }

        private void Yukle()
        {
            try
            {
                _kartlar.SuspendLayout();
                foreach (Control eski in _kartlar.Controls.Cast<Control>().ToList())
                {
                    _kartlar.Controls.Remove(eski);
                    eski.Dispose();
                }
                foreach (Kampanya k in _servis.TureGoreListele(_tur))
                    _kartlar.Controls.Add(Olcek.Buyut(new KampanyaKarti(k)));
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Kampanyalar yüklenirken bir hata oluştu:\n" + ex.Message);
            }
            finally
            {
                _kartlar.ResumeLayout();
            }
        }

    }
}
