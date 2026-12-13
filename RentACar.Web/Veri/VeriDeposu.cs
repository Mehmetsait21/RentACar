using System.Text.Json;

namespace RentACar.Web.Veri
{
    /// <summary>
    /// Şube, kampanya, yorum gibi vitrin verilerini Data klasöründeki JSON dosyalarından okur.
    /// Veriler açılışta bir kez yüklenir. Dosya yoksa ya da bozuksa liste boş döner (site çökmez).
    /// </summary>
    public sealed class VeriDeposu
    {
        private static readonly JsonSerializerOptions Ayar = new() { PropertyNameCaseInsensitive = true };
        private readonly string _klasor;
        private readonly ILogger<VeriDeposu> _log;

        public IReadOnlyList<Sube> Subeler { get; }
        public IReadOnlyList<EkHizmet> EkHizmetler { get; }
        public IReadOnlyList<Kampanya> Kampanyalar { get; }
        public IReadOnlyList<Yorum> Yorumlar { get; }
        public IReadOnlyList<SssOgesi> Sss { get; }

        public VeriDeposu(IWebHostEnvironment ortam, ILogger<VeriDeposu> log)
        {
            _klasor = Path.Combine(ortam.ContentRootPath, "Data");
            _log = log;

            Subeler = Oku<Sube>("subeler.json");
            EkHizmetler = Oku<EkHizmet>("ek-hizmetler.json");
            Kampanyalar = Oku<Kampanya>("kampanyalar.json");
            Yorumlar = Oku<Yorum>("yorumlar.json");
            Sss = Oku<SssOgesi>("sss.json");
        }

        public Sube? SubeBul(string? id) => Subeler.FirstOrDefault(s => s.Id == id);

        public Kampanya? KampanyaBul(string? id) => Kampanyalar.FirstOrDefault(k => k.Id == id);

        private List<T> Oku<T>(string dosyaAdi)
        {
            try
            {
                string yol = Path.Combine(_klasor, dosyaAdi);
                if (!File.Exists(yol))
                {
                    _log.LogWarning("{Dosya} bulunamadı, boş liste kullanılacak.", dosyaAdi);
                    return new List<T>();
                }
                return JsonSerializer.Deserialize<List<T>>(File.ReadAllText(yol), Ayar) ?? new List<T>();
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "{Dosya} okunamadı, boş liste kullanılacak.", dosyaAdi);
                return new List<T>();
            }
        }
    }
}
