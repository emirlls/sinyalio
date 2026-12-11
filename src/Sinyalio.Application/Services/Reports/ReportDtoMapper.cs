using System.Linq;
using Sinyalio.Dtos.Reports;
using Sinyalio.Entities.Reports;

namespace Sinyalio.Services.Reports;

/// <summary>Copies a report into its owner's view, or a view built on it (the moderators').</summary>
public static class ReportDtoMapper
{
    public static T Fill<T>(T dto, Report report, string areaPath)
        where T : MyReportDto
    {
        dto.Id = report.Id;
        dto.Title = report.Title;
        dto.Description = report.Description;
        dto.CategoryId = report.CategoryId;
        dto.SubCategoryId = report.SubCategoryId;
        dto.ObservedAt = report.ObservedAt;
        dto.Visibility = report.Visibility;
        dto.Status = report.Status;
        dto.ModerationStatus = report.ModerationStatus;
        dto.ModerationReason = report.ModerationReason;
        dto.ModerationNote = report.ModerationNote;
        dto.Latitude = report.Location.Y;
        dto.Longitude = report.Location.X;
        dto.AreaId = report.AreaId;
        dto.AreaPath = areaPath;
        dto.CreationTime = report.CreationTime;
        dto.SubmittedAt = report.SubmittedAt;
        dto.WithdrawnAt = report.WithdrawnAt;
        dto.Attachments = report.Attachments.Select(a => new ReportAttachmentDto
        {
            Id = a.Id,
            ContentType = a.ContentType,
            Size = a.Size,
            Width = a.Width,
            Height = a.Height
        }).ToList();
        return dto;
    }
}
