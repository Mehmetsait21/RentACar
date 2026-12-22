namespace RentACar.Business
{
    /// <summary>Telefon ve TC kimlik numarasının ekranda her yerde aynı biçimde yazılması için ortak yardımcı.</summary>
    public static class MetinBicimi
    {
        /// <summary>
        /// Telefonu tek biçime çevirir: "5051234567", "+90 505 123 45 67", "0505-123-4567" → "0505 123 45 67".
        /// Tanınmayan biçim olduğu gibi döner.
        /// </summary>
        public static string Telefon(string? telefon)
        {
            string rakamlar = new((telefon ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
            if (rakamlar.Length == 12 && rakamlar.StartsWith("90")) rakamlar = rakamlar[2..];   // +90 ülke kodu
            if (rakamlar.Length == 10) rakamlar = "0" + rakamlar;
            return rakamlar.Length == 11 && rakamlar[0] == '0'
                ? $"{rakamlar[..4]} {rakamlar[4..7]} {rakamlar[7..9]} {rakamlar[9..]}"
                : telefon?.Trim() ?? string.Empty;
        }

        /// <summary>TC kimlik numarasını gizler: "11312345692" → "113******92".</summary>
        public static string TcMaskele(string? tc) =>
            tc is { Length: 11 } ? $"{tc[..3]}******{tc[^2..]}" : "***********";
    }
}
