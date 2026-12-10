namespace Sinyalio.Data.Areas;

/// <summary>Where the area seed file is (AreaSeed section); a relative path is read from the application folder.</summary>
public class AreaSeedOptions
{
    public const string DefaultFilePath = "Data/Seed/areas.geojson.gz";

    public string FilePath { get; set; } = DefaultFilePath;
}
