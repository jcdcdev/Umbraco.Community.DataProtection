using Umbraco.Community.DataProtection.Composing;

namespace Umbraco.Community.DataProtection.Tests;

public class PackageManifestReaderTests
{
    [Fact]
    public async Task ReadPackageManifestsAsync_ReturnsPackageManifest()
    {
        var reader = new PackageManifestReader();

        var manifests = await reader.ReadPackageManifestsAsync();

        var manifest = Assert.Single(manifests);
        Assert.Equal(Constants.PackageName, manifest.Name);
        Assert.False(manifest.AllowPublicAccess);
        Assert.True(manifest.AllowTelemetry);
        Assert.Empty(manifest.Extensions);
        Assert.False(string.IsNullOrWhiteSpace(manifest.Version));
    }
}
