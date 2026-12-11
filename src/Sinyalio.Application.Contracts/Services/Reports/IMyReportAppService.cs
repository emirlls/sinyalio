using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Dtos.Reports;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;

namespace Sinyalio.Services.Reports;

/// <summary>The signed-in user's own reports. Another user's report is reported as not found.</summary>
public interface IMyReportAppService : IApplicationService
{
    Task<PagedResultDto<MyReportDto>> GetListAsync(MyReportListInput input, CancellationToken cancellationToken = default);

    Task<MyReportDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Published signals the report may already be part of, best first (at most five).</summary>
    Task<ListResultDto<SimilarSignalDto>> GetSimilarSignalsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MyReportDto> CreateAsync(ReportSaveDto input, CancellationToken cancellationToken = default);

    Task<MyReportDto> UpdateAsync(Guid id, ReportSaveDto input, CancellationToken cancellationToken = default);

    /// <summary>Deletes a draft; a submitted report is refused (NotEditable) and can only be withdrawn.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MyReportDto> SubmitAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MyReportDto> WithdrawAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Adds a photo to a draft with its metadata removed.</summary>
    Task<MyReportDto> AddAttachmentAsync(Guid id, ReportAttachmentUploadDto input, CancellationToken cancellationToken = default);

    Task DeleteAttachmentAsync(Guid id, Guid attachmentId, CancellationToken cancellationToken = default);

    Task<IRemoteStreamContent> GetAttachmentAsync(Guid id, Guid attachmentId, CancellationToken cancellationToken = default);
}
