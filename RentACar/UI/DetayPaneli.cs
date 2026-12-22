using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace RentACar.UI
{
    /// <summary>
    /// Listenin sağından açılan detay paneli: üstte başlık ve kapat, ortada kaydırılan bölümler, altta işlem düğmeleri.
    /// Sayfa önce Basla ile temizler, bölümleri sırayla ekler, en sonda Goster ile açar.
    /// </summary>
    public class DetayPaneli : Panel
    {
        private static int DugmeYuksekligi => Olcek.Px(40);
        private static int DugmeAraligi => Olcek.Px(8);

        private readonly LabelControl _baslik;
        private readonly LabelControl _altBaslik;
        private readonly XtraScrollableControl _govde;
        private readonly Panel _icerik;
        private readonly Panel _dugmeler;
        private readonly ToolTipController _ipucu = new();

        private readonly List<Control> _satirlar = new();
        private readonly List<Control> _altDugmeler = new();

        /// <summary>Kapat düğmesine basılınca tetiklenir.</summary>
        public event Action? Kapatildi;

        public DetayPaneli()
        {
            Dock = DockStyle.Right;
            Width = 400;
            Visible = false;
            Padding = new Padding(16, 14, 12, 14);
            BackColor = Tema.PanelZemin;

            _baslik = Etiket(Tema.Baslik(15F), Tema.AcikYazi, 32);
            _altBaslik = Etiket(Tema.Yazi(9.5F), Tema.SolukYazi, 24);

            var kapat = new SimpleButton { Text = "Kapat", Dock = DockStyle.Right, Width = 70 };
            kapat.Click += (s, e) => { Visible = false; Kapatildi?.Invoke(); };
            var ustSatir = new Panel { Dock = DockStyle.Top, Height = 34 };
            _baslik.Dock = DockStyle.Fill;
            ustSatir.Controls.Add(_baslik);
            ustSatir.Controls.Add(kapat);

            _icerik = new Panel { Location = Point.Empty };
            _govde = new XtraScrollableControl { Dock = DockStyle.Fill };
            _govde.Controls.Add(_icerik);
            _govde.Resize += (s, e) => Yerlestir();
            _dugmeler = new Panel { Dock = DockStyle.Bottom, Height = 0 };

            // Fill önce, kenarlar sonra (üsttekiler ters sırayla)
            Controls.Add(_govde);
            Controls.Add(_dugmeler);
            Controls.Add(_altBaslik);
            Controls.Add(ustSatir);
        }

        private static LabelControl Etiket(Font yazi, Color renk, int yukseklik)
        {
            var e = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.None, Height = yukseklik };
            e.Appearance.Font = yazi;
            e.Appearance.ForeColor = renk;
            e.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            e.Appearance.TextOptions.Trimming = Trimming.EllipsisCharacter;
            return e;
        }

        /// <summary>Paneli boşaltır ve başlığı yazar.</summary>
        public void Basla(string baslik, string altBaslik, Image? foto = null)
        {
            Bosalt(_icerik, _satirlar);
            Bosalt(_dugmeler, _altDugmeler);
            _baslik.Text = baslik;
            _altBaslik.Text = altBaslik;
            if (foto != null)
                Ekle(new HeroPaneli { Height = 190, KoseYaricapi = 12, SolKaraltma = false, Foto = foto });
        }

        private static void Bosalt(Panel kap, List<Control> liste)
        {
            foreach (Control c in liste) { kap.Controls.Remove(c); c.Dispose(); }
            liste.Clear();
        }

        /// <summary>Altın renkli bölüm başlığı.</summary>
        public void Bolum(string ad)
        {
            var e = Etiket(Tema.Yazi(10.5F, FontStyle.Bold), Tema.Altin, 36);
            e.Appearance.TextOptions.VAlignment = VertAlignment.Bottom;
            e.Text = ad;
            Ekle(e);
        }

        /// <summary>Solda ad, sağda değer; uzun değer kelime kaydırır.</summary>
        public void Satir(string ad, string deger, Color? renk = null, bool kalin = false) =>
            Ekle(FormYardimci.BilgiSatiri(ad, deger, renk, null, kalin));

        /// <summary>Kişisel bilgi satırı: değer maskeli gelir, "Göster" düğmesiyle açılıp kapanır (ör. TC Kimlik No).</summary>
        public void MaskeliSatir(string ad, string maskeli, string acik)
        {
            var satir = new Panel { Height = 32 };
            var adYazi = new LabelControl { Dock = DockStyle.Left, AutoSizeMode = LabelAutoSizeMode.None, Width = 110, Text = ad, Padding = new Padding(3, 0, 0, 0) };
            adYazi.Appearance.ForeColor = Tema.SolukYazi;
            var deger = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, Text = maskeli, Padding = new Padding(0, 0, 8, 0) };
            deger.Appearance.TextOptions.HAlignment = HorzAlignment.Far;
            var goster = new SimpleButton { Text = "Göster", Dock = DockStyle.Right, Width = 70 };
            goster.Click += (s, e) =>
            {
                bool ac = deger.Text == maskeli;
                deger.Text = ac ? acik : maskeli;
                goster.Text = ac ? "Gizle" : "Göster";
            };
            satir.Controls.Add(deger);
            satir.Controls.Add(goster);
            satir.Controls.Add(adYazi);
            Ekle(satir);
        }

        /// <summary>Kelime kaydırmalı açıklama satırı.</summary>
        public void Not(string metin, Color? renk = null)
        {
            var e = new LabelControl { AutoSizeMode = LabelAutoSizeMode.Vertical, Text = metin, Padding = new Padding(0, 4, 0, 4) };
            e.Appearance.ForeColor = renk ?? Tema.SolukYazi;
            e.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            Ekle(e);
        }

        public void Ekle(Control kontrol)
        {
            kontrol.Dock = DockStyle.None;   // sırayı ve yeri Yerlestir belirler; Dock kalırsa satırlar ters dizilir
            _satirlar.Add(kontrol);
            _icerik.Controls.Add(Olcek.Buyut(kontrol));
        }

        /// <summary>
        /// Alta işlem düğmesi ekler. pasifNedeni doluysa düğme pasif olur ve neden ipucunda yazar
        /// (pasif düğme fare olayı almadığı için ipucu, düğmeyi saran panele bağlanır).
        /// </summary>
        public void Dugme(string yazi, string simge, Action tikla, bool oneCikan = false, string? pasifNedeni = null)
        {
            var dugme = FormYardimci.Dugme(yazi, simge, tikla);
            dugme.Dock = DockStyle.Fill;
            if (oneCikan) FormYardimci.DugmeyiOneCikar(dugme);
            var kap = new Panel();
            kap.Controls.Add(dugme);
            if (pasifNedeni != null)
            {
                dugme.Enabled = false;
                _ipucu.SetToolTip(kap, pasifNedeni);
            }
            _altDugmeler.Add(kap);
            _dugmeler.Controls.Add(kap);
        }

        /// <summary>Eklenenleri yerleştirir ve paneli açar.</summary>
        public void Goster()
        {
            _dugmeler.Height = _altDugmeler.Count == 0 ? 0 : DugmeAraligi + (DugmeYuksekligi + DugmeAraligi) * ((_altDugmeler.Count + 1) / 2);
            Visible = true;
            _govde.AutoScrollPosition = Point.Empty;
            Yerlestir();
        }

        // Satırlar alt alta, düğmeler ikişerli dizilir; tek kalan düğme satırın tamamını kaplar
        private void Yerlestir()
        {
            int w = _govde.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4;
            if (w < 100) return;

            _icerik.SuspendLayout();
            int y = 0;
            foreach (Control c in _satirlar)
            {
                c.SetBounds(0, y, w, c.Height);
                if (c.AutoSize || c is LabelControl { AutoSizeMode: LabelAutoSizeMode.Vertical })
                    c.Height = c.GetPreferredSize(new Size(w, 0)).Height;   // kaydırılan metnin gerçek yüksekliği
                y += c.Height;
            }
            _icerik.Size = new Size(w, y + DugmeAraligi);
            _icerik.ResumeLayout(true);

            int dw = (_dugmeler.ClientSize.Width - DugmeAraligi) / 2;
            for (int i = 0; i < _altDugmeler.Count; i++)
            {
                bool tekKalan = i == _altDugmeler.Count - 1 && i % 2 == 0;
                _altDugmeler[i].SetBounds(i % 2 * (dw + DugmeAraligi), DugmeAraligi + i / 2 * (DugmeYuksekligi + DugmeAraligi),
                    tekKalan ? _dugmeler.ClientSize.Width : dw, DugmeYuksekligi);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _ipucu.Dispose();
            base.Dispose(disposing);
        }
    }
}
