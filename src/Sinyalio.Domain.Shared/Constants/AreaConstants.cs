namespace Sinyalio.Constants;

public static class AreaConstants
{
    public const int NameMaxLength = 128;
    public const int DisplayPathMaxLength = 400;
    public const int ExternalCodeMaxLength = 64;
    public const int CountryCodeLength = 2;
    public const int TypeMaxLength = 16;
    public const string DefaultCountryCode = "TR";

    /// <summary>WGS 84, the reference system of every stored coordinate.</summary>
    public const int Srid = 4326;

    public const int SearchTextMinLength = 2;
    public const int SearchTextMaxLength = 100;
    public const int DefaultSearchResultCount = 20;
    public const int MaxSearchResultCount = 50;
}
