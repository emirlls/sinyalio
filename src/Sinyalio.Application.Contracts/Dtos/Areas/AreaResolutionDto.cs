namespace Sinyalio.Dtos.Areas;

/// <summary>The areas a point lies in; a level is null when no area of it covers the point (e.g. outside the pilot cities).</summary>
public class AreaResolutionDto
{
    public AreaDto? City { get; set; }

    public AreaDto? District { get; set; }

    public AreaDto? Neighborhood { get; set; }
}
