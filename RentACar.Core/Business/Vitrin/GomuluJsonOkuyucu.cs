using System.Reflection;
using System.Text.Json;

namespace RentACar.Business.Vitrin
{
    /// <summary>
    /// Core derlemesine gömülü JSON dosyasını okuyup T listesine çevirir (generic).
    /// Dosya bozuksa ya da yoksa uygulama çökmesin diye boş liste döner.
    /// </summary>
    internal static class GomuluJsonOkuyucu
    {
        private static readonly JsonSerializerOptions Ayar = new() { PropertyNameCaseInsensitive = true };

        public static List<T> Oku<T>(string dosyaAdi)
        {
            try
            {
                var derleme = typeof(GomuluJsonOkuyucu).Assembly;
                string? kaynak = derleme.GetManifestResourceNames().FirstOrDefault(a => a.EndsWith(dosyaAdi, StringComparison.OrdinalIgnoreCase));
                if (kaynak == null)
                    return new List<T>();

                using Stream akis = derleme.GetManifestResourceStream(kaynak)!;
                return JsonSerializer.Deserialize<List<T>>(akis, Ayar) ?? new List<T>();
            }
            catch (JsonException)
            {
                return new List<T>();   // bozuk JSON: boş liste
            }
        }
    }
}
