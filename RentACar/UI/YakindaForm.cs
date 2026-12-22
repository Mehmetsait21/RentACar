using System.Drawing;
using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace RentACar.UI
{
    /// <summary>Henüz yapılmamış sayfalar için "Yakında" ekranı.</summary>
    public class YakindaForm : XtraForm
    {
        public YakindaForm(string sayfaAdi)
        {
            Text = sayfaAdi;

            var yazi = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                AllowHtmlString = true,
                Text = $"<size=26><b>{sayfaAdi}</b></size><br><br>" +
                       $"<size=18><color={ColorTranslator.ToHtml(Tema.Altin)}>Yakında</color></size><br>" +
                       "<size=11>Bu sayfa üzerinde çalışıyoruz.</size>"
            };
            yazi.Appearance.Font = Tema.Yazi(10F);
            yazi.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
            yazi.Appearance.TextOptions.VAlignment = VertAlignment.Center;
            yazi.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            Controls.Add(yazi);
            Olcek.Uygula(this);
        }
    }
}