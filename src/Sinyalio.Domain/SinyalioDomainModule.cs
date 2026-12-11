using Volo.Abp.BlobStoring;
using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace Sinyalio;

[DependsOn(
    typeof(AbpDddDomainModule),
    typeof(AbpBlobStoringModule),
    typeof(SinyalioDomainSharedModule)
)]
public class SinyalioDomainModule : AbpModule
{
}
