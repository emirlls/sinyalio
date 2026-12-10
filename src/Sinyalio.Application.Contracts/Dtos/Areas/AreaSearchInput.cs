using Sinyalio.Constants;
using Sinyalio.Enums;

namespace Sinyalio.Dtos.Areas;

public class AreaSearchInput
{
    /// <summary>Part of the name; case and Turkish letters are ignored.</summary>
    public string Filter { get; set; } = default!;

    public AreaType? Type { get; set; }

    public int MaxResultCount { get; set; } = AreaConstants.DefaultSearchResultCount;
}
