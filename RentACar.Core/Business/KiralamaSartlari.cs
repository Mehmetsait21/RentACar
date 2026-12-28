using RentACar.Business.FiyatHesaplama;

namespace RentACar.Business
{
    /// <summary>
    /// Kiralama şartlarının tek kaynağı: sihirbazın onay adımı kısa listeyi, PDF sözleşme tam listeyi gösterir.
    /// Rakamlar iş kurallarındaki sabitlerden okunur; kural değişirse metin de değişir.
    /// </summary>
    public static class KiralamaSartlari
    {
        private static readonly string GecikmeKatsayisi =
            FiyatHesaplayiciBase.GecikmeCezaKatsayisi.ToString("0.##", new System.Globalization.CultureInfo("tr-TR"));

        /// <summary>Onay adımında gösterilen temel şartlar.</summary>
        public static IReadOnlyList<string> Ozet { get; } = new[]
        {
            "Araç, aldığınız yakıt seviyesinde ve kilometre kaydıyla teslim edilmelidir.",
            $"Geç teslimde her gecikme günü günlük ücretin {GecikmeKatsayisi} katı tahsil edilir.",
            "Seçtiğiniz güvence paketindeki muafiyet tutarı hasar durumunda sizin payınızdır.",
            "Başlamış kiralamalar iptal edilemez."
        };

        /// <summary>Sözleşmeye yazılan tüm maddeler (özet + ek maddeler).</summary>
        public static IReadOnlyList<string> Tumu { get; } = Ozet.Concat(new[]
        {
            "Aracı yalnızca sözleşmede adı geçen sürücü (ve ek sürücü hizmeti alındıysa tanımlanan ek sürücü) kullanabilir.",
            "Kaza veya hasar durumunda araç yerinden oynatılmadan tutanak tutulmalı ve şubeye haber verilmelidir.",
            "Kiralama süresindeki trafik cezaları ile otoyol ve köprü geçiş ücretleri kiracıya aittir."
        }).ToArray();
    }
}
