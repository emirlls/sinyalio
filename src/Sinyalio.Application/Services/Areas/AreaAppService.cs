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
        return ToList(areas);
    }

    public virtual async Task<ListResultDto<AreaDto>> GetListAsync(AreaListInput input, CancellationToken cancellationToken = default)
    {
        return ToList(await _areaRepository.GetChildrenAsync(input.ParentId, cancellationToken));
    }

    public virtual async Task<AreaResolutionDto> ResolveAsync(AreaResolveInput input, CancellationToken cancellationToken = default)
    {
        var point = Geometry.CreatePoint(new Coordinate(input.Longitude, input.Latitude));
        var areas = await _areaRepository.GetContainingAsync(point, cancellationToken);
        return new AreaResolutionDto
        {
            City = Find(areas, AreaType.City),
            District = Find(areas, AreaType.District),
            Neighborhood = Find(areas, AreaType.Neighborhood)
        };
    }

    private static AreaDto? Find(List<Area> areas, AreaType type)
    {
        var area = areas.FirstOrDefault(a => a.Type == type);
        return area is null ? null : ToDto(area);
    }

    private static ListResultDto<AreaDto> ToList(IEnumerable<Area> areas) => new(areas.Select(ToDto).ToList());

    private static AreaDto ToDto(Area area) => new()
    {
        Id = area.Id,
        ParentId = area.ParentId,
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
