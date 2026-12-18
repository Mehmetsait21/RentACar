using System.Drawing;
using System.Globalization;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using RentACar.Business;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Müşterinin kendi adına kiralama başlatma penceresi: araç özeti, tarihler ve fiyat dökümü.
    /// Kurallar (ehliyet yaşı, çakışma, bakım...) KiralamaServisi'nde işletilir; hata olursa Türkçe uyarı çıkar.
    /// </summary>
    public class KiralamaOnayFormu : XtraForm
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        private readonly KiralamaServisi _kiralamaServisi = new();
        private readonly int _musteriId;
        private readonly Arac _arac;

        private DateEdit _alisEdit = null!;
        private DateEdit _iadeEdit = null!;
        private LabelControl _ozet = null!;

        /// <summary>Kiralama oluşturulduysa true (liste/rezervasyonlar yenilenir).</summary>
        public bool Kiralandi { get; private set; }

        public KiralamaOnayFormu(int musteriId, Arac arac, DateTime baslangic, DateTime bitis)
        {
            _musteriId = musteriId;
            _arac = arac;

            Text = "Kiralamayı Onayla";
            Icon = UygulamaSimgesi.Al();   // pencere ve görev çubuğu simgesi
            ClientSize = new Size(480, 640);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;

            ArayuzuOlustur(baslangic, bitis);
            OzetiGuncelle();
        }

        private void ArayuzuOlustur(DateTime baslangic, DateTime bitis)
        {
            var foto = new PictureEdit { Dock = DockStyle.Top, Height = 220, Image = AracFotografi.Getir(_arac.Plaka) };
            foto.Properties.SizeMode = PictureSizeMode.Zoom;
            foto.Properties.ShowMenu = false;
            foto.Properties.ReadOnly = true;
            foto.Properties.BorderStyle = BorderStyles.NoBorder;

            var baslik = new LabelControl
            {
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.None,
                Height = 64,
                Padding = new Padding(20, 6, 0, 0),
                AllowHtmlString = true,
                Text = $"<size=17><b>{_arac.Marka} {_arac.Model}</b></size> <size=10><color={ColorTranslator.ToHtml(Tema.SolukYazi)}>veya benzeri</color></size><br>" +
                       $"<size=10><color={ColorTranslator.ToHtml(Tema.Altin)}>{_arac.Kategori.Ad}</color> · {EnumYardimci.Metin(_arac.YakitTipi)} · {EnumYardimci.Metin(_arac.VitesTipi)}</size>"
            };

            // Tarihler
            _alisEdit = TarihEditoru(baslangic);
            _iadeEdit = TarihEditoru(bitis);
            _alisEdit.EditValueChanged += (s, e) =>
            {
                if (_alisEdit.EditValue is DateTime a && _iadeEdit.EditValue is DateTime i && i < a)
                    _iadeEdit.EditValue = a;
                OzetiGuncelle();
            };
            _iadeEdit.EditValueChanged += (s, e) => OzetiGuncelle();

            var tarihler = new TableLayoutPanel
            {
                Dock = DockStyle.Top, Height = 78, ColumnCount = 2, RowCount = 2, Padding = new Padding(20, 4, 20, 0)
            };
            tarihler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tarihler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tarihler.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            tarihler.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            tarihler.Controls.Add(Etiket("Alış Tarihi"), 0, 0);
            tarihler.Controls.Add(Etiket("İade Tarihi"), 1, 0);
            _alisEdit.Dock = DockStyle.Fill; _alisEdit.Margin = new Padding(0, 0, 6, 0);
            _iadeEdit.Dock = DockStyle.Fill; _iadeEdit.Margin = new Padding(6, 0, 0, 0);
            tarihler.Controls.Add(_alisEdit, 0, 1);
            tarihler.Controls.Add(_iadeEdit, 1, 1);

            // Fiyat dökümü
            _ozet = new LabelControl
            {
                Dock = DockStyle.Fill,
                AutoSizeMode = LabelAutoSizeMode.None,
                Padding = new Padding(20, 10, 20, 0),
                AllowHtmlString = true
            };
            _ozet.Appearance.TextOptions.VAlignment = VertAlignment.Top;
            _ozet.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            // Düğmeler
            var onayla = FormYardimci.Dugme("Kiralamayı Onayla", Simgeler.Baslat, Onayla);
            onayla.Dock = DockStyle.Fill;
            FormYardimci.DugmeyiOneCikar(onayla);
            var vazgec = FormYardimci.Dugme("Vazgeç", Simgeler.Iptal, () => Close());
            vazgec.Dock = DockStyle.Left;
            vazgec.Width = 110;
            var alt = new Panel { Dock = DockStyle.Bottom, Height = 64, Padding = new Padding(16, 10, 16, 12) };
            alt.Controls.Add(onayla);
            alt.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 10 });
            alt.Controls.Add(vazgec);

            // Fill olan önce, kenara yaslananlar sonra eklenir (Top olanlar ters sırayla dizilir)
            Controls.Add(_ozet);
            Controls.Add(alt);
            Controls.Add(tarihler);
            Controls.Add(baslik);
            Controls.Add(foto);
            AcceptButton = onayla;
        }

        private static DateEdit TarihEditoru(DateTime deger)
        {
            var edit = new DateEdit { EditValue = deger };
            edit.Properties.MinValue = DateTime.Today;
            edit.Properties.DisplayFormat.FormatString = "dd.MM.yyyy";
            edit.Properties.DisplayFormat.FormatType = FormatType.DateTime;
            edit.Properties.Mask.EditMask = "dd.MM.yyyy";
            edit.Properties.Mask.UseMaskAsDisplayFormat = true;
            return edit;
        }

        private static LabelControl Etiket(string metin)
        {
            var etiket = new LabelControl { Text = metin, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            etiket.Appearance.ForeColor = Tema.SolukYazi;
            return etiket;
        }

        // Tarihler değişince fiyat dökümü yeniden hesaplanır
        private void OzetiGuncelle()
        {
            try
            {
                if (_alisEdit.EditValue is not DateTime alis || _iadeEdit.EditValue is not DateTime iade)
                    return;

                var ozet = _kiralamaServisi.FiyatOzetiHesapla(_arac.Id, alis, iade);
                string soluk = ColorTranslator.ToHtml(Tema.SolukYazi);
                string metin = $"<size=10><color={soluk}>{ozet.GunSayisi} gün × {ozet.GunlukUcret.ToString("N0", Tr)} ₺</color></size>  <b>{ozet.AraTutar.ToString("N0", Tr)} ₺</b><br>";
                if (ozet.KategoriFarki != 0)
                    metin += $"<size=10><color={soluk}>{ozet.KategoriAciklama}</color></size>  {ozet.KategoriFarki.ToString("+#,##0;-#,##0", Tr)} ₺<br>";
                if (ozet.UzunDonemUygulandi)
                    metin += $"<size=10><color={soluk}>Uzun dönem indirimi</color></size>  -{ozet.UzunDonemIndirimi.ToString("N0", Tr)} ₺<br>";
                metin += $"<br><size=10><color={soluk}>Toplam</color></size><br><size=24><b><color={ColorTranslator.ToHtml(Tema.Altin)}>{ozet.Toplam.ToString("N0", Tr)} ₺</color></b></size>";
                _ozet.Text = metin;
            }
            catch (IsKuraliException ex)
            {
                _ozet.Text = $"<color={ColorTranslator.ToHtml(Tema.Uyari)}>{ex.Message}</color>";   // ör. geçmiş tarih
            }
            catch (Exception ex)
            {
                _ozet.Text = $"<color={ColorTranslator.ToHtml(Tema.Tehlike)}>Fiyat hesaplanamadı: {ex.Message}</color>";
            }
        }

        private void Onayla()
        {
            try
            {
                if (_alisEdit.EditValue is not DateTime alis || _iadeEdit.EditValue is not DateTime iade)
                    throw new IsKuraliException("Lütfen alış ve iade tarihlerini seçin.");

                _kiralamaServisi.KiralamaBaslat(_musteriId, _arac.Id, alis, iade);
                Kiralandi = true;
                FormBildirici.KiralamaDegistiBildir();   // açık diğer sayfalar yenilensin
                FormYardimci.BilgiGoster("Kiralamanız oluşturuldu. Detayları \"Rezervasyonlarım\" sayfasında görebilirsiniz.");
                DialogResult = DialogResult.OK;
            }
            catch (IsKuraliException ex)
            {
                FormYardimci.UyariGoster(ex.Message);   // ör. araç o tarihlerde dolu, ehliyet yetersiz
            }
            catch (ArgumentException ex)
            {
                FormYardimci.UyariGoster(ex.Message);
            }
            catch (Exception ex)
            {
                FormYardimci.HataGoster("Kiralama başlatılırken bir hata oluştu:\n" + ex.Message);
            }
        }
    }
}
