using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Moderation;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;

namespace Sinyalio.Services.Moderation;

/// <summary>The moderators' work: the queue of submitted reports and the decisions on them (spec §5.5).</summary>
public interface IModerationAppService : IApplicationService
{
    /// <summary>Reports waiting for a decision, longest waiting first.</summary>
    Task<PagedResultDto<ModerationQueueItemDto>> GetQueueAsync(ModerationQueueInput input, CancellationToken cancellationToken = default);

    /// <summary>A report that was submitted at least once; a never-submitted draft is not found.</summary>
    Task<ModerationReportDto> GetReportAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IRemoteStreamContent> GetAttachmentAsync(Guid id, Guid attachmentId, CancellationToken cancellationToken = default);

    Task<ModerationReportDto> ApproveAsync(Guid id, ApproveReportDto input, CancellationToken cancellationToken = default);

    Task<ModerationReportDto> RejectAsync(Guid id, ModerationDecisionDto input, CancellationToken cancellationToken = default);

    /// <summary>Hands the report back to its owner as a draft, with a note on what to change.</summary>
    Task<ModerationReportDto> RequestEditAsync(Guid id, ModerationDecisionDto input, CancellationToken cancellationToken = default);
}
