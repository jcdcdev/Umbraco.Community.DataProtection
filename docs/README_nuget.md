# Data Protection

[![Documentation](https://jcdc.dev/badge/Documentation/primary/book)](https://docs.jcdc.dev/umbraco-community-dataprotection/latest)
[![Umbraco Marketplace](https://jcdc.dev/badge/Umbraco%20Marketplace/umbraco/umbraco)](https://marketplace.umbraco.com/package/Umbraco.Community.DataProtection)
[![GitHub](https://jcdc.dev/badge/GitHub/github/github)](https://github.com/jcdcdev/Umbraco.Community.DataProtection)
[![NuGet package downloads](https://jcdc.dev/badge/nuget/Umbraco.Community.DataProtection)](https://www.nuget.org/packages/Umbraco.Community.DataProtection)
[![Project Website](https://jcdc.dev/badge/Project%20Website/primary/laptop)](https://jcdc.dev/umbraco-packages/data-protection)

Simple [ASP.NET Core Data Protection](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/introduction) for Umbraco CMS.

Data protection keys are stored in the Umbraco database.

## Installation

```bash
dotnet add package Umbraco.Community.DataProtection
```

The package registers itself automatically. No additional `Composer` is required.

## Configuration

### Application discriminator

By default, ASP.NET Core Data Protection isolates applications using the content root path. If your Umbraco nodes use different content root paths, set the same application discriminator on every node so they can decrypt each other's payloads:

```json
{
  "Umbraco": {
    "Community": {
      "DataProtection": {
        "ApplicationDiscriminator": "my-umbraco-application"
      }
    }
  }
}
```

The value can also be set with the `Umbraco__Community__DataProtection__ApplicationDiscriminator` environment variable.

### Encrypting keys at rest

Defining a custom key repository disables the default at-rest key encryption. If you need encryption at rest, configure an explicit ASP.NET Core key encryptor, for example an X.509 certificate:

```csharp
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace Project.Web;

public class DataProtectionComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.AddDataProtection()
            .ProtectKeysWithCertificate(
                X509CertificateLoader.LoadPkcs12FromFile("certificate.pfx", "password"));
    }
}
```

Store the certificate and its password securely. Azure Key Vault and other `ProtectKeysWith*` providers supported by ASP.NET Core can also be used.

## Security

This project takes security and support seriously.
Please visit the [Security](https://github.com/jcdcdev/Umbraco.Community.DataProtection?tab=security-ov-file) page for more information.

## Contributing

Contributions to this package are most welcome! Please visit the [Contributing](https://github.com/jcdcdev/Umbraco.Community.DataProtection/contribute) page.

## Acknowledgements

Thank you to the following projects and individuals for their contributions. High five, you rock! 🤘🦄

- LottePitcher - [opinionated-package-starter](https://github.com/LottePitcher/opinionated-package-starter)
