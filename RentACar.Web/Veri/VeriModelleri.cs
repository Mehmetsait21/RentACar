namespace RentACar.Web.Veri
{
    // Bu sınıflar sadece web sitesine aittir; rentacar.db şemasına dokunmaz.
    // Veriler Data/*.json dosyalarından okunur.

    public sealed record Sube(string Id, string Ad, string Sehir, string Adres, string Telefon, string CalismaSaatleri);

    /// <summary>Kampanya kartı ve detay sayfası içeriği. hesabaYansir: indirim fiyat hesaplayıcıya gerçekten uygulanıyor mu?</summary>
    public sealed record Kampanya(string Id, string Baslik, string Etiket, string Ozet, List<string> Detaylar, List<string> Kosullar, string Gecerlilik, bool HesabaYansir);

    /// <summary>Örnek müşteri yorumu (gerçek müşteri değildir).</summary>
    public sealed record Yorum(string Ad, string Sehir, int Puan, string Arac, string Metin);

    /// <summary>Sıkça sorulan soru ve cevabı.</summary>
    public sealed record SssOgesi(string Soru, string Cevap);

    /// <summary>Günlük ücretli ek hizmet (bebek koltuğu, tam kasko vb.).</summary>
    public sealed record EkHizmet(string Id, string Ad, string Aciklama, decimal GunlukUcret);
}
