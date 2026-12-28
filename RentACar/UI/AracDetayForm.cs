using System.Drawing;
using System.Globalization;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using RentACar.Business;
using RentACar.Business.FiyatHesaplama;
using RentACar.Entities;

namespace RentACar.UI
{
    /// <summary>
    /// Araç detay sayfası (her rol görebilir): büyük fotoğraf, tüm özellikler, kategori fiyat kuralı,
    /// tarih seçince canlı fiyat özeti ve "Kirala" düğmesi. Kirala'nın ne yapacağına AnaForm oturuma göre karar verir.
    /// </summary>
    public class AracDetayForm : XtraForm
    {
        private static readonly CultureInfo Tr = new("tr-TR");

        private readonly KiralamaServisi _kiralamaServisi = new();
        private readonly Arac _arac;

        private DateEdit _alis = null!;
        private DateEdit _iade = null!;
        private LabelControl _ozet = null!;

        /// <summary>"Geri" düğmesine basılınca tetiklenir.</summary>
        public event Action? GeriIstendi;

        /// <summary>"Kirala" düğmesine basılınca tetiklenir: araç Id, alış, iade.</summary>
        public event Action<int, DateTime, DateTime>? KiralaIstendi;

        public AracDetayForm(Arac arac)
        {
            _arac = arac;
            Text = $"{arac.Marka} {arac.Model}";
            ArayuzuOlustur();
            Olcek.Uygula(this);
            OzetiGuncelle();
        }

        private void ArayuzuOlustur()
        {
            // Üst çubuk: geri dönüş düğmesi
            var geri = FormYardimci.Dugme("Geri", "svgimages/arrows/prev.svg", () => GeriIstendi?.Invoke());
            geri.Size = new Size(110, 38);
            geri.Location = new Point(24, 12);
            var ust = new Panel { Dock = DockStyle.Top, Height = 62 };
            ust.Controls.Add(geri);

            // Sol: büyük fotoğraf (alanı doldurur)
            var foto = new HeroPaneli { Dock = DockStyle.Fill, KoseYaricapi = 16, SolKaraltma = false, Foto = AracFotografi.Getir(_arac.Plaka) };
            var fotoKap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(24, 0, 12, 24) };
            fotoKap.Controls.Add(foto);

            // Sağ: bilgiler (dikey akış, kaydırılabilir)
            var kaydirma = new XtraScrollableControl { Dock = DockStyle.Right, Width = 500 };
            var bilgi = new FlowLayoutPanel
            {
                Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12, 0, 24, 16)
            };
            kaydirma.Controls.Add(bilgi);
            int ic = kaydirma.Width - bilgi.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth;

            // Başlık
            var baslik = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(ic, 78), AllowHtmlString = true,
                Text = $"<size=26><b>{_arac.Marka} {_arac.Model}</b></size><br><size=10><color={ColorTranslator.ToHtml(Tema.SolukYazi)}>veya benzeri · {_arac.Yil} model</color></size>" };
            baslik.Appearance.TextOptions.VAlignment = VertAlignment.Top;

            // Kategori ve durum rozetleri
            var rozetler = new FlowLayoutPanel { Size = new Size(ic, 38), WrapContents = false };
            var kategori = new Rozet { Margin = new Padding(0, 4, 10, 0) };
            kategori.Ayarla(_arac.Kategori.Ad, Tema.Altin, Tema.AltinUstuYazi);
            var durum = new Rozet { Margin = new Padding(0, 4, 0, 0) };
            durum.Ayarla(EnumYardimci.Metin(_arac.Durum), DurumGorunumu.AracRengi(_arac.Durum), Color.White);
            rozetler.Controls.Add(kategori);
            rozetler.Controls.Add(durum);

            // Özellikler: 3 satır x 2 sütun
            (int koltuk, int bagaj) = KategoriDonanimi.Getir(_arac.Kategori.Ad);
            var ozellikler = new TableLayoutPanel { Size = new Size(ic, 150), ColumnCount = 2, RowCount = 3 };
            ozellikler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            ozellikler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            for (int i = 0; i < 3; i++) ozellikler.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 3));   // satırlar eşit: yazılar kesilmez
            var ogeler = new[]
            {
                ("Yakıt", EnumYardimci.Metin(_arac.YakitTipi)), ("Vites", EnumYardimci.Metin(_arac.VitesTipi)),
                ("Koltuk", $"{koltuk} kişilik"), ("Bagaj", $"{bagaj} litre"),
                ("Model Yılı", _arac.Yil.ToString()), ("Kilometre", _arac.Kilometre.ToString("N0", Tr) + " km")
            };
            for (int i = 0; i < ogeler.Length; i++)
            {
                var kutu = new LabelControl { Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None, AllowHtmlString = true,
                    Text = $"<size=9><color={ColorTranslator.ToHtml(Tema.SolukYazi)}>{ogeler[i].Item1}</color></size><br><size=13><b>{ogeler[i].Item2}</b></size>" };
                ozellikler.Controls.Add(kutu, i % 2, i / 2);
            }

            // Kategori fiyat kuralı (IFiyatHesaplayici açıklaması)
            IFiyatHesaplayici hesaplayici = FiyatHesaplayiciFabrikasi.Olustur(_arac.Kategori);
            var kural = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(ic, 56), AllowHtmlString = true,
                Text = $"<size=9><b><color={ColorTranslator.ToHtml(Tema.Altin)}>FİYAT KURALI</color></b></size><br>" +
                       $"<size=10>{hesaplayici.Aciklama}. {FiyatHesaplayiciBase.UzunDonemGunSiniri} günden uzun kiralamalarda ek %{(int)(FiyatHesaplayiciBase.UzunDonemIndirimOrani * 100)} indirim uygulanır.</size>" };
            kural.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
            kural.Appearance.TextOptions.VAlignment = VertAlignment.Top;

            var gunluk = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(ic, 44), AllowHtmlString = true,
                Text = $"<size=22><b><color={ColorTranslator.ToHtml(Tema.Altin)}>{_arac.GunlukUcret.ToString("N0", Tr)} ₺</color></b></size> <size=10><color={ColorTranslator.ToHtml(Tema.SolukYazi)}>/ gün</color></size>" };

            // Tarihler
            _alis = TarihEditoru(DateTime.Today);
            _iade = TarihEditoru(DateTime.Today.AddDays(3));
            _alis.EditValueChanged += (s, e) =>
            {
                if (_alis.EditValue is DateTime a && _iade.EditValue is DateTime i && i < a) _iade.EditValue = a;
                OzetiGuncelle();
            };
            _iade.EditValueChanged += (s, e) => OzetiGuncelle();
            var tarihler = new TableLayoutPanel { Size = new Size(ic, 66), ColumnCount = 2, RowCount = 2 };
            tarihler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tarihler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            tarihler.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            tarihler.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            tarihler.Controls.Add(Etiket("Alış Tarihi"), 0, 0);
            tarihler.Controls.Add(Etiket("İade Tarihi"), 1, 0);
            _alis.Dock = _iade.Dock = DockStyle.Fill;
            _alis.Margin = new Padding(0, 0, 6, 0);
            _iade.Margin = new Padding(6, 0, 0, 0);
            tarihler.Controls.Add(_alis, 0, 1);
            tarihler.Controls.Add(_iade, 1, 1);

            _ozet = new LabelControl { AutoSizeMode = LabelAutoSizeMode.None, Size = new Size(ic, 130), AllowHtmlString = true };
            _ozet.Appearance.TextOptions.VAlignment = VertAlignment.Top;
            _ozet.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

            var kirala = FormYardimci.Dugme("Kirala", Simgeler.Kirala, Kirala);
            kirala.Size = new Size(ic, 48);
            FormYardimci.DugmeyiOneCikar(kirala);
            kirala.Enabled = new AracServisi().MusaitAraclariListele().Any(a => a.Id == _arac.Id);   // kirada, bakımda ya da belgesi geçmiş araç kiralanamaz

            foreach (Control c in new Control[] { baslik, rozetler, ozellikler, kural, gunluk, tarihler, _ozet, kirala })
            {
                c.Margin = new Padding(0, 0, 0, 10);
                bilgi.Controls.Add(c);
            }

            // Fill olan önce, kenara yaslananlar sonra eklenir
            Controls.Add(fotoKap);
            Controls.Add(kaydirma);
            Controls.Add(ust);

            // Dar pencerede fotoğraf üste geçer, bilgiler altına iner ve kaydırılır
            bool darDuzen = false;
            Resize += (s, e) =>
            {
                bool dar = ClientSize.Width < Olcek.Px(880);
                if (dar) fotoKap.Height = Math.Min(Olcek.Px(300), ClientSize.Height * 2 / 5);
                if (dar == darDuzen) return;
                darDuzen = dar;
                fotoKap.Dock = dar ? DockStyle.Top : DockStyle.Fill;
                kaydirma.Dock = dar ? DockStyle.Fill : DockStyle.Right;
                if (!dar) kaydirma.Width = Olcek.Px(500);
                Controls.SetChildIndex(dar ? kaydirma : fotoKap, 0);   // kalan alanı dolduran en önde olmalı
            };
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
            var e = new LabelControl { Text = metin, Dock = DockStyle.Fill, AutoSizeMode = LabelAutoSizeMode.None };
            e.Appearance.ForeColor = Tema.SolukYazi;
            return e;
        }

        // Tarih değişince fiyat dökümü canlı yeniden hesaplanır (IFiyatHesaplayici, KiralamaServisi üzerinden)
        private void OzetiGuncelle()
        {
            try
            {
                if (_alis.EditValue is not DateTime alis || _iade.EditValue is not DateTime iade) return;
                _ozet.Text = FiyatOzetiMetni.Olustur(_kiralamaServisi.FiyatOzetiHesapla(_arac.Id, alis, iade));
            }
            catch (IsKuraliException ex)
            {
                _ozet.Text = $"<color={ColorTranslator.ToHtml(Tema.Uyari)}>{ex.Message}</color>";
            }
            catch (Exception ex)
            {
                _ozet.Text = $"<color={ColorTranslator.ToHtml(Tema.Tehlike)}>Fiyat hesaplanamadı: {ex.Message}</color>";
            }
        }

        private void Kirala()
        {
            if (_alis.EditValue is not DateTime alis || _iade.EditValue is not DateTime iade)
            {
                FormYardimci.UyariGoster("Lütfen alış ve iade tarihlerini seçin.");
                return;
            }
            KiralaIstendi?.Invoke(_arac.Id, alis, iade);
        }
    }
}
