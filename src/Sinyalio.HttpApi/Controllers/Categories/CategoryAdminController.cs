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

[Authorize(CategoryPermissions.Manage)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/category-admin")]
public class CategoryAdminController : SinyalioController, ICategoryAdminAppService
{
    private readonly ICategoryAdminAppService _adminAppService;

    public CategoryAdminController(ICategoryAdminAppService adminAppService)
    {
        _adminAppService = adminAppService;
    }

    [HttpGet]
    public Task<ListResultDto<CategoryAdminDto>> GetListAsync(CancellationToken cancellationToken = default)
        => _adminAppService.GetListAsync(cancellationToken);

    [HttpPost]
    public Task<CategoryAdminDto> CreateAsync(CreateCategoryDto input, CancellationToken cancellationToken = default)
        => _adminAppService.CreateAsync(input, cancellationToken);

    [HttpPut("{id:guid}")]
    public Task<CategoryAdminDto> UpdateAsync(Guid id, UpdateCategoryDto input, CancellationToken cancellationToken = default)
        => _adminAppService.UpdateAsync(id, input, cancellationToken);

    [HttpPut("{id:guid}/active")]
    public Task<CategoryAdminDto> SetActiveAsync(Guid id, SetCategoryActiveDto input, CancellationToken cancellationToken = default)
        => _adminAppService.SetActiveAsync(id, input, cancellationToken);
}
