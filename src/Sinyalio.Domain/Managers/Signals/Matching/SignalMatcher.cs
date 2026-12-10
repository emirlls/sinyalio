using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using NetTopologySuite.Geometries;
using Sinyalio.Entities.Categories;
using Sinyalio.Entities.Signals;
using Sinyalio.Repositories.Signals;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Signals.Matching;

/// <summary>What a report is matched by: its category (signals are per top-level category), exact place and title.</summary>
public sealed record MatchQuery(Guid CategoryId, Guid? SubCategoryId, Point Location, string Title);

/// <summary>A published signal a report may belong to, with the reasons behind its score.</summary>
public sealed record SignalMatch(Signal Signal, double DistanceMeters, double DaysSinceLastSeen, double TextSimilarity, double Score);

/// <summary>
/// Finds the published signals a report most likely belongs to (spec §7.1): the same category, within the category's
/// distance and time window, ranked by <see cref="MatchScorer"/>. It only suggests; a person decides.
/// </summary>
public class SignalMatcher : DomainService
{
    private readonly ISignalRepository _signalRepository;
    private readonly IRepository<Category, Guid> _categoryRepository;
    private readonly SignalOptions _options;

    public SignalMatcher(ISignalRepository signalRepository, IRepository<Category, Guid> categoryRepository,
        IOptions<SignalOptions> options)
    {
        _signalRepository = signalRepository;
        _categoryRepository = categoryRepository;
        _options = options.Value;
    }

    /// <returns>Best first, at most <paramref name="maxCount"/>.</returns>
    public async Task<List<SignalMatch>> FindAsync(MatchQuery query, int maxCount, CancellationToken cancellationToken = default)
    {
        var (radius, window) = await RangeOfAsync(query, cancellationToken);
        var now = Clock.Now;

        var pool = await _signalRepository.GetCandidatesAsync(query.CategoryId, query.Location, radius, now.AddDays(-window),
            _options.MatchPoolSize, cancellationToken);

        return pool
            .Select(candidate =>
            {
                var days = Math.Max(0, (now - candidate.Signal.LastObservedAt).TotalDays);
                var text = TrigramSimilarity.Of(query.Title, candidate.Signal.Title);
                var score = MatchScorer.Score(candidate.DistanceMeters, radius, days, window, text, _options);
                return new SignalMatch(candidate.Signal, candidate.DistanceMeters, days, text, score);
            })
            .OrderByDescending(match => match.Score)
            .ThenBy(match => match.DistanceMeters)
            .Take(maxCount)
            .ToList();
    }

    /// <summary>The subcategory's own range, else the category's, else the platform default; each part on its own.</summary>
    private async Task<(double RadiusMeters, int WindowDays)> RangeOfAsync(MatchQuery query, CancellationToken cancellationToken)
    {
        var category = await _categoryRepository.FindAsync(query.CategoryId, cancellationToken: cancellationToken);
        var subCategory = query.SubCategoryId is { } id
            ? await _categoryRepository.FindAsync(id, cancellationToken: cancellationToken)
            : null;
        return (subCategory?.MatchRadiusMeters ?? category?.MatchRadiusMeters ?? _options.CandidateRadiusMeters,
            subCategory?.MatchWindowDays ?? category?.MatchWindowDays ?? _options.CandidateWindowDays);
    }
}
