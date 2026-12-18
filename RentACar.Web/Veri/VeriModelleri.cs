namespace RentACar.Web.Veri
{
    // Bu sınıflar sadece web sitesine aittir; rentacar.db şemasına dokunmaz.
    // Veriler Data/*.json dosyalarından okunur.



    /// <summary>Örnek müşteri yorumu (gerçek müşteri değildir).</summary>
    public sealed record Yorum(string Ad, string Sehir, int Puan, string Arac, string Metin);

    /// <summary>Sıkça sorulan soru ve cevabı.</summary>
    public sealed record SssOgesi(string Soru, string Cevap);

    /// <summary>Günlük ücretli ek hizmet (bebek koltuğu, tam kasko vb.).</summary>
    public sealed record WebEkHizmet(string Id, string Ad, string Aciklama, decimal GunlukUcret);
}
