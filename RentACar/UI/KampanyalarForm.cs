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
        private FlowLayoutPanel _kartlar = null!;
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

            _kartlar = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(24, 8, 6, 8), WrapContents = true };
            _kartlar.SizeChanged += (s, e) => GenisliklerAyarla();

            // Fill olan önce, üste yaslananlar sonra (ters sırayla dizilir)
            Controls.Add(_kartlar);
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
                GenisliklerAyarla();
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

        // Pencereye göre 1-3 sütun; kartlar genişliği eşit paylaşır
        private void GenisliklerAyarla()
        {
            int kullanilabilir = _kartlar.ClientSize.Width - _kartlar.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth;
            if (kullanilabilir < 300) return;
            int bosluk = Olcek.Px(18);
            int sutun = Math.Clamp((kullanilabilir + bosluk) / (Olcek.Px(420) + bosluk), 1, 3);
            // Her kartın sağında 18 px boşluk (Margin) olduğundan o kadar düşülür
            int genislik = kullanilabilir / sutun - bosluk;
            foreach (Control kart in _kartlar.Controls)
                kart.Width = genislik;
        }
    }
}
