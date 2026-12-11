using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Me;
using Volo.Abp.Application.Services;

namespace Sinyalio.Services.Me;

/// <summary>The signed-in person's own settings kept on their account, such as their city.</summary>
public interface IMyProfileAppService : IApplicationService
{
    Task<MyProfileDto> GetAsync(CancellationToken cancellationToken = default);

    Task<MyProfileDto> UpdateAsync(UpdateMyProfileDto input, CancellationToken cancellationToken = default);
}
