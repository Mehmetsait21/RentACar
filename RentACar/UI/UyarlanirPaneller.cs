namespace RentACar.UI
{
    /// <summary>
    /// Kartları pencere genişliğine göre sütunlara dizen panel: geniş ekranda sütun artar, dar ekranda azalır
    /// ve kartlar alt satıra iner. Kartlar genişliği eşit paylaşır; panel yüksekliğini kendisi ayarlar.
    /// Ölçüler 96 DPI'ya göre verilir.
    /// </summary>
    public class KartIzgarasi : Panel
    {
        private readonly int _enAzGenislik, _satirYuksekligi, _aralik, _enCokSutun;
        private bool _yerlesiyor;

        public KartIzgarasi(int enAzGenislik, int satirYuksekligi, int aralik, int enCokSutun)
        {
            (_enAzGenislik, _satirYuksekligi, _aralik, _enCokSutun) = (enAzGenislik, satirYuksekligi, aralik, enCokSutun);
            Dock = DockStyle.Top;
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int adet = Controls.Count, alan = ClientSize.Width - Padding.Horizontal;
            if (_yerlesiyor || adet == 0 || alan <= 0) return;

            _yerlesiyor = true;   // aşağıdaki boyut değişiklikleri bu metodu yeniden tetiklemesin
            try
            {
                int aralik = Olcek.Px(_aralik), h = Olcek.Px(_satirYuksekligi);
                int sutun = Math.Clamp((alan + aralik) / (Olcek.Px(_enAzGenislik) + aralik), 1, Math.Min(_enCokSutun, adet));
                if (adet == 4 && sutun == 3) sutun = 2;   // 3 + 1 yerine 2 + 2: son kart tek başına kalmasın
                int w = (alan - aralik * (sutun - 1)) / sutun;
                for (int i = 0; i < adet; i++)
                    Controls[i].SetBounds(Padding.Left + i % sutun * (w + aralik), Padding.Top + i / sutun * (h + aralik), w, h);

                int satir = (adet + sutun - 1) / sutun;
                Height = Padding.Vertical + satir * h + (satir - 1) * aralik;
            }
            finally { _yerlesiyor = false; }
        }
    }

    /// <summary>
    /// Araç çubuğu satırı: solda düğmeler, sağda süzgeçler. İkisi yan yana sığmazsa sağdakiler alt satıra iner,
    /// düğmeler de gerekirse kendi içinde alt satıra geçer; böylece hiçbir düğme kesilmez.
    /// </summary>
    public class IkiYanliSatir : Panel
    {
        private readonly FlowLayoutPanel _sol;
        private readonly Control? _sag;
        private bool _yerlesiyor;

        public IkiYanliSatir(FlowLayoutPanel sol, Control? sag = null)
        {
            (_sol, _sag) = (sol, sag);
            Dock = DockStyle.Top;
            _sol.Dock = DockStyle.None;
            _sol.WrapContents = true;
            Controls.Add(_sol);
            if (_sag != null)
            {
                _sag.Dock = DockStyle.None;
                Controls.Add(_sag);
            }
            // Düğme yazıları (sayılar) değişince genişlikler de değişir; satır yeniden dizilir
            _sol.Layout += (s, e) => Yerlestir();
        }

        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            Yerlestir();
        }

        private void Yerlestir()
        {
            int alan = ClientSize.Width;
            if (_yerlesiyor || alan <= 0) return;
            _yerlesiyor = true;
            try
            {
                int solGenislik = _sol.Padding.Horizontal + _sol.Controls.Cast<Control>().Sum(c => c.Width + c.Margin.Horizontal);
                if (_sag is FlowLayoutPanel) _sag.Size = _sag.GetPreferredSize(Size.Empty);   // içindeki kutular büyüdüyse kesilmesin
                int sagGenislik = _sag?.Width ?? 0;
                bool yanYana = solGenislik + sagGenislik <= alan;

                int w = yanYana ? alan - sagGenislik : alan;
                int solYukseklik = _sol.GetPreferredSize(new Size(w, 0)).Height;
                _sol.SetBounds(0, 0, w, solYukseklik);
                int alt = solYukseklik;
                if (_sag != null)
                {
                    _sag.Location = yanYana ? new Point(alan - sagGenislik, 0) : new Point(0, solYukseklik);
                    alt = Math.Max(alt, _sag.Bottom);
                }
                Height = alt + Padding.Bottom;
            }
            finally { _yerlesiyor = false; }
        }
    }
}
