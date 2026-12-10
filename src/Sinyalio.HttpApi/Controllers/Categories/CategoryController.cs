using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sinyalio.Dtos.Categories;
using Sinyalio.Services.Categories;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Controllers.Categories;

/// <summary>Public: visitors filter the map by category before signing in.</summary>
[AllowAnonymous]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix)]
public class CategoryController : SinyalioController, ICategoryAppService
{
    private readonly ICategoryAppService _categoryAppService;

    public CategoryController(ICategoryAppService categoryAppService)
    {
        _categoryAppService = categoryAppService;
    }

    [HttpGet("categories")]
    public Task<ListResultDto<CategoryDto>> GetListAsync(CancellationToken cancellationToken = default)
        => _categoryAppService.GetListAsync(cancellationToken);
}
