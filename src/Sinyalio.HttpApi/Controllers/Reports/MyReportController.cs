using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sinyalio.Constants;
using Sinyalio.Dtos.Reports;
using Sinyalio.Permissions.Reports;
using Sinyalio.RateLimiting;
using Sinyalio.Services.Reports;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Content;

namespace Sinyalio.Controllers.Reports;

[Authorize(ReportPermissions.Default)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/reports")]
public class MyReportController : SinyalioController, IMyReportAppService
{
    private readonly IMyReportAppService _myReportAppService;

    public MyReportController(IMyReportAppService myReportAppService)
    {
        _myReportAppService = myReportAppService;
    }

    [HttpGet("my")]
    public Task<PagedResultDto<MyReportDto>> GetListAsync([FromQuery] MyReportListInput input, CancellationToken cancellationToken = default)
        => _myReportAppService.GetListAsync(input, cancellationToken);

    [HttpGet("{id:guid}")]
    public Task<MyReportDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => _myReportAppService.GetAsync(id, cancellationToken);

    [HttpGet("{id:guid}/similar-signals")]
    public Task<ListResultDto<SimilarSignalDto>> GetSimilarSignalsAsync(Guid id, CancellationToken cancellationToken = default)
        => _myReportAppService.GetSimilarSignalsAsync(id, cancellationToken);

    [HttpPost]
    [Authorize(ReportPermissions.Manage)]
    [EnableRateLimiting(RateLimitPolicies.ReportWrites)]
    public Task<MyReportDto> CreateAsync(ReportSaveDto input, CancellationToken cancellationToken = default)
        => _myReportAppService.CreateAsync(input, cancellationToken);

    [HttpPut("{id:guid}")]
    [Authorize(ReportPermissions.Manage)]
    [EnableRateLimiting(RateLimitPolicies.ReportWrites)]
    public Task<MyReportDto> UpdateAsync(Guid id, ReportSaveDto input, CancellationToken cancellationToken = default)
        => _myReportAppService.UpdateAsync(id, input, cancellationToken);

    [HttpDelete("{id:guid}")]
    [Authorize(ReportPermissions.Manage)]
    [EnableRateLimiting(RateLimitPolicies.ReportWrites)]
    public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => _myReportAppService.DeleteAsync(id, cancellationToken);

    [HttpPost("{id:guid}/submit")]
    [Authorize(ReportPermissions.Manage)]
    [EnableRateLimiting(RateLimitPolicies.ReportWrites)]
    public Task<MyReportDto> SubmitAsync(Guid id, CancellationToken cancellationToken = default)
        => _myReportAppService.SubmitAsync(id, cancellationToken);

    /// <summary>Adds a photo to a draft from multipart form field <c>file</c>.</summary>
    [HttpPost("{id:guid}/attachments")]
    [Authorize(ReportPermissions.Manage)]
    [EnableRateLimiting(RateLimitPolicies.ReportWrites)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ReportConstants.AttachmentRequestSizeLimitInBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ReportConstants.AttachmentRequestSizeLimitInBytes)]
    public Task<MyReportDto> AddAttachmentAsync(Guid id, [FromForm] ReportAttachmentUploadDto input, CancellationToken cancellationToken = default)
        => _myReportAppService.AddAttachmentAsync(id, input, cancellationToken);

    [HttpDelete("{id:guid}/attachments/{attachmentId:guid}")]
    [Authorize(ReportPermissions.Manage)]
    [EnableRateLimiting(RateLimitPolicies.ReportWrites)]
    public Task DeleteAttachmentAsync(Guid id, Guid attachmentId, CancellationToken cancellationToken = default)
        => _myReportAppService.DeleteAttachmentAsync(id, attachmentId, cancellationToken);

    [HttpGet("{id:guid}/attachments/{attachmentId:guid}")]
    public Task<IRemoteStreamContent> GetAttachmentAsync(Guid id, Guid attachmentId, CancellationToken cancellationToken = default)
        => _myReportAppService.GetAttachmentAsync(id, attachmentId, cancellationToken);

    [HttpPost("{id:guid}/withdraw")]
    [Authorize(ReportPermissions.Manage)]
    [EnableRateLimiting(RateLimitPolicies.ReportWrites)]
    public Task<MyReportDto> WithdrawAsync(Guid id, CancellationToken cancellationToken = default)
        => _myReportAppService.WithdrawAsync(id, cancellationToken);
}
