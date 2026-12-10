using Sinyalio.Enums;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Dtos.Reports;

public class MyReportListInput : PagedResultRequestDto
{
    public ReportStatus? Status { get; set; }
}
