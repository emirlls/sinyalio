namespace Sinyalio.Dtos.Areas;

/// <summary>The box an area's boundary spans (WGS 84 degrees), for fitting a map to all of it.</summary>
public class AreaBoundsDto
{
    public double West { get; set; }

    public double South { get; set; }

    public double East { get; set; }

    public double North { get; set; }
}
