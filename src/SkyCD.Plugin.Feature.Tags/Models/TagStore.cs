using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Models;

namespace SkyCD.Plugin.Feature.Tags.Models;

internal sealed class TagStore(ICatalog catalog)
{
    public const string DefinitionsKey = "skycd.tag_definitions";
    public const string AssignmentsKey = "skycd.catalog_tag_ids";
    private const string LegacyAssignmentsKey = "Tags";

    public IReadOnlyList<TagDefinition> Definitions => catalog.Properties.TryGetValue(DefinitionsKey, out var value)
        ? ReadDefinitions(value) : [];

    private static IReadOnlyList<TagDefinition> ReadDefinitions(object? value)
    {
        var json = JsonSerializer.SerializeToElement(value, JsonSerializerOptions.Web);
        return json.ValueKind == JsonValueKind.Array
            ? (json.Deserialize<TagDefinition[]>(JsonSerializerOptions.Web) ?? [])
                .OrderBy(tag => tag.Name, StringComparer.OrdinalIgnoreCase).ToArray()
            : [];
    }

    public static IReadOnlyList<string> Assignments(CatalogItem item)
    {
        if (!item.Properties.TryGetValue(AssignmentsKey, out var value) &&
            !item.Properties.TryGetValue(LegacyAssignmentsKey, out value))
        {
            return [];
        }

        var json = JsonSerializer.SerializeToElement(value);
        return json.ValueKind == JsonValueKind.Array
            ? Normalize(json.EnumerateArray().Where(element => element.ValueKind == JsonValueKind.String)
                .Select(element => element.GetString()!)) : [];
    }

    public IReadOnlyList<CatalogItem> ItemsWithTag(string tagId) => catalog.Items.AsEnumerable()
        .Where(item => Assignments(item).Contains(tagId, StringComparer.Ordinal)).ToArray();

    public IReadOnlyDictionary<string, int> CountUsages()
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var item in catalog.Items.AsEnumerable())
        {
            foreach (var id in Assignments(item)) counts[id] = counts.GetValueOrDefault(id) + 1;
        }
        return counts;
    }

    public async Task<TagDefinition> CreateAsync(string name, CancellationToken cancellationToken)
    {
        var definitions = Definitions;
        var tag = new TagDefinition(Guid.NewGuid().ToString("N"), ValidateName(name, definitions));
        await SaveDefinitionsAsync(definitions.Append(tag), cancellationToken);
        return tag;
    }

    public Task RenameAsync(string tagId, string name, CancellationToken cancellationToken)
    {
        var definitions = Definitions;
        var tag = Find(definitions, tagId);
        var normalized = ValidateName(name, definitions.Where(other => other.Id != tagId));
        return SaveDefinitionsAsync(definitions.Select(other => other.Id == tagId ? tag with { Name = normalized } : other), cancellationToken);
    }

    public async Task RemoveAsync(string tagId, string? targetId, CancellationToken cancellationToken)
    {
        var definitions = Definitions;
        Find(definitions, tagId);
        if (targetId == tagId) return;
        if (targetId is not null) Find(definitions, targetId);
        foreach (var item in ItemsWithTag(tagId))
        {
            var assignments = Assignments(item).Where(id => id != tagId);
            if (targetId is not null) assignments = assignments.Append(targetId);
            await SaveAssignmentsAsync(item, assignments, cancellationToken);
        }
        if (ItemsWithTag(tagId).Count > 0) throw new InvalidOperationException("Tag assignments could not be updated.");
        await SaveDefinitionsAsync(definitions.Where(tag => tag.Id != tagId), cancellationToken);
    }

    public Task SetAssignmentsAsync(CatalogItem item, IEnumerable<string> ids, CancellationToken cancellationToken)
    {
        var desired = Normalize(ids);
        var known = Definitions.Select(tag => tag.Id).ToHashSet(StringComparer.Ordinal);
        if (desired.Any(id => !known.Contains(id) && !Assignments(item).Contains(id))) throw new InvalidOperationException("Unknown tag assignment.");
        return SaveAssignmentsAsync(item, desired, cancellationToken);
    }

    private static Task SaveAssignmentsAsync(CatalogItem item, IEnumerable<string> ids, CancellationToken cancellationToken)
    {
        var normalized = Normalize(ids);
        if (Assignments(item).SequenceEqual(normalized, StringComparer.Ordinal)) return Task.CompletedTask;
        item.Properties[AssignmentsKey] = normalized.ToList();
        return item.SaveAsync(cancellationToken);
    }

    private Task SaveDefinitionsAsync(IEnumerable<TagDefinition> definitions, CancellationToken cancellationToken)
    {
        catalog.Properties[DefinitionsKey] = definitions.Select(tag => new Dictionary<string, object?>
        {
            ["id"] = tag.Id,
            ["name"] = tag.Name
        }).ToList();
        return catalog.SaveAsync(cancellationToken);
    }

    private static TagDefinition Find(IEnumerable<TagDefinition> definitions, string id) =>
        definitions.FirstOrDefault(tag => tag.Id == id) ?? throw new InvalidOperationException("Unknown tag.");

    private static string ValidateName(string name, IEnumerable<TagDefinition> definitions)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0) throw new ArgumentException("A tag name is required.");
        if (definitions.Any(tag => string.Equals(tag.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("A tag with this name already exists.");
        return trimmed;
    }

    private static string[] Normalize(IEnumerable<string> ids) => ids.Where(id => !string.IsNullOrWhiteSpace(id))
        .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
}
