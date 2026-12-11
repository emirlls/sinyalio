using System;
using Volo.Abp.Application.Dtos;

using Sinyalio.Enums;

namespace Sinyalio.Dtos.Moderation;

public class ModerationQueueInput : PagedResultRequestDto
{
    /// <summary>Only reports in this city (its districts and neighbourhoods included).</summary>
    public Guid? CityId { get; set; }

    public Guid? CategoryId { get; set; }

    public ModerationQueueView View { get; set; }
}
