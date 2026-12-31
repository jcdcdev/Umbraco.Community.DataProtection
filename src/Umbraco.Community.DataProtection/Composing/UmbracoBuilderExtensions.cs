using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Infrastructure.Manifest;
using Umbraco.Community.DataProtection.Persistence;
using Umbraco.Extensions;

namespace Umbraco.Community.DataProtection.Composing;

public static class UmbracoBuilderExtensions
{
    public static IDataProtectionBuilder AddUmbracoDataProtection(this IUmbracoBuilder builder, string? applicationDiscriminator = null, Action<KeyManagementOptions>? configureOptions = null)
    {
        applicationDiscriminator ??= builder.Config[Constants.Configuration.ApplicationDiscriminator];

        builder.Services.TryAddSingleton<IPackageManifestReader, PackageManifestReader>();
        builder.PackageMigrationPlans().Add<MigrationPlan>();
        builder.Services.TryAddSingleton<UmbracoXmlRepository>();
        builder.Services.AddSingleton<IConfigureOptions<KeyManagementOptions>>(services =>
        {
            var repository = services.GetRequiredService<UmbracoXmlRepository>();
            return new ConfigureOptions<KeyManagementOptions>(options =>
            {
                options.XmlRepository = repository;
                options.AutoGenerateKeys = true;
                configureOptions?.Invoke(options);
            });
        });

        return builder.Services.AddDataProtection(x =>
        {
            if (!applicationDiscriminator.IsNullOrWhiteSpace())
            {
                x.ApplicationDiscriminator = applicationDiscriminator;
            }
        });
    }
}
