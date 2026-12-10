using System;
using Sinyalio.Enums;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Areas;

public class AreaDto : EntityDto<Guid>
{
    public Guid? ParentId { get; set; }

    public AreaType Type { get; set; }

    public string Name { get; set; } = default!;

    /// <summary>The name with its parents, e.g. "Moda Mahallesi, Kadıköy, İstanbul".</summary>
    public string DisplayPath { get; set; } = default!;
}
