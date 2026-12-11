using System.Threading.Tasks;
using Sinyalio.Entities.Moderation;
using Sinyalio.Enums;
using Sinyalio.Events.Reports;
using Sinyalio.Repositories.Moderation;
using Sinyalio.Repositories.Reports;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;
using Volo.Abp.Guids;
using Volo.Abp.Timing;

namespace Sinyalio.Managers.Moderation;

/// <summary>
/// Keeps the moderation queue in step with reports, in the same unit of work: a submission is screened and opens a
/// case, which is closed at once by publishing the report when screening holds nothing against it; a withdrawal
/// cancels the open case. Reports do not need to know about moderation.
/// </summary>
public class ModerationCaseLifecycle :
    ILocalEventHandler<ReportSubmittedEvent>,
    ILocalEventHandler<ReportWithdrawnEvent>,
    ITransientDependency
{
    private readonly IModerationCaseRepository _caseRepository;
    private readonly IReportRepository _reportRepository;
    private readonly ReportScreening _screening;
    private readonly ModerationManager _moderationManager;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;

    public ModerationCaseLifecycle(IModerationCaseRepository caseRepository, IReportRepository reportRepository,
        ReportScreening screening, ModerationManager moderationManager, IGuidGenerator guidGenerator, IClock clock)
    {
        _caseRepository = caseRepository;
        _reportRepository = reportRepository;
        _screening = screening;
        _moderationManager = moderationManager;
        _guidGenerator = guidGenerator;
        _clock = clock;
    }

    public async Task HandleEventAsync(ReportSubmittedEvent eventData)
    {
        var report = await _reportRepository.GetAsync(eventData.ReportId);
        var reasons = await _screening.ScreenAsync(report);

        // The case is stored even for a report published at once, so its history shows who decided.
        await _caseRepository.InsertAsync(new ModerationCase(_guidGenerator.Create(), report.Id, reasons), autoSave: true);
        if (reasons == ScreeningFlag.None)
        {
            await _moderationManager.AutoPublishAsync(report);
        }
    }

    public async Task HandleEventAsync(ReportWithdrawnEvent eventData)
    {
        var openCase = await _caseRepository.FindOpenByReportAsync(eventData.ReportId);
        if (openCase is null)
        {
            return;
        }

        openCase.Cancel(_clock.Now);
        await _caseRepository.UpdateAsync(openCase);
    }
}
