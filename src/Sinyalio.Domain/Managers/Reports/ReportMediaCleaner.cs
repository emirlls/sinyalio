using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Sinyalio.Repositories.Reports;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Reports;

/// <summary>
/// Removes the photos of reports rejected more than <see cref="ReportOptions.RejectedPhotoRetentionDays"/> ago
/// (REFERENCE_MAPPING §6). The report and its decision stay; only the pictures go.
/// </summary>
public class ReportMediaCleaner : DomainService
{
    private const int BatchSize = 100;

    private readonly IReportRepository _reportRepository;
    private readonly ReportAttachmentManager _attachmentManager;
    private readonly ReportOptions _options;

    public ReportMediaCleaner(IReportRepository reportRepository, ReportAttachmentManager attachmentManager, IOptions<ReportOptions> options)
    {
        _reportRepository = reportRepository;
        _attachmentManager = attachmentManager;
        _options = options.Value;
    }

    /// <returns>How many reports lost their photos.</returns>
    public async Task<int> RemoveExpiredAsync(CancellationToken cancellationToken = default)
    {
        var reports = await _reportRepository.GetRejectedWithPhotosAsync(
            Clock.Now.AddDays(-_options.RejectedPhotoRetentionDays), BatchSize, cancellationToken);
        foreach (var report in reports)
        {
            var photos = report.TakeOffPhotos();
            await _reportRepository.UpdateAsync(report, autoSave: true, cancellationToken);
            await _attachmentManager.DeleteFilesAsync(photos, cancellationToken);
        }

        return reports.Count;
    }
}
