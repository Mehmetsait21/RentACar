using System.Drawing;

namespace RentACar.UI
{
    /// <summary>
    /// Ekran ölçeği (DPI) için tek yer. Kodda boyutlar %100 ölçeğe (96 DPI) göre yazılır; %125, %150 gibi
    /// ölçeklerde burada gerçek piksele çevrilir.
    /// Kural: form kurulurken yazılan sabitler Uygula ile topluca büyür; sonradan eklenen kontroller Buyut'tan,
    /// Resize / çizim içindeki sayılar Px'ten geçer. DevExpress HTML şablonları ve TileView kart boyutları
    /// kendiliğinden ölçeklenir; onlara Mantiksal (96 DPI) değer verilir.
    /// </summary>
    public static class Olcek
    {
        private const int TemelDpi = 96;

        /// <summary>Uygulamanın bulunduğu ekranın DPI değeri (96 = %100, 144 = %150).</summary>
        public static int Dpi { get; private set; } = SistemDpi();

        private static int SistemDpi()
        {
            using var g = Graphics.FromHwnd(IntPtr.Zero);
            return (int)g.DpiX;
        }

        /// <summary>Pencere farklı ölçekli bir ekrana taşınınca ana pencere yeni değeri bildirir.</summary>
        public static void DpiDegisti(int yeniDpi) => Dpi = yeniDpi;

        /// <summary>96 DPI'ya göre yazılmış ölçüyü ekrandaki piksele çevirir.</summary>
        public static int Px(int deger) => (int)Math.Round(deger * Dpi / (double)TemelDpi);

        /// <summary>Ekrandaki pikseli 96 DPI ölçüsüne çevirir (sütun hesabı ve HTML şablonları için).</summary>
        public static int Mantiksal(int piksel) => piksel * TemelDpi / Dpi;

        /// <summary>Formun o ana kadar eklenmiş tüm kontrollerini ekran ölçeğine getirir. Kurulumun sonunda bir kez çağrılır.</summary>
        public static void Uygula(ContainerControl form)
        {
            form.AutoScaleDimensions = new SizeF(TemelDpi, TemelDpi);
            form.AutoScaleMode = AutoScaleMode.Dpi;
            form.PerformAutoScale();
        }

        /// <summary>Form ölçeklendikten sonra oluşturulan kontrolü (içindekilerle birlikte) ekran ölçeğine getirir.</summary>
        public static T Buyut<T>(T kontrol) where T : Control
        {
            float oran = Dpi / (float)TemelDpi;
            if (oran == 1f) return kontrol;
            // DevExpress kontrolleri, tanıtıcısı (handle) görünür bir panele eklenirken oluşursa kendini de büyütür
            // ve boyut iki kat artar. Tanıtıcı önce oluşturulunca her kontrol tam bir kez büyür.
            _ = kontrol.Handle;
            kontrol.Scale(new SizeF(oran, oran));
            return kontrol;
        }
    }
}
