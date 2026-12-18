namespace RentACar.Business.Vitrin
{
    /// <summary>
    /// Kampanya bilgisi (kart ve detay içeriği). Veri Core içindeki kampanyalar.json dosyasından gelir;
    /// web ve masaüstü aynı kaynağı kullanır. Veritabanı şemasına dokunmaz.
    /// </summary>
    public class Kampanya
    {
        public string Id { get; init; } = string.Empty;
        public string Baslik { get; init; } = string.Empty;
        public string Etiket { get; init; } = string.Empty;

        /// <summary>"Bireysel" ya da "Kurumsal".</summary>
        public string Tur { get; init; } = "Bireysel";

        /// <summary>Kampanya kodu (ör. HAFTAICI10); müşteri "Kodu Kopyala" ile alır.</summary>
        public string Kod { get; init; } = string.Empty;

        /// <summary>İndirim yüzdesi (0 ise indirim değil, hediye/avantaj kampanyasıdır).</summary>
        public int IndirimOrani { get; init; }

        /// <summary>Kampanya görselinde kullanılacak aracın plakası (fotoğraf plakaya göre bulunur).</summary>
        public string AracPlakasi { get; init; } = string.Empty;

        public string Ozet { get; init; } = string.Empty;
        public List<string> Detaylar { get; init; } = new();
        public List<string> Kosullar { get; init; } = new();
        public string Gecerlilik { get; init; } = string.Empty;

        /// <summary>İndirim fiyat hesaplayıcıya gerçekten uygulanıyor mu?</summary>
        public bool HesabaYansir { get; init; }

        /// <summary>Rozet yazısı: "%10" ya da indirimsiz kampanyada "Hediye".</summary>
        public string RozetMetni => IndirimOrani > 0 ? $"%{IndirimOrani}" : "Hediye";
    }
}
