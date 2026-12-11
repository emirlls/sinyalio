using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using NetTopologySuite.Geometries;
using Sinyalio.Constants;
using Sinyalio.Dtos.Areas;
using Sinyalio.Entities.Areas;
using Sinyalio.Enums;
using Sinyalio.Repositories.Areas;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Services.Areas;

/// <summary>Public: visitors pick a city and browse the map before signing in.</summary>
[AllowAnonymous]
public class AreaAppService : SinyalioAppService, IAreaAppService
{
    private static readonly GeometryFactory Geometry = new(new PrecisionModel(), AreaConstants.Srid);

    private readonly IAreaRepository _areaRepository;

    public AreaAppService(IAreaRepository areaRepository)
    {
        _areaRepository = areaRepository;
    }

    public virtual async Task<ListResultDto<AreaDto>> SearchAsync(AreaSearchInput input, CancellationToken cancellationToken = default)
    {
        var areas = await _areaRepository.SearchAsync(
            AreaNameNormalizer.Normalize(input.Filter), input.Type, input.MaxResultCount, cancellationToken);
        return await ToListAsync(areas, cancellationToken);
    }

    public virtual async Task<ListResultDto<AreaDto>> GetListAsync(AreaListInput input, CancellationToken cancellationToken = default)
    {
        return await ToListAsync(await _areaRepository.GetChildrenAsync(input.ParentId, cancellationToken), cancellationToken);
    }

    public virtual async Task<AreaResolutionDto> ResolveAsync(AreaResolveInput input, CancellationToken cancellationToken = default)
    {
        var point = Geometry.CreatePoint(new Coordinate(input.Longitude, input.Latitude));
        var areas = await _areaRepository.GetContainingAsync(point, cancellationToken);
        var cityIds = await GetCityIdsAsync(areas, cancellationToken);
        return new AreaResolutionDto
        {
            City = Find(areas, AreaType.City, cityIds),
            District = Find(areas, AreaType.District, cityIds),
            Neighborhood = Find(areas, AreaType.Neighborhood, cityIds)
        };
    }

    private static AreaDto? Find(List<Area> areas, AreaType type, IReadOnlyDictionary<Guid, Guid?> cityIds)
    {
        var area = areas.FirstOrDefault(a => a.Type == type);
        return area is null ? null : ToDto(area, cityIds);
    }

    private async Task<ListResultDto<AreaDto>> ToListAsync(List<Area> areas, CancellationToken cancellationToken)
    {
        var cityIds = await GetCityIdsAsync(areas, cancellationToken);
        return new ListResultDto<AreaDto>(areas.Select(a => ToDto(a, cityIds)).ToList());
    }

    /// <summary>The province of each area: itself, its parent, or for a neighbourhood its district's parent.</summary>
    private async Task<Dictionary<Guid, Guid?>> GetCityIdsAsync(List<Area> areas, CancellationToken cancellationToken)
    {
        var districtIds = areas.Where(a => a.Type == AreaType.Neighborhood && a.ParentId.HasValue).Select(a => a.ParentId!.Value);
        var districtParents = await _areaRepository.GetParentIdsAsync(districtIds, cancellationToken);
        return areas.ToDictionary(a => a.Id, a => a.Type switch
        {
            AreaType.City => a.Id,
            AreaType.District => a.ParentId,
            _ => a.ParentId is { } districtId ? districtParents.GetValueOrDefault(districtId) : null
        });
    }

    private static AreaDto ToDto(Area area, IReadOnlyDictionary<Guid, Guid?> cityIds) => new()
    {
        Id = area.Id,
        ParentId = area.ParentId,
        CityId = cityIds.GetValueOrDefault(area.Id),
        Type = area.Type,
        Name = area.Name,
        DisplayPath = area.DisplayPath,
        Latitude = area.Center?.Y,
        Longitude = area.Center?.X,
        Bounds = ToBounds(area)
    };

    private static AreaBoundsDto? ToBounds(Area area)
    {
        if (area.Boundary is null || area.Boundary.IsEmpty)
        {
            return null;
        }

        var box = area.Boundary.EnvelopeInternal;
        return new AreaBoundsDto { West = box.MinX, South = box.MinY, East = box.MaxX, North = box.MaxY };
    }
}
