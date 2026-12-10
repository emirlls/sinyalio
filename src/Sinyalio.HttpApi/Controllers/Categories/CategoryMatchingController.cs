using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sinyalio.Dtos.Categories;
using Sinyalio.Permissions.Categories;
using Sinyalio.Services.Categories;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Controllers.Categories;

[Authorize(CategoryPermissions.Default)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/category-matching")]
public class CategoryMatchingController : SinyalioController, ICategoryMatchingAppService
{
    private readonly ICategoryMatchingAppService _matchingAppService;

    public CategoryMatchingController(ICategoryMatchingAppService matchingAppService)
    {
        _matchingAppService = matchingAppService;
    }

    [HttpGet]
    public Task<ListResultDto<CategoryMatchingDto>> GetListAsync(CancellationToken cancellationToken = default)
        => _matchingAppService.GetListAsync(cancellationToken);

    [HttpPut("{id:guid}")]
    [Authorize(CategoryPermissions.Manage)]
    public Task<CategoryMatchingDto> UpdateAsync(Guid id, UpdateCategoryMatchingDto input, CancellationToken cancellationToken = default)
        => _matchingAppService.UpdateAsync(id, input, cancellationToken);
}
