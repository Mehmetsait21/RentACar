using System.Text.Json;
using RentACar.Business.Vitrin;

namespace RentACar.Web.Veri
{
    /// <summary>
    /// Yorum, SSS ve ek hizmet verilerini Data klasöründeki JSON dosyalarından okur.
    /// Veriler açılışta bir kez yüklenir. Dosya yoksa ya da bozuksa liste boş döner (site çökmez).
    /// </summary>
    public sealed class VeriDeposu
    {
        private static readonly JsonSerializerOptions Ayar = new() { PropertyNameCaseInsensitive = true };
        private readonly string _klasor;
        private readonly SubeServisi _subeServisi;
        private readonly KampanyaServisi _kampanyaServisi;
        private readonly ILogger<VeriDeposu> _log;

        // Şube ve kampanya verileri artık Core'daki servislerden gelir (masaüstüyle ortak)
        public IReadOnlyList<Sube> Subeler => _subeServisi.Listele();
        public IReadOnlyList<Kampanya> Kampanyalar => _kampanyaServisi.Listele();
        public IReadOnlyList<WebEkHizmet> EkHizmetler { get; }
        public IReadOnlyList<Yorum> Yorumlar { get; }
        public IReadOnlyList<SssOgesi> Sss { get; }

        public VeriDeposu(IWebHostEnvironment ortam, ILogger<VeriDeposu> log)
        {
            _subeServisi = new SubeServisi();
            _kampanyaServisi = new KampanyaServisi();
            _klasor = Path.Combine(ortam.ContentRootPath, "Data");
            _log = log;

            EkHizmetler = Oku<WebEkHizmet>("ek-hizmetler.json");
            Yorumlar = Oku<Yorum>("yorumlar.json");
            Sss = Oku<SssOgesi>("sss.json");
        }

        public Sube? SubeBul(string? id) => _subeServisi.Bul(id);

        public Kampanya? KampanyaBul(string? id) => _kampanyaServisi.Bul(id);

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
