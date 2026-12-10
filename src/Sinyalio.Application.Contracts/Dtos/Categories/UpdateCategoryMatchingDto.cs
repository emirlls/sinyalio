namespace Sinyalio.Dtos.Categories;

/// <summary>Empty values go back to the platform default.</summary>
public class UpdateCategoryMatchingDto
{
    public double? RadiusMeters { get; set; }

    public int? WindowDays { get; set; }
}
