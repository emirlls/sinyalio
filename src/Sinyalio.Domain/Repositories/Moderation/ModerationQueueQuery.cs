using System;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Reports;
using Sinyalio.Enums;

namespace Sinyalio.Repositories.Moderation;

/// <param name="CityId">Only reports in this city (the city itself, its districts or their neighbourhoods).</param>
/// <param name="PublishedSince">How far back <see cref="ModerationQueueView.RecentlyPublished"/> reaches.</param>
public sealed record ModerationQueueQuery(ModerationQueueView View, Guid? CityId, Guid? CategoryId, DateTime PublishedSince);

/// <summary>A report in the queue with the case that put it there.</summary>
public sealed record ModerationQueueEntry(Report Report, ModerationCase Case);
