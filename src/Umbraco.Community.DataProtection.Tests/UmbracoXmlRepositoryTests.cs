using System.Data;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NPoco;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Community.DataProtection.Persistence;
using Umbraco.Community.DataProtection.Persistence.Models;
using IScope = Umbraco.Cms.Infrastructure.Scoping.IScope;
using IScopeProvider = Umbraco.Cms.Infrastructure.Scoping.IScopeProvider;

namespace Umbraco.Community.DataProtection.Tests;

public class UmbracoXmlRepositoryTests
{
    private readonly Mock<IScopeProvider> _scopeProvider = new();
    private readonly Mock<IScope> _scope = new();
    private readonly Mock<IUmbracoDatabase> _database = new();
    private readonly UmbracoXmlRepository _repository;

    public UmbracoXmlRepositoryTests()
    {
        _scopeProvider
            .Setup(x => x.CreateScope(
                It.IsAny<IsolationLevel>(),
                It.IsAny<RepositoryCacheMode>(),
                It.IsAny<IEventDispatcher?>(),
                It.IsAny<IScopedNotificationPublisher?>(),
                It.IsAny<bool?>(),
                It.IsAny<bool>(),
                It.IsAny<bool>()))
            .Returns(_scope.Object);
        _scope.SetupGet(x => x.Database).Returns(_database.Object);

        _repository = new UmbracoXmlRepository(_scopeProvider.Object, NullLogger<UmbracoXmlRepository>.Instance);
    }

    [Fact]
    public void GetAllElements_ReturnsValidKeysAndSkipsInvalidOrMissingXml()
    {
        var first = new XElement("key", new XAttribute("id", "first"));
        var second = new XElement("key", new XAttribute("id", "second"));
        var keys = new List<DataProtectionKey>
        {
            new() { Id = 1, FriendlyName = "key-1", Xml = first.ToString(SaveOptions.DisableFormatting) },
            new() { Id = 2, FriendlyName = "key-2", Xml = "<key" },
            new() { Id = 3, FriendlyName = "key-3", Xml = null },
            new() { Id = 4, FriendlyName = "key-4", Xml = string.Empty },
            new() { Id = 5, FriendlyName = "key-5", Xml = second.ToString(SaveOptions.DisableFormatting) }
        };
        _database.Setup(x => x.Fetch<DataProtectionKey>()).Returns(keys);

        var result = _repository.GetAllElements();

        Assert.Collection(
            result,
            element => Assert.Equal("first", element.Attribute("id")?.Value),
            element => Assert.Equal("second", element.Attribute("id")?.Value));
        _scope.Verify(x => x.Complete(), Times.Once);
    }

    [Fact]
    public void GetAllElements_WhenDatabaseReadFails_PropagatesException()
    {
        var exception = new InvalidOperationException("database unavailable");
        _database.Setup(x => x.Fetch<DataProtectionKey>()).Throws(exception);

        var thrown = Assert.Throws<InvalidOperationException>(() => _repository.GetAllElements());

        Assert.Same(exception, thrown);
        _scope.Verify(x => x.Complete(), Times.Never);
    }

    [Fact]
    public void StoreElement_PersistsKeyAndCompletesScope()
    {
        var element = new XElement("key", new XAttribute("id", "new-key"), new XElement("value", "secret"));
        DataProtectionKey? savedKey = null;
        _database
            .Setup(x => x.Save(It.IsAny<DataProtectionKey>()))
            .Callback<DataProtectionKey>(key => savedKey = key);

        _repository.StoreElement(element, "key-new");

        Assert.NotNull(savedKey);
        Assert.Equal("key-new", savedKey.FriendlyName);
        Assert.Equal(element.ToString(SaveOptions.DisableFormatting), savedKey.Xml);
        _scope.Verify(x => x.Complete(), Times.Once);
    }

    [Fact]
    public void StoreElement_WhenDatabaseWriteFails_PropagatesException()
    {
        var exception = new InvalidOperationException("database unavailable");
        _database.Setup(x => x.Save(It.IsAny<DataProtectionKey>())).Throws(exception);

        var thrown = Assert.Throws<InvalidOperationException>(
            () => _repository.StoreElement(new XElement("key"), "key-new"));

        Assert.Same(exception, thrown);
        _scope.Verify(x => x.Complete(), Times.Never);
    }

    [Fact]
    public void StoreElement_WhenElementIsNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _repository.StoreElement(null!, "key-new"));
    }

    [Fact]
    public void StoreElement_WhenFriendlyNameIsNull_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _repository.StoreElement(new XElement("key"), null!));
    }
}
