using Sinyalio.Dtos.Signals;
using Sinyalio.Entities.Signals;

namespace Sinyalio.Services.Signals;

public static class SignalDtoMapper
{
    public static T Fill<T>(T dto, Signal signal, string areaPath)
        where T : SignalSummaryDto
    {
        dto.Id = signal.Id;
        dto.Title = signal.Title;
        dto.CategoryId = signal.CategoryId;
        dto.Latitude = signal.Center.Y;
        dto.Longitude = signal.Center.X;
        dto.AreaPath = areaPath;
        dto.Status = signal.Status;
        dto.InstitutionStatus = signal.InstitutionStatus;
        dto.ReportCount = signal.ReportCount;
        dto.ContributorCount = signal.ContributorCount;
        dto.ConfirmationCount = signal.ConfirmationCount;
        dto.ResolvedVoteCount = signal.ResolvedVoteCount;
        dto.FirstObservedAt = signal.FirstObservedAt;
        dto.LastObservedAt = signal.LastObservedAt;
        return dto;
    }
}
