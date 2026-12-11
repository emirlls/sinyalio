using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Platform;

public class PlatformUserListInput : PagedResultRequestDto
{
    /// <summary>Part of the user name, name, surname or e-mail address.</summary>
    public string? Filter { get; set; }
}
