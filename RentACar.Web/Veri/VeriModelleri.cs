namespace RentACar.Web.Veri
{
    // Bu sınıflar sadece web sitesine aittir; rentacar.db şemasına dokunmaz.
    // Veriler Data/*.json dosyalarından okunur.

    public sealed record Sube(string Id, string Ad, string Sehir, string Adres, string Telefon, string CalismaSaatleri);
}
