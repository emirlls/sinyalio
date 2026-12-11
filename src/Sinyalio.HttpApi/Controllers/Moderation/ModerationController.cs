using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sinyalio.Dtos.Moderation;
using Sinyalio.Permissions.Moderation;
using Sinyalio.Services.Moderation;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Content;

namespace Sinyalio.Controllers.Moderation;

[Authorize(ModerationPermissions.Default)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/moderation")]
public class ModerationController : SinyalioController, IModerationAppService
{
    private readonly IModerationAppService _moderationAppService;

    public ModerationController(IModerationAppService moderationAppService)
    {
        _moderationAppService = moderationAppService;
    }

    [HttpGet("queue")]
    public Task<PagedResultDto<ModerationQueueItemDto>> GetQueueAsync([FromQuery] ModerationQueueInput input, CancellationToken cancellationToken = default)
        => _moderationAppService.GetQueueAsync(input, cancellationToken);

    [HttpGet("reports/{id:guid}")]
    public Task<ModerationReportDto> GetReportAsync(Guid id, CancellationToken cancellationToken = default)
        => _moderationAppService.GetReportAsync(id, cancellationToken);

    [HttpGet("reports/{id:guid}/attachments/{attachmentId:guid}")]
    public Task<IRemoteStreamContent> GetAttachmentAsync(Guid id, Guid attachmentId, CancellationToken cancellationToken = default)
        => _moderationAppService.GetAttachmentAsync(id, attachmentId, cancellationToken);

    [HttpPost("reports/{id:guid}/approve")]
    [Authorize(ModerationPermissions.Manage)]
    public Task<ModerationReportDto> ApproveAsync(Guid id, ApproveReportDto input, CancellationToken cancellationToken = default)
        => _moderationAppService.ApproveAsync(id, input, cancellationToken);

    [HttpPost("reports/{id:guid}/reject")]
    [Authorize(ModerationPermissions.Manage)]
    public Task<ModerationReportDto> RejectAsync(Guid id, ModerationDecisionDto input, CancellationToken cancellationToken = default)
        => _moderationAppService.RejectAsync(id, input, cancellationToken);

    [HttpGet("reports/{id:guid}/signal-candidates")]
    public Task<ListResultDto<SignalCandidateDto>> GetSignalCandidatesAsync(Guid id, CancellationToken cancellationToken = default)
        => _moderationAppService.GetSignalCandidatesAsync(id, cancellationToken);

    [HttpPost("reports/{id:guid}/move")]
    [Authorize(ModerationPermissions.Manage)]
    public Task<ModerationReportDto> MoveReportAsync(Guid id, MoveReportDto input, CancellationToken cancellationToken = default)
        => _moderationAppService.MoveReportAsync(id, input, cancellationToken);

    [HttpPost("reports/{id:guid}/unpublish")]
    [Authorize(ModerationPermissions.Manage)]
    public Task<ModerationReportDto> UnpublishAsync(Guid id, ModerationDecisionDto input, CancellationToken cancellationToken = default)
        => _moderationAppService.UnpublishAsync(id, input, cancellationToken);

    [HttpPost("reports/{id:guid}/revise")]
    [Authorize(ModerationPermissions.Manage)]
    public Task<ModerationReportDto> ReviseAsync(Guid id, ReviseReportDto input, CancellationToken cancellationToken = default)
        => _moderationAppService.ReviseAsync(id, input, cancellationToken);

    [HttpPost("people/{userId:guid}/lift-probation")]
    [Authorize(ModerationPermissions.Manage)]
    public Task LiftProbationAsync(Guid userId, CancellationToken cancellationToken = default)
        => _moderationAppService.LiftProbationAsync(userId, cancellationToken);

    [HttpPost("reports/{id:guid}/request-edit")]
    [Authorize(ModerationPermissions.Manage)]
    public Task<ModerationReportDto> RequestEditAsync(Guid id, ModerationDecisionDto input, CancellationToken cancellationToken = default)
        => _moderationAppService.RequestEditAsync(id, input, cancellationToken);
}
