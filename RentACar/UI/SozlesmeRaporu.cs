using System.Drawing;
using System.Globalization;
using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrinting.Drawing;
using DevExpress.XtraReports.UI;
using RentACar.Business;

namespace RentACar.UI
{
    /// <summary>
    /// A4 kiralama sözleşmesi (DevExpress XtraReports). Bilgiler iş katmanından hazır gelir (SozlesmeBilgisi);
    /// bu sınıf yalnızca kâğıda yerleştirir. Ölçü birimi 1/100 inç: A4 = 827 × 1169.
    /// </summary>
    public sealed class SozlesmeRaporu : XtraReport
    {
        private static readonly CultureInfo Tr = new("tr-TR");
        private static readonly Color Altin = Color.FromArgb(150, 112, 40);      // beyaz kâğıtta okunan koyu altın
        private static readonly Color Koyu = Color.FromArgb(30, 30, 34);
        private static readonly Color Soluk = Color.FromArgb(105, 105, 112);
        private static readonly Color Cizgi = Color.FromArgb(205, 205, 210);

        private const float Kenar = 45, Genislik = 827 - 2 * Kenar, Aralik = 17, Yarim = (Genislik - Aralik) / 2;

        public SozlesmeRaporu(SozlesmeBilgisi s)
        {
            PaperKind = DXPaperKind.A4;
            Margins = new DXMargins(Kenar, Kenar, 40, 40);
            Font = Yazi(9);                       // Segoe UI: ş, ğ, ı, İ ve ₺ harflerini içerir, PDF'e gömülür
            ForeColor = Koyu;
            DisplayName = $"Sözleşme {s.RezervasyonNo}";
            ExportOptions.Pdf.DocumentOptions.Title = $"Kiralama Sözleşmesi {s.RezervasyonNo}";
            ExportOptions.Pdf.DocumentOptions.Author = "TAYŞİ rent a car";

            var ust = new ReportHeaderBand { HeightF = 84 };
            var govde = new DetailBand();
            var alt = new ReportFooterBand { KeepTogether = true };   // şartlar ve imzalar sayfa arasında bölünmez
            Bands.AddRange(new Band[] { ust, govde, alt });

            BasligiYaz(ust, s);
            GovdeyiYaz(govde, s);
            SartlariVeImzalariYaz(alt, s);
        }

        // ---------------------------------------------------------------- Bölümler

        private static void BasligiYaz(Band b, SozlesmeBilgisi s)
        {
            if (Simgeler.Al(Simgeler.Logo) is { } logo)
                b.Controls.Add(new XRPictureBox { ImageSource = new ImageSource(Simgeler.Boya(logo, Altin)), Sizing = ImageSizeMode.ZoomImage, BoundsF = new RectangleF(0, 4, 52, 52) });
            Etiket(b, "TAYŞİ", 62, 0, 200, 34, Yazi(20, DXFontStyle.Bold));
            Etiket(b, "rent a car", 63, 32, 200, 22, Yazi(11), Altin);

            Etiket(b, "ARAÇ KİRALAMA SÖZLEŞMESİ", 300, 0, Genislik - 300, 28, Yazi(14, DXFontStyle.Bold), hiza: TextAlignment.MiddleRight);
            Etiket(b, $"Rezervasyon No: {s.RezervasyonNo}", 300, 27, Genislik - 300, 20, Yazi(10, DXFontStyle.Bold), Altin, TextAlignment.MiddleRight);
            Etiket(b, $"Düzenleme tarihi: {Gun(DateTime.Today)}", 300, 46, Genislik - 300, 18, Yazi(8.5f), Soluk, TextAlignment.MiddleRight);
            b.Controls.Add(new XRLine { BoundsF = new RectangleF(0, 68, Genislik, 6), ForeColor = Altin, LineWidth = 2 });
        }

        private static void GovdeyiYaz(Band b, SozlesmeBilgisi s)
        {
            // İki sütunlu bilgi tabloları: solda müşteri ve tarihler, sağda araç ve güvence
            var arac = new List<(string, string)>
            {
                ("Marka / Model", s.Arac), ("Plaka", s.Plaka), ("Kategori", s.Kategori), ("Model Yılı", s.Yil.ToString()),
                ("Yakıt / Vites", $"{EnumYardimci.Metin(s.Yakit)} / {EnumYardimci.Metin(s.Vites)}"),
                ("Alış Kilometresi", Km(s.AlisKm))
            };
            if (s.TeslimTarihi != null) arac.Add(("İade Kilometresi", Km(s.IadeKm)));   // yalnızca araç teslim alındıysa
            float y = Math.Max(
                BilgiTablosu(b, "Müşteri (Kiracı)", 0, 0,
                    ("Ad Soyad", s.AdSoyad), ("TC Kimlik No", s.TcMaskeli), ("Telefon", s.Telefon), ("E-posta", s.Eposta ?? "—"),
                    ("Ehliyet No", s.EhliyetNo), ("Ehliyet Tarihi", Gun(s.EhliyetTarihi))),
                BilgiTablosu(b, "Araç", Yarim + Aralik, 0, arac.ToArray()));

            var tarihler = new List<(string, string)>
            {
                ("Alış Tarihi", Gun(s.Baslangic)), ("İade Tarihi", Gun(s.Bitis)), ("Süre", $"{s.GunSayisi} gün"),
                ("Alış Şubesi", s.AlisSubesi), ("İade Şubesi", s.IadeSubesi)
            };
            if (s.TeslimTarihi is DateTime teslim) tarihler.Add(("Teslim Alındı", Gun(teslim)));
            string muafiyet = s.Guvence == null ? "—" : s.Muafiyet == 0 ? "Yok" : Para(s.Muafiyet);
            y = Math.Max(
                BilgiTablosu(b, "Tarih ve Şubeler", 0, y + 10, tarihler.ToArray()),
                BilgiTablosu(b, "Güvence ve Muafiyet", Yarim + Aralik, y + 10,
                    ("Güvence Paketi", s.Guvence ?? "Seçilmedi"), ("Muafiyet Tutarı", muafiyet),
                    ("Kapsam", s.Kapsamlar.Count == 0 ? "—" : string.Join(", ", s.Kapsamlar))));

            y = FiyatTablosu(b, s, y + 10);
            b.HeightF = y + 10;
        }

        private static float FiyatTablosu(Band b, SozlesmeBilgisi s, float y)
        {
            y = BolumBasligi(b, "Fiyat Dökümü ve Ödeme", 0, y, Genislik);
            var satirlar = s.Fiyat.Kalemler.Select(k => (k.Ad, Para(k.Tutar), Kalin: false, Renk: Koyu)).ToList();
            satirlar.Add(("Toplam", Para(s.Toplam), true, Altin));
            foreach (SozlesmeOdemesi o in s.Odemeler)   // kart bilgisi yazılmaz: yalnızca tip, tarih ve tutar
                satirlar.Add(($"Ödeme tipi: {EnumYardimci.Metin(o.Tip)} · {Gun(o.Tarih)}", Para(o.Tutar), false, Soluk));
            if (s.Odemeler.Count == 0) satirlar.Add(("Ödeme tipi", "Henüz ödeme alınmadı", false, Soluk));
            satirlar.Add(("Ödenen Tutar", Para(s.Odenen), true, Koyu));
            satirlar.Add(("Kalan", Para(s.Kalan), true, Koyu));

            var tablo = Tablo(b, 0, y, Genislik, satirlar.Count);
            foreach (var (ad, tutar, kalin, renk) in satirlar)
            {
                var satir = new XRTableRow { HeightF = SatirYuksekligi };
                var yazi = Yazi(9, kalin ? DXFontStyle.Bold : DXFontStyle.Regular);
                satir.Cells.Add(Hucre(ad, 3, yazi, renk));
                satir.Cells.Add(Hucre(tutar, 1, yazi, renk, TextAlignment.MiddleRight));
                tablo.Rows.Add(satir);
            }
            tablo.EndInit();
            return y + tablo.HeightF;
        }

        private static void SartlariVeImzalariYaz(Band b, SozlesmeBilgisi s)
        {
            float y = BolumBasligi(b, "Kiralama Şartları", 0, 0, Genislik);
            string metin = string.Join("\r\n", KiralamaSartlari.Tumu.Select((m, i) => $"{i + 1}. {m}"));
            float yukseklik = KiralamaSartlari.Tumu.Count * 16f + 4;
            var sartlar = Etiket(b, metin, 0, y, Genislik, yukseklik, Yazi(8.5f), hiza: TextAlignment.TopLeft);
            sartlar.Multiline = true;
            sartlar.CanGrow = true;
            y += yukseklik + 10;

            Etiket(b, "Taraflar yukarıdaki bilgileri ve şartları okuyup kabul ederek bu sözleşmeyi imzalamıştır.", 0, y, Genislik, 18, Yazi(8.5f, DXFontStyle.Italic), Soluk);
            y += 26;
            ImzaAlani(b, "Kiraya Veren", "TAYŞİ rent a car", 0, y);
            ImzaAlani(b, "Kiracı", s.AdSoyad, Yarim + Aralik, y);
            b.HeightF = y + 104;
        }

        private static void ImzaAlani(Band b, string taraf, string ad, float x, float y)
        {
            Etiket(b, taraf, x, y, Yarim, 18, Yazi(9.5f, DXFontStyle.Bold), Altin);
            Etiket(b, ad, x, y + 18, Yarim, 18, Yazi(9));
            b.Controls.Add(new XRLine { BoundsF = new RectangleF(x, y + 80, Yarim * 0.75f, 4), ForeColor = Soluk });
            Etiket(b, "Tarih / İmza", x, y + 85, Yarim, 16, Yazi(8), Soluk);
        }

        // ---------------------------------------------------------------- Yardımcılar

        private const float SatirYuksekligi = 21;

        private static float BolumBasligi(Band b, string ad, float x, float y, float w)
        {
            Etiket(b, ad, x, y, w, 24, Yazi(10.5f, DXFontStyle.Bold), Altin);
            return y + 25;
        }

        // Başlıklı ad/değer tablosu; uzun değer satırı aşağı doğru büyütür. Dönüş: tablonun bittiği y
        private static float BilgiTablosu(Band b, string baslik, float x, float y, params (string Ad, string Deger)[] satirlar)
        {
            y = BolumBasligi(b, baslik, x, y, Yarim);
            var tablo = Tablo(b, x, y, Yarim, satirlar.Length);
            foreach (var (ad, deger) in satirlar)
            {
                // Değer sütununa bir satırda yaklaşık 38 harf sığar; daha uzunsa satır yüksekliği baştan artırılır
                int satirSayisi = 1 + Math.Max(0, deger.Length - 1) / 38;
                var satir = new XRTableRow { HeightF = SatirYuksekligi + (satirSayisi - 1) * 15 };
                satir.Cells.Add(Hucre(ad, 1, Yazi(8.5f), Soluk));
                satir.Cells.Add(Hucre(deger, 2, Yazi(9), Koyu));
                tablo.Rows.Add(satir);
            }
            tablo.EndInit();
            return y + tablo.Rows.Cast<XRTableRow>().Sum(r => r.HeightF);
        }

        private static XRTable Tablo(Band b, float x, float y, float w, int satirSayisi)
        {
            var tablo = new XRTable { BoundsF = new RectangleF(x, y, w, satirSayisi * SatirYuksekligi), Borders = BorderSide.All, BorderColor = Cizgi, BorderWidth = 0.75f };
            b.Controls.Add(tablo);
            tablo.BeginInit();
            return tablo;
        }

        private static XRTableCell Hucre(string metin, double pay, DXFont yazi, Color renk, TextAlignment hiza = TextAlignment.MiddleLeft) => new()
        {
            Text = metin, Weight = pay, Font = yazi, ForeColor = renk, TextAlignment = hiza, Padding = new PaddingInfo(7, 7, 1, 1), Multiline = true
        };

        private static XRLabel Etiket(Band b, string metin, float x, float y, float w, float h, DXFont yazi, Color? renk = null, TextAlignment hiza = TextAlignment.MiddleLeft)
        {
            var e = new XRLabel { Text = metin, BoundsF = new RectangleF(x, y, w, h), Font = yazi, ForeColor = renk ?? Koyu, TextAlignment = hiza, CanGrow = false, Padding = new PaddingInfo(0, 0, 0, 0) };
            b.Controls.Add(e);
            return e;
        }

        private static DXFont Yazi(float punto, DXFontStyle stil = DXFontStyle.Regular) => new("Segoe UI", punto, stil);
        private static string Km(int? km) => km is int k ? k.ToString("N0", Tr) + " km" : "—";
        private static string Gun(DateTime t) => t.ToString("d MMMM yyyy", Tr);
        private static string Para(decimal t) => (t < 0 ? "−" : "") + Math.Abs(t).ToString("N2", Tr) + " ₺";
    }
}
