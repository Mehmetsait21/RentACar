using RentACar.Entities;

namespace RentACar.Business.Odemeler
{
    /// <summary>
    /// Ödeme yöntemlerinin ortak sözleşmesi. Servisler ve ekranlar nakit mi kart mı diye sormaz;
    /// elindeki yöntemin TahsilEt metodunu çağırır, hangi sınıfın çalışacağı çalışma anında belli olur (polimorfizm).
    /// </summary>
    public interface IOdemeYontemi
    {
        /// <summary>Veritabanına yazılan ödeme tipi.</summary>
        OdemeTipi Tip { get; }

        /// <summary>Ekranda görünen kısa açıklama.</summary>
        string Aciklama { get; }

        /// <summary>Tahsilattan önce kart ekranı açılmalı mı?</summary>
        bool KartBilgisiGerekir { get; }

        /// <summary>Tutarı tahsil eder. Tahsil edilemezse IsKuraliException fırlatır; o zaman hiçbir kayıt yapılmaz.</summary>
        void TahsilEt(decimal tutar);
    }
}
