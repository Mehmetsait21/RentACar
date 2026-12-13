namespace RentACar.Business.FiyatHesaplama
{
    /// <summary>
    /// Kiralama ücreti hesaplama sözleşmesi (interface).
    /// Her kategori bu arayüzü kendi kuralına göre uygular; KiralamaServisi
    /// hangi sınıfla çalıştığını bilmeden sadece bu arayüzü kullanır (çok biçimlilik).
    /// </summary>
    public interface IFiyatHesaplayici
    {
        /// <summary>Kullanıcıya gösterilebilecek kısa açıklama (ör. "%10 indirimli").</summary>
        string Aciklama { get; }

        /// <summary>Kiralama süresinin toplam ücretini hesaplar.</summary>
        decimal Hesapla(decimal gunlukUcret, int gunSayisi);

        /// <summary>Hesabın dökümünü verir (kategori farkı, uzun dönem indirimi, toplam).</summary>
        FiyatOzeti OzetHesapla(decimal gunlukUcret, int gunSayisi);

        /// <summary>Geç teslimde alınacak ek ücreti hesaplar.</summary>
        decimal GecikmeUcretiHesapla(decimal gunlukUcret, int gecikmeGunu);
    }
}
