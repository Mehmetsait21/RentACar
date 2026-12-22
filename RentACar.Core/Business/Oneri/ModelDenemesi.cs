namespace RentACar.Business.Oneri
{
    /// <summary>
    /// Bir Gemini modeline yapılan tek denemenin ölçümü: kaç milisaniye sürdü, nasıl bitti ("200", "503", "zaman aşımı"...).
    /// Yalnızca model adı, süre ve kod tutulur; anahtar ya da istek içeriği hiçbir zaman yazılmaz.
    /// </summary>
    public sealed record ModelDenemesi(string Model, long SureMs, string Sonuc);
}
