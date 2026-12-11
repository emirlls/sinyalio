using System;

namespace Sinyalio.Dtos.Areas;

public class AreaListInput
{
    /// <summary>The area whose children are listed; none lists the cities.</summary>
    public Guid? ParentId { get; set; }
}
