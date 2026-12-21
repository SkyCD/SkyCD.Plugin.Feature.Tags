using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using SkyCD.SDK.UI.Catalog.Columns;
using SkyCD.SDK.UI.Catalog.Columns.Exceptions;
using SkyCD.SDK.Database.Catalog.Items;

namespace SkyCD.Plugin.Feature.Tags.Models;

internal sealed class TagsColumn(string title, Func<IReadOnlyList<TagDefinition>> definitions) : IDetailsColumn
{
    public string Key => "catalog-tags";
    public string Title => title;
    public int Order => 60;
    public IReadOnlyCollection<CatalogComparisonMethod> SupportedExpressions => [CatalogComparisonMethod.Contains, CatalogComparisonMethod.Equals, CatalogComparisonMethod.NotEquals, CatalogComparisonMethod.IsMissing, CatalogComparisonMethod.IsPresent];
    public string? GetValue(CatalogItem item) => string.Join(", ", Names(item, definitions()));
    private static string[] Names(CatalogItem item, IReadOnlyList<TagDefinition> definitions)
    {
        var ids = TagStore.Assignments(item);
        return definitions.Where(tag => ids.Contains(tag.Id)).Select(tag => tag.Name).ToArray();
    }
    public Expression<Func<CatalogItem, bool>> BuildFilter(CatalogComparisonMethod comparisonMethod, string searchTerm)
    {
        var tags = definitions();
        return comparisonMethod switch
        {
            CatalogComparisonMethod.Contains => item => Names(item, tags).Any(name => name.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)),
            CatalogComparisonMethod.Equals => item => Names(item, tags).Any(name => name.Equals(searchTerm, StringComparison.OrdinalIgnoreCase)),
            CatalogComparisonMethod.NotEquals => item => !Names(item, tags).Any(name => name.Equals(searchTerm, StringComparison.OrdinalIgnoreCase)),
            CatalogComparisonMethod.IsMissing => item => TagStore.Assignments(item).Count == 0,
            CatalogComparisonMethod.IsPresent => item => TagStore.Assignments(item).Count > 0,
            _ => throw new UnsupportedCatalogComparisonException(comparisonMethod)
        };
    }
}
