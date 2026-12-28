using System.Drawing;
using System.Drawing.Drawing2D;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace RentACar.UI
{
    /// <summary>Yuvarlatılmış köşeli dikdörtgen çizmek için ortak yardımcı.</summary>
    public static class CizimYardimci
    {
        public static GraphicsPath YuvarlakDikdortgen(RectangleF alan, float yaricap)
        {
            float d = yaricap * 2;
            var yol = new GraphicsPath();
            yol.AddArc(alan.X, alan.Y, d, d, 180, 90);
            yol.AddArc(alan.Right - d, alan.Y, d, d, 270, 90);
            yol.AddArc(alan.Right - d, alan.Bottom - d, d, d, 0, 90);
            yol.AddArc(alan.X, alan.Bottom - d, d, d, 90, 90);
            yol.CloseFigure();
            return yol;
        }
    }

    /// <summary>
    /// Ana Sayfa'nın üstündeki geniş alan: arka planda araç fotoğrafı, üstünde koyu degrade örtü.
    /// Kendi çizimini yapan bir kapsayıcıdır; üzerine DevExpress kontrolleri yerleştirilir.
    /// </summary>
    public class HeroPaneli : Panel
    {
        private Image? _foto;

        /// <summary>Köşe yuvarlaklığı (0 = düz köşe, tam pencere kullanımı için).</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int KoseYaricapi { get; set; } = 16;

        /// <summary>true ise koyu degrade sağ kenarda başlar (giriş ekranında sağdaki forma karışır); false ise solda (Ana Sayfa).</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool DegradeSagda { get; set; }

        /// <summary>Alttan yukarı ek karartma (üstündeki yazılar okunsun diye).</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool AltKaraltma { get; set; }

        /// <summary>Sol taraftan koyu degrade (Ana Sayfa hero'su için); kartlarda kapatılır.</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool SolKaraltma { get; set; } = true;

        /// <summary>Alttan karartmanın en koyu noktasındaki saydamlık (0-255) ve başladığı yükseklik oranı (0-1).</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int AltKaraltmaGucu { get; set; } = 190;

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public float AltKaraltmaBaslangic { get; set; }

        /// <summary>Fotoğraf yokken ortada gösterilecek simge ve yazı (boşsa yalnızca koyu zemin çizilir).</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string? BosSimge { get; set; }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public string? BosYazi { get; set; }

        public HeroPaneli()
        {
            // Çift tamponlama: çizim titremesin; saydam çocuk kontroller bu çizimin üstünde görünür
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Tema.KoyuZemin;
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Image? Foto
        {
            get => _foto;
            set { _foto = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            var alan = ClientRectangle;
            if (alan.Width < 2 || alan.Height < 2) return;

            using var yol = CizimYardimci.YuvarlakDikdortgen(new RectangleF(0.5f, 0.5f, alan.Width - 2, alan.Height - 2), Math.Max(0.1f, Olcek.Px(KoseYaricapi)));
            g.SetClip(yol);

            g.Clear(Tema.KoyuZemin);

            // Fotoğraf "cover" gibi yerleşir: alanı doldurur, taşan kısım kırpılır
            if (_foto != null)
            {
                float oran = Math.Max((float)alan.Width / _foto.Width, (float)alan.Height / _foto.Height);
                float w = _foto.Width * oran, h = _foto.Height * oran;
                g.DrawImage(_foto, (alan.Width - w) / 2, (alan.Height - h) / 2, w, h);
            }
            else if (BosYazi != null)
                BosDurumuCiz(g, alan);

            // Koyu degrade yalnızca yazının durduğu sol tarafta; sağ yarı fotoğrafı net gösterir
            if (DegradeSagda)
            {
                var sagAlan = new Rectangle((int)(alan.Width * 0.45), 0, alan.Width - (int)(alan.Width * 0.45), alan.Height);
                using var sagdan = Degrade(sagAlan, Color.FromArgb(0, Tema.KoyuZemin), Color.FromArgb(255, Tema.KoyuZemin), 0f);
                g.FillRectangle(sagdan, sagAlan);
            }
            else if (SolKaraltma)
            {
                var solAlan = new Rectangle(0, 0, (int)(alan.Width * 0.62), alan.Height);
                using var soldan = Degrade(solAlan, Color.FromArgb(225, 14, 14, 17), Color.FromArgb(0, 14, 14, 17), 0f);
                g.FillRectangle(soldan, solAlan);
            }
            if (AltKaraltma)
            {
                int baslangicY = (int)(alan.Height * AltKaraltmaBaslangic);
                var altAlan = new Rectangle(0, baslangicY, alan.Width, alan.Height - baslangicY);
                using var alttan = Degrade(altAlan, Color.FromArgb(0, 0, 0, 0), Color.FromArgb(AltKaraltmaGucu, 0, 0, 0), 90f);
                g.FillRectangle(alttan, altAlan);
            }

            g.ResetClip();
            using var kenar = new Pen(Color.FromArgb(70, Tema.Altin), 1.2f);
            g.DrawPath(kenar, yol);
        }

        // Degrade fırçası. TileFlipXY olmazsa fırça son pikselde başa sarar ve fotoğrafın üstünde koyu dikey bir çizgi kalır
        private static LinearGradientBrush Degrade(Rectangle alan, Color bas, Color son, float aci) =>
            new(alan, bas, son, aci) { WrapMode = WrapMode.TileFlipXY };

        // Fotoğraf yokken: ortada altın renkli simge, altında soluk yazı
        private void BosDurumuCiz(Graphics g, Rectangle alan)
        {
            int simge = Olcek.Px(52), aralik = Olcek.Px(6);
            using var yazi = Tema.Yazi(11F);
            int yaziYuksek = (int)Math.Ceiling(yazi.GetHeight(g));
            int ust = (alan.Height - simge - aralik - yaziYuksek) / 2;

            if (BosSimge != null && Simgeler.Al(BosSimge) is { } svg)
            {
                using var resim = DevExpress.Utils.Svg.SvgBitmap.Create(Simgeler.Boya(svg, Tema.Altin)).Render(new Size(simge, simge), null);
                g.DrawImage(resim, (alan.Width - simge) / 2, ust, simge, simge);
            }
            using var firca = new SolidBrush(Tema.SolukYazi);
            using var ortala = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString(BosYazi, yazi, firca, new RectangleF(0, ust + simge + aralik, alan.Width, yaziYuksek + aralik), ortala);
        }
    }

    /// <summary>Hero'nun sağındaki yarı saydam, yuvarlak köşeli kutu (Hızlı Kiralama).</summary>
    public class CamKutu : Panel
    {
        public CamKutu()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var alan = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using var yol = CizimYardimci.YuvarlakDikdortgen(alan, Olcek.Px(14));
            using var dolgu = new SolidBrush(Color.FromArgb(185, 20, 20, 24));   // yarı saydam koyu zemin
            using var kenar = new Pen(Color.FromArgb(110, Tema.Altin), 1.2f);
            g.FillPath(dolgu, yol);
            g.DrawPath(kenar, yol);
        }
    }
}

namespace RentACar.UI
{
    /// <summary>Ana Sayfa kartından gidilebilecek sayfalar.</summary>
    public enum HedefSayfa
    {
        Araclar,
        Kiralamalar,
        Rezervasyonlarim
    }

    /// <summary>
    /// Ana Sayfa'daki küçük istatistik kartı: simge, büyük rakam, küçük etiket; yuvarlatılmış köşeli.
    /// Üzerine gelince hafif parlar, tıklanınca Tiklandi olayı tetiklenir.
    /// </summary>
    public class IstatistikKarti : Panel
    {
        private readonly string _etiket;
        private readonly Color _vurgu;
        private readonly Image? _simge;
        private string _deger = "-";
        private bool _ustunde;

        public event EventHandler? Tiklandi;

        /// <summary>false ise kart yalnızca bilgi gösterir: el imleci ve üzerine gelme parlaması olmaz.</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool Tiklanabilir
        {
            get => _tiklanabilir;
            set { _tiklanabilir = value; Cursor = value ? Cursors.Hand : Cursors.Default; }
        }
        private bool _tiklanabilir = true;

        public IstatistikKarti(string etiket, string simgeAdi, Color vurgu)
        {
            _etiket = etiket;
            _vurgu = vurgu;

            // Simge vurgu renginde boyanıp bir kez resme çevrilir
            var svg = Simgeler.Al(simgeAdi);
            if (svg != null)
                _simge = DevExpress.Utils.Svg.SvgBitmap.Create(Simgeler.Boya(svg, vurgu)).Render(new Size(Olcek.Px(34), Olcek.Px(34)), null);

            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.UserPaint |
                     ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        /// <summary>Karttaki büyük rakamı/yazıyı değiştirir.</summary>
        public void DegerYaz(string deger)
        {
            _deger = deger;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _ustunde = _tiklanabilir; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _ustunde = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { base.OnClick(e); Tiklandi?.Invoke(this, e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var alan = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            using var yol = CizimYardimci.YuvarlakDikdortgen(alan, Olcek.Px(14));
            using var dolgu = new SolidBrush(_ustunde ? Color.FromArgb(52, 52, 58) : Tema.PanelZemin);
            using var kenar = new Pen(_ustunde ? Tema.Altin : Color.FromArgb(70, 70, 76), 1.2f);
            g.FillPath(dolgu, yol);
            g.DrawPath(kenar, yol);

            // Simge: solda, yuvarlak ve hafif renkli bir zeminde
            bool dar = Width < Olcek.Px(260);   // dar kartta daire küçülür, yazıya yer kalır
            int daire = Olcek.Px(dar ? 42 : 56), kenarBosluk = Olcek.Px(dar ? 12 : 18), simge = Olcek.Px(dar ? 26 : 34);
            var daireAlan = new Rectangle(kenarBosluk, (Height - daire) / 2, daire, daire);
            using (var zemin = new SolidBrush(Color.FromArgb(40, _vurgu)))
                g.FillEllipse(zemin, daireAlan);
            if (_simge != null)
                g.DrawImage(_simge, daireAlan.X + (daire - simge) / 2, daireAlan.Y + (daire - simge) / 2, simge, simge);

            // Büyük rakam ve küçük etiket
            int x = daireAlan.Right + Olcek.Px(dar ? 10 : 16);
            float genislik = Width - x - Olcek.Px(6);
            using var rakamYazisi = SiganYazi(g, _deger, Tema.Baslik(24F), genislik);
            using var etiketYazisi = SiganYazi(g, _etiket, Tema.Yazi(10F), genislik);
            using var rakamFirca = new SolidBrush(Tema.AcikYazi);
            using var etiketFirca = new SolidBrush(Tema.SolukYazi);
            var bicim = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
            float rakamYuksek = g.MeasureString(_deger, rakamYazisi).Height;
            float etiketYuksek = g.MeasureString(_etiket, etiketYazisi).Height;
            float ust = (Height - rakamYuksek - etiketYuksek + 4) / 2;
            g.DrawString(_deger, rakamYazisi, rakamFirca, new RectangleF(x, ust, genislik, rakamYuksek), bicim);
            g.DrawString(_etiket, etiketYazisi, etiketFirca, new RectangleF(x, ust + rakamYuksek - 4, genislik, etiketYuksek), bicim);
        }

        // Yazı kart genişliğine sığmıyorsa puntosu sığacak kadar küçültülür (en az 7,5 punto)
        private static Font SiganYazi(Graphics g, string metin, Font yazi, float genislik)
        {
            float gereken = g.MeasureString(metin, yazi).Width;
            if (gereken <= genislik) return yazi;
            float punto = Math.Max(7.5F, yazi.SizeInPoints * genislik / gereken * 0.98F);
            var kucuk = new Font(yazi.FontFamily, punto, yazi.Style, GraphicsUnit.Point);
            yazi.Dispose();
            return kucuk;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _simge?.Dispose();
            base.Dispose(disposing);
        }
    }
}
