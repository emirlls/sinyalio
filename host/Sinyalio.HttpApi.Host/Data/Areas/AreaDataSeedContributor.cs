using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Sinyalio.Entities.Areas;
using Sinyalio.Repositories.Areas;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace Sinyalio.Data.Areas;

/// <summary>
/// Adds the areas of the seed file that the database does not have yet (matched on the external code). Areas already
/// there are left as they are, so an administrator's changes survive every start; a missing file only logs a warning,
/// so a development database can run without boundaries.
/// </summary>
public class AreaDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IAreaRepository _areaRepository;
    private readonly IGuidGenerator _guidGenerator;
    private readonly AreaSeedOptions _options;
    private readonly ILogger<AreaDataSeedContributor> _logger;

    public AreaDataSeedContributor(
        IAreaRepository areaRepository,
        IGuidGenerator guidGenerator,
        IOptions<AreaSeedOptions> options,
        ILogger<AreaDataSeedContributor> logger)
    {
        _areaRepository = areaRepository;
        _guidGenerator = guidGenerator;
        _options = options.Value;
        _logger = logger;
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        if (context.TenantId is not null)
        {
            return;
        }

        var path = Path.IsPathRooted(_options.FilePath)
            ? _options.FilePath
            : Path.Combine(AppContext.BaseDirectory, _options.FilePath);
        if (!File.Exists(path))
        {
            _logger.LogWarning("The area seed file {Path} does not exist; no areas were added.", path);
            return;
        }

        List<AreaSeedRecord> records;
        await using (var file = File.OpenRead(path))
        {
            records = AreaSeedFile.Read(file);
        }

        var idsByCode = (await _areaRepository.GetListAsync())
            .ToDictionary(a => a.ExternalCode, a => a.Id);
        var added = 0;
        // The file lists parents first; inserting level by level keeps every parent saved before its children.
        foreach (var level in records.GroupBy(r => r.Type).OrderBy(g => g.Key))
        {
            var areas = new List<Area>();
            foreach (var record in level.Where(r => !idsByCode.ContainsKey(r.Code)))
            {
                var parentId = record.ParentCode is not null && idsByCode.TryGetValue(record.ParentCode, out var id) ? id : (Guid?)null;
                var area = new Area(_guidGenerator.Create(), record.Type, record.Name, record.Code, parentId,
                    record.Boundary, record.Center, record.DisplayPath);
                idsByCode[record.Code] = area.Id;
                areas.Add(area);
            }

            await _areaRepository.InsertManyAsync(areas, autoSave: true);
            added += areas.Count;
        }

        if (added > 0)
        {
            _logger.LogInformation("Added {Count} areas from {Path}.", added, path);
        }
    }
}
