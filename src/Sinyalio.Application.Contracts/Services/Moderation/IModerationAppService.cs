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

    /// <summary>Published signals of the report's category near its exact place, nearest first.</summary>
    Task<ListResultDto<SignalCandidateDto>> GetSignalCandidatesAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Moves a published report to another signal, or to a new one.</summary>
    Task<ModerationReportDto> MoveReportAsync(Guid id, MoveReportDto input, CancellationToken cancellationToken = default);

    /// <summary>Takes a published report off its signal, with a reason its owner sees.</summary>
    Task<ModerationReportDto> UnpublishAsync(Guid id, ModerationDecisionDto input, CancellationToken cancellationToken = default);

    /// <summary>Makes a new decision on the report, whatever was decided before.</summary>
    Task<ModerationReportDto> ReviseAsync(Guid id, ReviseReportDto input, CancellationToken cancellationToken = default);

    /// <summary>The person's reports are published on submission again.</summary>
    Task LiftProbationAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Hands the report back to its owner as a draft, with a note on what to change.</summary>
    Task<ModerationReportDto> RequestEditAsync(Guid id, ModerationDecisionDto input, CancellationToken cancellationToken = default);
}
