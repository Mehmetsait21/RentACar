using System.Drawing;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace RentACar.UI
{
    /// <summary>
    /// Müşteri ve Kiralama formlarında ortak kullanılan küçük yardımcılar:
    /// düğme oluşturma, sütun ekleme ve kullanıcı mesajları. Kod tekrarını önler.
    /// </summary>
    public static class FormYardimci
    {
        /// <summary>SVG simgeli, tıklanınca verilen işi yapan düğme oluşturur.</summary>
        public static SimpleButton Dugme(string yazi, string simge, Action tiklandiginda)
        {
            var dugme = new SimpleButton { Text = yazi };
            dugme.ImageOptions.SvgImage = Simgeler.Al(simge);
            dugme.ImageOptions.SvgImageSize = new Size(20, 20);
            dugme.Click += (s, e) => tiklandiginda();
            return dugme;
        }

        /// <summary>Ana işlem düğmesini altın zemin ve kalın yazıyla öne çıkarır.</summary>
        public static void DugmeyiOneCikar(SimpleButton dugme)
        {
            dugme.Appearance.BackColor = Tema.Altin;
            dugme.Appearance.ForeColor = Tema.AltinUstuYazi;
            dugme.Appearance.Font = new Font(dugme.Font, FontStyle.Bold);
            dugme.Appearance.Options.UseBackColor = true;
            dugme.Appearance.Options.UseForeColor = true;
            dugme.Appearance.Options.UseFont = true;
            // Üzerine gelince, basılınca ve pasifken de yazı okunur kalsın (tema bu durumlarda rengi ezebilir)
            foreach (var durum in new[] { dugme.AppearanceHovered, dugme.AppearancePressed, dugme.AppearanceDisabled })
            {
                durum.BackColor = durum == dugme.AppearanceDisabled ? Color.FromArgb(120, Tema.Altin) : (durum == dugme.AppearancePressed ? Color.FromArgb(176, 140, 70) : Color.FromArgb(220, 184, 112));
                durum.ForeColor = Tema.AltinUstuYazi;
                durum.Options.UseBackColor = true;
                durum.Options.UseForeColor = true;
            }
            // Simge altın zeminde okunsun diye koyu renge boyanır
            if (dugme.ImageOptions.SvgImage != null)
            {
                dugme.ImageOptions.SvgImage = Simgeler.Boya(dugme.ImageOptions.SvgImage, Tema.AltinUstuYazi);
                // Tema paleti yeniden boyamasın; simgenin kendi rengi kullanılsın
                dugme.ImageOptions.SvgImageColorizationMode = DevExpress.Utils.SvgImageColorizationMode.None;
            }
        }

        /// <summary>Filtre düğmesini boyar: seçili olan altın zeminli ve kalın yazılı, diğerleri temanın varsayılanında.</summary>
        public static void FiltreDugmesiniBoya(SimpleButton dugme, bool secili)
        {
            dugme.Appearance.Options.UseBackColor = secili;
            dugme.Appearance.Options.UseForeColor = secili;
            dugme.Appearance.Options.UseFont = secili;
            if (!secili) return;
            dugme.Appearance.BackColor = Tema.Altin;
            dugme.Appearance.ForeColor = Tema.AltinUstuYazi;
            dugme.Appearance.Font = Tema.Yazi(9.75F, FontStyle.Bold);
        }

        /// <summary>Filtre düğmesinin genişliğini yazısına göre ayarlar (seçilince kalınlaşan yazıya göre ölçülür).</summary>
        public static void GenisligiYaziyaUydur(SimpleButton dugme)
        {
            using Font kalin = Tema.Yazi(9.75F, FontStyle.Bold);
            dugme.Width = Math.Max(Olcek.Px(84), TextRenderer.MeasureText(dugme.Text, kalin).Width + Olcek.Px(26));
        }

        /// <summary>
        /// Tek bilgi satırı: solda ad (uzunsa kelime kaydırır), sağda değer; ikisi hep aynı satırdadır.
        /// Her satır kendi küçük tablosu olduğu için satır sayısı değişince düzen bozulmaz.
        /// </summary>
        public static Control BilgiSatiri(string ad, string deger, Color? degerRengi = null, Color? adRengi = null, bool kalin = false)
        {
            var satir = new TableLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2, RowCount = 1, Margin = Padding.Empty
            };
            satir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            satir.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            satir.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var sol = new LabelControl { Text = ad, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(0, 3, 8, 3) };
            sol.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            sol.Appearance.ForeColor = adRengi ?? Tema.SolukYazi;
            var sag = new LabelControl { Text = deger, AutoSizeMode = LabelAutoSizeMode.Horizontal, Anchor = AnchorStyles.Right | AnchorStyles.Top, Padding = new Padding(0, 3, 0, 3) };
            sag.Appearance.ForeColor = degerRengi ?? Tema.AcikYazi;
            sag.Appearance.Font = Tema.Yazi(9.5F, kalin ? FontStyle.Bold : FontStyle.Regular);
            satir.Controls.Add(sol, 0, 0);
            satir.Controls.Add(sag, 1, 0);
            return satir;
        }

        /// <summary>Gride sütun ekler (gorunur=false ise sadece alan olarak tanımlanır).</summary>
        public static GridColumn SutunEkle(GridView gorunum, string alan, string baslik, int genislik = 80, bool gorunur = true)
        {
            GridColumn sutun = gorunur
                ? gorunum.Columns.AddVisible(alan, baslik)
                : gorunum.Columns.AddField(alan);
            sutun.Caption = baslik;
            if (gorunur) sutun.Width = genislik;
            return sutun;
        }

        /// <summary>
        /// Parola kutusu: yazılanlar noktalı görünür, sağdaki göz simgesiyle göster/gizle yapılır.
        /// </summary>
        public static TextEdit ParolaEditoru(string ipucu = "Parola")
        {
            var edit = new ButtonEdit();   // ButtonEdit: sağında düğme (göz simgesi) taşıyabilen metin kutusu
            edit.Properties.UseSystemPasswordChar = true;
            edit.Properties.NullValuePrompt = ipucu;
            edit.Properties.NullValuePromptShowForEmptyValue = true;
            edit.Properties.MaxLength = 100;

            var goz = new DevExpress.XtraEditors.Controls.EditorButton(DevExpress.XtraEditors.Controls.ButtonPredefines.Glyph)
            {
                ToolTip = "Parolayı göster / gizle"
            };
            goz.ImageOptions.SvgImage = Simgeler.Al("svgimages/icon%20builder/security_visibility.svg");
            goz.ImageOptions.SvgImageSize = new Size(18, 18);
            edit.Properties.Buttons.Clear();
            edit.Properties.Buttons.Add(goz);

            edit.ButtonClick += (s, e) =>
            {
                bool gizli = edit.Properties.UseSystemPasswordChar;
                edit.Properties.UseSystemPasswordChar = !gizli;   // gizliyse göster, görünüyorsa gizle
                goz.ImageOptions.SvgImage = Simgeler.Al(gizli
                    ? "svgimages/icon%20builder/security_visibilityoff.svg"
                    : "svgimages/icon%20builder/security_visibility.svg");
            };
            return edit;
        }

        public static void BilgiGoster(string mesaj) =>
            XtraMessageBox.Show(mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void UyariGoster(string mesaj) =>
            XtraMessageBox.Show(mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static void HataGoster(string mesaj) =>
            XtraMessageBox.Show(mesaj, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
