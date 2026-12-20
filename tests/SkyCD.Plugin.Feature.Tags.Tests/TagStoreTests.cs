using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Testing;
using System.Collections.Generic;
using SkyCD.Plugin.Feature.Tags.Models;
using SkyCD.SDK.Models;
using SkyCD.SDK.Properties;
using Xunit;

namespace SkyCD.Plugin.Feature.Tags.Tests;

public sealed class TagStoreTests
{
    [Fact]
    public void ReadLegacyAssignmentsPreservesStableIdsAndIgnoresMetadata()
    {
        var item = new CatalogItem("item", "file", CatalogItemKind.File)
        {
            Properties = new PropertiesCollection
            {
                ["Tags"] = new List<string> { "tag-b", "tag-a", "tag-b" },
                [KnownPropertyKeys.Tags] = "metadata, tags"
            }
        };
        Assert.Equal(new[] { "tag-a", "tag-b" }, TagStore.Assignments(item));
    }

    [Fact]
    public void ExplicitEmptyAssignmentsDoNotRestoreOldTagIds()
    {
        var item = new CatalogItem("item", "file", CatalogItemKind.File)
        {
            Properties = new PropertiesCollection
            {
                ["Tags"] = new List<string> { "legacy" },
                [TagStore.AssignmentsKey] = new List<string>()
            }
        };
        Assert.Empty(TagStore.Assignments(item));
    }

    [Fact]
    public void MetadataTagsAreNotCatalogAssignments()
    {
        var item = new CatalogItem("item", "file", CatalogItemKind.File)
        {
            Properties = new PropertiesCollection { [KnownPropertyKeys.Tags] = "metadata, tags" }
        };
        Assert.Empty(TagStore.Assignments(item));
    }
    [Fact]
    public async Task RenameMergeDeleteAndAssignmentsUseStableIds()
    {
        var first = BoundItem("first");
        var second = BoundItem("second");
        using var catalog = new InMemoryCatalogRepository([first, second]);
        var store = new TagStore(catalog);
        var a = await store.CreateAsync("Favorite", CancellationToken.None);
        var b = await store.CreateAsync("Photos", CancellationToken.None);
        await store.SetAssignmentsAsync(first, [a.Id, b.Id], CancellationToken.None);
        await store.SetAssignmentsAsync(second, [a.Id], CancellationToken.None);
        await store.RenameAsync(a.Id, "Updated", CancellationToken.None);
        Assert.Equal("Updated", store.Definitions.Single(tag => tag.Id == a.Id).Name);
        Assert.Equal(2, store.ItemsWithTag(a.Id).Count);
        await store.RemoveAsync(a.Id, b.Id, CancellationToken.None);
        Assert.Equal([b.Id], TagStore.Assignments(first));
        Assert.Equal([b.Id], TagStore.Assignments(second));
        Assert.Equal(b.Id, Assert.Single(store.Definitions).Id);
        await store.RemoveAsync(b.Id, null, CancellationToken.None);
        Assert.Empty(TagStore.Assignments(first));
        Assert.Empty(TagStore.Assignments(second));
        Assert.Empty(store.Definitions);
        Assert.Equal("unrelated", first.Properties["custom"]);
    }

    [Fact]
    public async Task NamesAndAssignmentsAreValidated()
    {
        var item = BoundItem("item");
        using var catalog = new InMemoryCatalogRepository([item]);
        var store = new TagStore(catalog);
        await store.CreateAsync("Favorite", CancellationToken.None);
        await Assert.ThrowsAsync<ArgumentException>(() => store.CreateAsync(" favorite ", CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => store.CreateAsync("", CancellationToken.None));
        await Assert.ThrowsAsync<InvalidOperationException>(() => store.SetAssignmentsAsync(item, ["missing"], CancellationToken.None));
        Assert.Empty(TagStore.Assignments(item));
    }

    private static CatalogItem BoundItem(string id)
    {
        var item = new CatalogItem(id, id, CatalogItemKind.File)
        {
            Properties = new PropertiesCollection { ["custom"] = "unrelated" }
        };
        typeof(CatalogItem).GetMethod("BindSave", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(item,
            [new Func<CatalogItem, CancellationToken, Task>((_, _) => Task.CompletedTask)]);
        return item;
    }
}
