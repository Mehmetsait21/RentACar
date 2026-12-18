using System.Drawing;

namespace RentACar.UI
{
    /// <summary>
    /// Uygulama simgesi (uygulama.ico): .exe dosyasına derleme sırasında gömülür.
    /// Formlar pencere başlığında ve görev çubuğunda aynı simgeyi göstersin diye buradan alır.
    /// </summary>
    public static class UygulamaSimgesi
    {
        private static Icon? _simge;

        public static Icon? Al()
        {
            try
            {
                // Çalışan .exe'nin kendi simgesi okunur; bulunamazsa form varsayılan simgesiyle açılır
                if (_simge == null && Environment.ProcessPath != null)
                    _simge = Icon.ExtractAssociatedIcon(Environment.ProcessPath);
            }
            catch
            {
                _simge = null;
            }
            return _simge;
        }
    }
}
