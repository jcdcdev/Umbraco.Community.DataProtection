using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Packaging;
using Umbraco.Cms.Infrastructure.Manifest;
using Umbraco.Community.DataProtection.Composing;
using Umbraco.Community.DataProtection.Persistence;
using IScopeProvider = Umbraco.Cms.Infrastructure.Scoping.IScopeProvider;

namespace Umbraco.Community.DataProtection.Tests;

public class UmbracoBuilderExtensionsTests
{
    [Fact]
    public void AddUmbracoDataProtection_UsesConfiguredApplicationDiscriminatorAndRegistersServices()
    {
        var (builder, services, migrationPlans) = CreateBuilder(new Dictionary<string, string?>
        {
            [Constants.Configuration.ApplicationDiscriminator] = "configured-discriminator"
        });

        builder.Object.AddUmbracoDataProtection();

        using var provider = services.BuildServiceProvider();
        var dataProtectionOptions = provider.GetRequiredService<IOptions<DataProtectionOptions>>().Value;
        var keyManagementOptions = provider.GetRequiredService<IOptions<KeyManagementOptions>>().Value;

        Assert.Equal("configured-discriminator", dataProtectionOptions.ApplicationDiscriminator);
        Assert.IsType<UmbracoXmlRepository>(keyManagementOptions.XmlRepository);
        Assert.True(keyManagementOptions.AutoGenerateKeys);
        Assert.Equal(typeof(MigrationPlan), Assert.Single(migrationPlans.GetTypes()));
        Assert.Single(services, x => x.ServiceType == typeof(UmbracoXmlRepository));
        Assert.Single(services, x => x.ServiceType == typeof(IPackageManifestReader));
    }

    [Fact]
    public void AddUmbracoDataProtection_PrefersExplicitDiscriminatorOverConfiguration()
    {
        var (builder, services, _) = CreateBuilder(new Dictionary<string, string?>
        {
            [Constants.Configuration.ApplicationDiscriminator] = "configured-discriminator"
        });

        builder.Object.AddUmbracoDataProtection("explicit-discriminator");

        using var provider = services.BuildServiceProvider();
        var dataProtectionOptions = provider.GetRequiredService<IOptions<DataProtectionOptions>>().Value;

        Assert.Equal("explicit-discriminator", dataProtectionOptions.ApplicationDiscriminator);
    }

    [Fact]
    public void AddUmbracoDataProtection_WithoutDiscriminator_LeavesDefaultDiscriminator()
    {
        var (builder, services, _) = CreateBuilder(new Dictionary<string, string?>());

        builder.Object.AddUmbracoDataProtection();

        using var provider = services.BuildServiceProvider();
        var dataProtectionOptions = provider.GetRequiredService<IOptions<DataProtectionOptions>>().Value;

        Assert.Null(dataProtectionOptions.ApplicationDiscriminator);
    }

    [Fact]
    public void AddUmbracoDataProtection_InvokesConfigureOptionsCallback()
    {
        var (builder, services, _) = CreateBuilder(new Dictionary<string, string?>());
        var called = false;

        builder.Object.AddUmbracoDataProtection(configureOptions: options =>
        {
            called = true;
            options.AutoGenerateKeys = false;
        });

        using var provider = services.BuildServiceProvider();
        var keyManagementOptions = provider.GetRequiredService<IOptions<KeyManagementOptions>>().Value;

        Assert.True(called);
        Assert.False(keyManagementOptions.AutoGenerateKeys);
    }

    [Fact]
    public void AddUmbracoDataProtection_WhenCalledTwice_DoesNotDuplicateServicesOrMigrationPlan()
    {
        var (builder, services, migrationPlans) = CreateBuilder(new Dictionary<string, string?>());

        builder.Object.AddUmbracoDataProtection();
        builder.Object.AddUmbracoDataProtection();

        Assert.Single(services, x => x.ServiceType == typeof(UmbracoXmlRepository));
        Assert.Single(services, x => x.ServiceType == typeof(IPackageManifestReader));
        Assert.Single(migrationPlans.GetTypes());
    }

    [Fact]
    public void Composer_AppliesConfiguredApplicationDiscriminator()
    {
        var (builder, services, _) = CreateBuilder(new Dictionary<string, string?>
        {
            [Constants.Configuration.ApplicationDiscriminator] = "composer-discriminator"
        });

        new Composer().Compose(builder.Object);

        using var provider = services.BuildServiceProvider();
        var dataProtectionOptions = provider.GetRequiredService<IOptions<DataProtectionOptions>>().Value;

        Assert.Equal("composer-discriminator", dataProtectionOptions.ApplicationDiscriminator);
    }

    private static (Mock<IUmbracoBuilder> Builder, ServiceCollection Services, PackageMigrationPlanCollectionBuilder MigrationPlans) CreateBuilder(
        IDictionary<string, string?> configuration)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(Mock.Of<IScopeProvider>());

        var migrationPlans = new PackageMigrationPlanCollectionBuilder();
        var builder = new Mock<IUmbracoBuilder>();
        builder.SetupGet(x => x.Services).Returns(services);
        builder.SetupGet(x => x.Config).Returns(new ConfigurationBuilder().AddInMemoryCollection(configuration).Build());
        builder.Setup(x => x.WithCollectionBuilder<PackageMigrationPlanCollectionBuilder>()).Returns(migrationPlans);

        return (builder, services, migrationPlans);
    }
}
