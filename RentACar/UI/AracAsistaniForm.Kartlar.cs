using System.Drawing;
using System.Globalization;
using DevExpress.Utils;
using DevExpress.Utils.Html;
using DevExpress.XtraEditors;
using RentACar.Business;
using RentACar.Business.Oneri;

namespace RentACar.UI
{
    // Asistan yanıtı: öneri kartları (fotoğraf, uyum puanı, gerekçe, güvence, fiyat) ve karşılaştırma paneli
    public partial class AracAsistaniForm
    {
        private static readonly CultureInfo Tr = new("tr-TR");
        private const int KartGenisligi = 272;     // 16:10 fotoğraf için 272 x 170
        private const int KartYuksekligi = 520;    // HTML kısmı
        private const int KartAltBosluk = 38;      // "Karşılaştır" kutusu
        private const int KartAraligi = 14;

        // Kartlardaki küçük simgeler (araç vitrinindekiyle aynı)
        private static readonly SvgImageCollection KartSimgeleri = SimgeleriOlustur();

        private static SvgImageCollection SimgeleriOlustur()
        {
            var s = new SvgImageCollection();
            s.Add("yakit", Simgeler.Boya(Simgeler.Al("svgimages/icon%20builder/weather_lightning.svg")!, Tema.SolukYazi));
            s.Add("vites", Simgeler.Boya(Simgeler.Al("svgimages/icon%20builder/actions_settings.svg")!, Tema.SolukYazi));
            s.Add("koltuk", Simgeler.Boya(Simgeler.Al("svgimages/icon%20builder/actions_user.svg")!, Tema.SolukYazi));
            s.Add("bagaj", Simgeler.Boya(Simgeler.Al("svgimages/icon%20builder/travel_suitcase.svg")!, Tema.SolukYazi));
            return s;
        }

        private sealed class KartVerisi
        {
            public KartVerisi(Image foto) => Foto = foto;
            public Image Foto { get; }
        }

        /// <summary>Bir yanıttaki öneri kartları; genişliğe göre yan yana dizilir, sığmazsa alt satıra geçer.</summary>
        private sealed class KartOgesi : SohbetOgesi
        {
            public List<Panel> Kartlar { get; } = new();
            public override IEnumerable<Control> Kontroller => Kartlar;

            public override int Yerlestir(int genislik, int y, Color zemin)
            {
                int kartW = Olcek.Px(KartGenisligi), aralik = Olcek.Px(KartAraligi), kenar = Olcek.Px(24);
                int sutun = Math.Max(1, (genislik - 2 * kenar + aralik) / (kartW + aralik));
                int yukseklik = Olcek.Px(KartYuksekligi) + Olcek.Px(KartAltBosluk);
                for (int i = 0; i < Kartlar.Count; i++)
                {
                    var kart = Kartlar[i];
                    kart.BackColor = zemin;
                    kart.SetBounds(kenar + i % sutun * (kartW + aralik), y + i / sutun * (yukseklik + aralik), kartW, yukseklik);
                }
                int satir = (Kartlar.Count + sutun - 1) / sutun;
                return satir * (yukseklik + aralik);
            }
        }

        // Karşılaştırma için seçilen öneriler (en fazla 3); sohbet boyunca birikir
        private readonly List<AsistanOnerisi> _secilenler = new();
        private readonly List<(AsistanOnerisi Oneri, CheckEdit Kutu)> _karsilastirmaKutulari = new();
        private Panel _karsilastirmaPaneli = null!;
        private HtmlContentControl _karsilastirmaTablosu = null!;

        // ---------------------------------------------------------------- Yanıtı göster

        private void YaniriGoster(AsistanYaniti yanit, DateTime bas, DateTime bit)
        {
            MotorRozetiniYaz(yanit.Motor == OneriMotoru.Gemini);

            // Gemini hata / kota / zaman aşımı verdiyse kullanıcıya kibar bir not düşülür
            if (yanit.YedegeGecildi && !string.IsNullOrWhiteSpace(yanit.Not))
                BalonEkle(yanit.Not!, BalonTuru.Not);

            BalonEkle(yanit.Aciklama, BalonTuru.Asistan);

            if (yanit.Oneriler.Count > 0)
            {
                var oge = new KartOgesi();
                foreach (var oneri in yanit.Oneriler) oge.Kartlar.Add(KartOlustur(oneri, bas, bit));
                Ekle(oge);
            }

            CipleriEkle(yanit.DevamOnerileri);
        }

        private Panel KartOlustur(AsistanOnerisi o, DateTime bas, DateTime bit)
        {
            var html = HtmlKontrol(KartHtml(o), KartCss(o.UyumPuani, 320), new KartVerisi(AracFotografi.Getir(o.Arac.Plaka)), KartSimgeleri);
            html.Dock = DockStyle.Top;
            html.Height = Olcek.Px(KartYuksekligi);
            html.ElementMouseClick += (s, e) =>
            {
                switch (e.ElementId)
                {
                    case "kirala":
                        // Önerilen güvence ve ek hizmetler (ör. Kar Zinciri) sihirbazda hazır gelir
                        KiralaIstendi?.Invoke(o.Arac.Id, bas, bit, o.Guvence?.Id, o.EkHizmetler.Select(h => h.Id).ToList());
                        break;
                    case "detay":
                        DetayIstendi?.Invoke(o.Arac.Id);
                        break;
                }
            };

            // DevExpress CSS'inde width kenarlığı içermez; genişlik elle düşülmezse sağ kenar kırpılır
            html.Resize += (s, e) => { if (html.Width > 50) html.HtmlTemplate.Styles = KartCss(o.UyumPuani, Olcek.Mantiksal(html.Width)); };

            var kutu = new CheckEdit { Dock = DockStyle.Bottom, Height = Olcek.Px(KartAltBosluk), Text = "Karşılaştır" };
            kutu.Properties.Appearance.Font = Tema.Yazi(9.5F);
            kutu.CheckedChanged += (s, e) => KarsilastirmaSecimi(o, kutu);
            _karsilastirmaKutulari.Add((o, kutu));

            var panel = new Panel();
            panel.Controls.Add(html);
            panel.Controls.Add(kutu);
            return panel;
        }

        private static string Para(decimal tutar) => tutar.ToString("N0", Tr) + " ₺";

        // Şablona yazılacak metin: yalnızca etiket sanılabilecek < ve > çevrilir. HtmlEncode Türkçe harfleri de kodlar,
        // DevExpress ise "&amp;" kodunu çözmez; bu yüzden kullanılmaz
        private static string E(string s) => s.Replace("<", "&lt;").Replace(">", "&gt;");

        private static string KartHtml(AsistanOnerisi o)
        {
            var arac = o.Arac;
            var (koltuk, bagaj) = KategoriDonanimi.Getir(arac.Kategori.Ad);
            string enUygun = o.EnUygun ? "<div class='rozet enuygun'>En uygun</div>" : string.Empty;

            // Gerekçeler en fazla 3 madde; kart taşmasın diye kısaltılır
            string gerekce = string.Concat(o.Gerekceler.Take(3).Select(g => $"<div class='g'>• {E(Kisalt(g, 64))}</div>"));
            string guvence = o.Guvence == null ? "Güvence: —" : $"Önerilen güvence: {o.Guvence.Ad}";
            if (o.EkHizmetler.Count > 0) guvence += " + " + string.Join(", ", o.EkHizmetler.Select(h => h.Ad));

            return $@"
<div class='kart'>
  <div class='foto'>
    <img class='resim' src='${{Foto}}' />
    <div class='rozet kategori'>{E(arac.Kategori.Ad)}</div>
    {enUygun}
  </div>
  <div class='ic'>
    <div class='baslik'>{E(arac.Marka)} {E(arac.Model)}</div>
    <div class='uyum'><div class='bar'><div class='dolu'></div></div><div class='yuzde'>%{o.UyumPuani} uyum</div></div>
    <div class='etiketler'>
      <div class='etiket'><img class='ikon' src='yakit' /><span>{E(EnumYardimci.Metin(arac.YakitTipi))}</span></div>
      <div class='etiket'><img class='ikon' src='vites' /><span>{E(EnumYardimci.Metin(arac.VitesTipi))}</span></div>
      <div class='etiket'><img class='ikon' src='koltuk' /><span>{koltuk} Koltuk</span></div>
      <div class='etiket'><img class='ikon' src='bagaj' /><span>{bagaj} L</span></div>
    </div>
    <div class='gerekceler'>{gerekce}</div>
    <div class='guvence'>{E(guvence)}</div>
    <div class='fiyat'>{Para(o.Toplam)}<span class='gun'>  toplam · {o.Dokum.GunSayisi} gün</span></div>
    <div class='dugmeler'>
      <div id='detay' class='dugme'>Detay</div>
      <div id='kirala' class='dugme altin'>Kirala</div>
    </div>
  </div>
</div>";
        }

        private static string Kisalt(string metin, int uzunluk) =>
            metin.Length <= uzunluk ? metin : metin[..(uzunluk - 1)].TrimEnd() + "…";

        private static string KartCss(int uyum, int genislik) => @"
.kart { width: " + (genislik - 2) + @"px; height: " + (KartYuksekligi - 2) + @"px; border-radius: 14px; background-color: #26262a; border: 1px solid #3c3c42; }
.foto { position: relative; width: 100%; height: 170px; }
.resim { width: 100%; height: 170px; border-radius: 14px 14px 0 0; }
.rozet { position: absolute; top: 10px; padding: 3px 11px; border-radius: 12px; font-size: 8.5pt; font-weight: bold; color: #ffffff; }
.kategori { left: 10px; background-color: rgba(20, 20, 24, 0.80); }
.enuygun { right: 10px; background-color: #c9a45c; color: #1c160a; }
.ic { padding: 10px 16px; }
.baslik { font-size: 14pt; font-weight: bold; color: #ffffff; }
.uyum { display: flex; align-items: center; margin-top: 6px; }
.bar { width: 120px; height: 7px; border-radius: 4px; background-color: #3c3c42; }
.dolu { width: " + Math.Clamp(uyum, 0, 100) * 120 / 100 + @"px; height: 7px; border-radius: 4px; background-color: #4cb078; }
.yuzde { margin-left: 10px; font-size: 9.5pt; font-weight: bold; color: #4cb078; }
.etiketler { display: flex; flex-wrap: wrap; margin-top: 8px; }
.etiket { display: flex; align-items: center; margin-right: 10px; margin-bottom: 3px; font-size: 9pt; color: #c8c8cd; }
.ikon { width: 14px; height: 14px; margin-right: 4px; }
.gerekceler { margin-top: 6px; height: 98px; }
.g { font-size: 9pt; color: #d0d0d5; margin-bottom: 3px; }
.guvence { font-size: 9pt; color: #c9a45c; margin-top: 4px; height: 36px; }
.fiyat { font-size: 17pt; font-weight: bold; color: #c9a45c; margin-top: 4px; }
.gun { font-size: 9pt; font-weight: normal; color: #a0a0a5; }
.dugmeler { display: flex; margin-top: 8px; }
.dugme { width: 112px; text-align: center; padding: 9px 0; margin-right: 10px; border-radius: 8px; border: 1px solid #55555c; color: #ffffff; font-size: 10pt; font-weight: bold; }
.dugme:hover { background-color: #3a3a40; }
.altin { margin-right: 0; background-color: #c9a45c; border: 1px solid #c9a45c; color: #1c160a; }
.altin:hover { background-color: #dcb870; }
";

        // ---------------------------------------------------------------- Karşılaştırma

        private Control KarsilastirmaPaneliOlustur()
        {
            _karsilastirmaPaneli = new Panel { Dock = DockStyle.Bottom, Height = 262, Visible = false, Padding = new Padding(24, 6, 24, 6) };
            var kapat = new SimpleButton { Text = "Karşılaştırmayı Kapat", Dock = DockStyle.Bottom, Height = 30 };
            kapat.Click += (s, e) => SecimleriTemizle();
            _karsilastirmaTablosu = HtmlKontrol("<div></div>", string.Empty);
            _karsilastirmaTablosu.Dock = DockStyle.Fill;
            _karsilastirmaTablosu.Resize += (s, e) => _karsilastirmaTablosu.HtmlTemplate.Styles = TabloCss(_karsilastirmaTablosu.Width);
            _karsilastirmaPaneli.Controls.Add(_karsilastirmaTablosu);
            _karsilastirmaPaneli.Controls.Add(kapat);
            return _karsilastirmaPaneli;
        }

        // 26 = iki yandaki iç boşluk (12+12) ve kenarlık (1+1)
        private static string TabloCss(int piksel) => @"
.tablo { width: " + Math.Max(100, Olcek.Mantiksal(piksel) - 26) + @"px; border-radius: 12px; background-color: #26262a; border: 1px solid #3c3c42; padding: 6px 12px; }
.sat { display: flex; height: 30px; align-items: center; border-bottom: 1px solid #34343a; }
.ust { height: 36px; }
.et { width: 130px; font-size: 9.5pt; color: #a0a0a5; }
.h { width: 200px; font-size: 10.5pt; color: #ffffff; }
.baslik { font-weight: bold; color: #c9a45c; }
.en { font-weight: bold; color: #4cb078; }
";

        private bool _secimGuncelleniyor;

        private void KarsilastirmaSecimi(AsistanOnerisi oneri, CheckEdit kutu)
        {
            if (_secimGuncelleniyor) return;
            if (kutu.Checked)
            {
                if (_secilenler.Count >= 3)
                {
                    // En fazla 3 araç karşılaştırılır
                    _secimGuncelleniyor = true;
                    kutu.Checked = false;
                    _secimGuncelleniyor = false;
                    FormYardimci.BilgiGoster("En fazla 3 aracı karşılaştırabilirsiniz.");
                    return;
                }
                _secilenler.Add(oneri);
            }
            else _secilenler.Remove(oneri);
            KarsilastirmayiGuncelle();
        }

        private void SecimleriTemizle()
        {
            _secimGuncelleniyor = true;
            try { foreach (var (_, kutu) in _karsilastirmaKutulari) if (!kutu.IsDisposed) kutu.Checked = false; }
            finally { _secimGuncelleniyor = false; }
            _secilenler.Clear();
            KarsilastirmayiGuncelle();
        }

        private void KartlariVeSecimleriSifirla()
        {
            _secilenler.Clear();
            _karsilastirmaKutulari.Clear();
            KarsilastirmayiGuncelle();
        }

        /// <summary>2-3 araç seçiliyse yan yana tablo gösterilir; her satırdaki en iyi değer vurgulanır.</summary>
        private void KarsilastirmayiGuncelle()
        {
            if (_secilenler.Count < 2) { _karsilastirmaPaneli.Visible = false; return; }

            var liste = _secilenler;

            // (satır adı, hücre metinleri, en iyi hücre indeksleri)
            var gunluk = liste.Select(o => o.GunlukOrtalama).ToList();
            var toplam = liste.Select(o => o.Toplam).ToList();
            var bagaj = liste.Select(o => KategoriDonanimi.Getir(o.Arac.Kategori.Ad).Bagaj).ToList();
            var koltuk = liste.Select(o => KategoriDonanimi.Getir(o.Arac.Kategori.Ad).Koltuk).ToList();

            var satirlar = new List<(string Ad, List<string> Hucre, List<bool> En)>
            {
                ("Günlük (ort.)", gunluk.Select(Para).ToList(), gunluk.Select(v => v == gunluk.Min()).ToList()),
                ("Toplam", toplam.Select(Para).ToList(), toplam.Select(v => v == toplam.Min()).ToList()),
                ("Bagaj", bagaj.Select(v => $"{v} L").ToList(), bagaj.Select(v => v == bagaj.Max()).ToList()),
                ("Koltuk", koltuk.Select(v => v.ToString()).ToList(), koltuk.Select(v => v == koltuk.Max()).ToList()),
                ("Yakıt", liste.Select(o => EnumYardimci.Metin(o.Arac.YakitTipi)).ToList(), liste.Select(_ => false).ToList()),
                ("Vites", liste.Select(o => EnumYardimci.Metin(o.Arac.VitesTipi)).ToList(), liste.Select(_ => false).ToList())
            };

            var sb = new System.Text.StringBuilder("<div class='tablo'>");
            sb.Append("<div class='sat ust'><div class='et'></div>");
            foreach (var o in liste) sb.Append($"<div class='h baslik'>{E(o.Arac.Marka)} {E(o.Arac.Model)}</div>");
            sb.Append("</div>");
            foreach (var (ad, hucre, en) in satirlar)
            {
                sb.Append($"<div class='sat'><div class='et'>{E(ad)}</div>");
                for (int i = 0; i < hucre.Count; i++)
                    sb.Append($"<div class='h{(en[i] ? " en" : "")}'>{E(hucre[i])}</div>");   // en iyi değer altınla vurgulanır
                sb.Append("</div>");
            }
            sb.Append("</div>");

            _karsilastirmaTablosu.Appearance.BackColor = _akis.BackColor;
            _karsilastirmaTablosu.HtmlTemplate.Template = sb.ToString();
            _karsilastirmaTablosu.HtmlTemplate.Styles = TabloCss(_karsilastirmaTablosu.Width);

            _karsilastirmaPaneli.Visible = true;
            Yerlestir();
        }
    }
}
