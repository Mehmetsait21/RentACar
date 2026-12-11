namespace RentACar.Business
{
    /// <summary>
    /// Kategori listesinde gösterilecek özet bilgi (kategori adı + o kategorideki araç sayısı).
    /// Form, veritabanı varlığı yerine bu hazır özeti kullanır.
    /// </summary>
    public class KategoriOzeti
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public int AracSayisi { get; set; }
    }
}
