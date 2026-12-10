using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Me;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Me;

/// <summary>The signed-in person's rights over their own data: a copy, and deletion (product spec §13.2).</summary>
public interface IMyAccountAppService : IApplicationService
{
    Task<MyDataExportDto> GetDataExportAsync(CancellationToken cancellationToken = default);

    /// <summary>Deletes the account and redacts everything the person left; it cannot be undone.</summary>
    Task DeleteAsync(DeleteMyAccountDto input, CancellationToken cancellationToken = default);
}
