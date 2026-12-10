using System.Threading.Tasks;
using Sinyalio.Entities.Moderation;
using Sinyalio.Events.Reports;
using Sinyalio.Repositories.Moderation;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;
using Volo.Abp.Guids;
using Volo.Abp.Timing;

namespace Sinyalio.Managers.Moderation;

/// <summary>
/// Keeps the moderation queue in step with reports, in the same unit of work: a submission opens a case, a
/// withdrawal cancels the open one. Reports do not need to know about moderation.
/// </summary>
public class ModerationCaseLifecycle :
    ILocalEventHandler<ReportSubmittedEvent>,
    ILocalEventHandler<ReportWithdrawnEvent>,
    ITransientDependency
{
    private readonly IModerationCaseRepository _caseRepository;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;

    public ModerationCaseLifecycle(IModerationCaseRepository caseRepository, IGuidGenerator guidGenerator, IClock clock)
    {
        _caseRepository = caseRepository;
        _guidGenerator = guidGenerator;
        _clock = clock;
    }

    public async Task HandleEventAsync(ReportSubmittedEvent eventData)
    {
        await _caseRepository.InsertAsync(new ModerationCase(_guidGenerator.Create(), eventData.ReportId));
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
