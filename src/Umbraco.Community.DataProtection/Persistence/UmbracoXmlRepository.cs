using System.Xml;
using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Community.DataProtection.Persistence.Models;

namespace Umbraco.Community.DataProtection.Persistence;

public class UmbracoXmlRepository(IScopeProvider scopeProvider, ILogger<UmbracoXmlRepository> logger) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements()
    {
        try
        {
            using var scope = scopeProvider.CreateScope();
            var results = scope.Database.Fetch<DataProtectionKey>();
            var output = new List<XElement>(results.Count);

            foreach (var key in results)
            {
                if (string.IsNullOrWhiteSpace(key.Xml))
                {
                    logger.LogWarning("Skipping Data Protection key {KeyId} because it has no XML content", key.Id);
                    continue;
                }

                try
                {
                    output.Add(XElement.Parse(key.Xml));
                }
                catch (XmlException ex)
                {
                    logger.LogWarning(ex, "Skipping Data Protection key {KeyId} because its XML content is invalid", key.Id);
                }
            }

            scope.Complete();
            return output.AsReadOnly();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting Data Protection key elements");
            throw;
        }
    }

    public void StoreElement(XElement element, string friendlyName)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(friendlyName);

        try
        {
            using var scope = scopeProvider.CreateScope(autoComplete: false);
            var key = new DataProtectionKey
            {
                FriendlyName = friendlyName,
                Xml = element.ToString(SaveOptions.DisableFormatting)
            };
            scope.Database.Save(key);
            scope.Complete();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error storing Data Protection key {FriendlyName}", friendlyName);
            throw;
        }
    }
}
