using System.Threading.Tasks;
using Sinyalio.Events.Reports;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;

namespace Sinyalio.Managers.Signals;

/// <summary>An owner withdrawing a published report takes it out of its signal, in the same unit of work.</summary>
public class SignalReportLifecycle : ILocalEventHandler<ReportWithdrawnEvent>, ITransientDependency
{
    private readonly SignalLinkManager _linkManager;

    public SignalReportLifecycle(SignalLinkManager linkManager)
    {
        _linkManager = linkManager;
    }

    public Task HandleEventAsync(ReportWithdrawnEvent eventData) => _linkManager.UnlinkAsync(eventData.ReportId, null);
}
