using System.Drawing;
using DevExpress.XtraEditors;

namespace RentACar.UI
{
    /// <summary>
    /// Ana Sayfa'daki tek bir özet kartı: solda renkli şerit, üstte başlık, ortada büyük rakam.
    /// </summary>
    public class OzetKarti : PanelControl
    {
        private readonly LabelControl _deger;

        public OzetKarti(string baslik, Color vurguRengi)
        {
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
            Padding = new Padding(0);

            // Büyük rakam (kalan alanı doldurur)
            _deger = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Text = "-"
            };
            _deger.Appearance.Font = new Font("Segoe UI", 28F, FontStyle.Bold);
            _deger.Appearance.ForeColor = vurguRengi;
            _deger.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            _deger.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

            // Kart başlığı
            var baslikYazisi = new LabelControl
            {
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.None,
                Height = 34,
                Text = baslik
            };
            baslikYazisi.Appearance.Font = new Font("Segoe UI", 11F, FontStyle.Regular);
            baslikYazisi.Appearance.ForeColor = Color.DimGray;
            baslikYazisi.Appearance.TextOptions.HAlignment = DevExpress.Utils.HorzAlignment.Center;
            baslikYazisi.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Center;

            // Sol kenardaki renkli şerit
            var serit = new PanelControl
            {
                Dock = DockStyle.Left,
                Width = 6,
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
            };
            serit.Appearance.BackColor = vurguRengi;
            serit.Appearance.Options.UseBackColor = true;

            // Fill olan önce, kenara yaslananlar sonra eklenir
            Controls.Add(_deger);
            Controls.Add(baslikYazisi);
            Controls.Add(serit);
        }

        /// <summary>Karttaki rakamı/yazıyı değiştirir.</summary>
        public void DegerYaz(string deger) => _deger.Text = deger;
    }
}
