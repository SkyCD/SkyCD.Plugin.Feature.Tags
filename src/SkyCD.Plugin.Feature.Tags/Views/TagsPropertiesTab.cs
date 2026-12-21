using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.Plugin.Feature.Tags.Models;
using SkyCD.SDK.UI.Catalog.PropertiesTabs;
using SkyCD.SDK.Database.Catalog;
using SkyCD.SDK.Database.Catalog.Items;

namespace SkyCD.Plugin.Feature.Tags.Views;

internal sealed class TagsPropertiesTab(string title, CatalogItem entry, Func<ICatalog> openCatalog) : ICatalogItemPropertiesTab
{
    public string Key => "skycd.tags";
    public string Title => title;
    public ICatalogItemPropertiesTabInstance CreateTab() => new Instance(entry, openCatalog());

    private sealed class Instance : ICatalogItemPropertiesTabInstance
    {
        private readonly CatalogItem item;
        private readonly TagStore store;
        private readonly ICatalog catalog;
        private readonly TagSelectionViewModel model;
        private string[] baseline;
        public Instance(CatalogItem item, ICatalog catalog)
        {
            this.item = item;
            this.catalog = catalog;
            store = new TagStore(catalog);
            baseline = TagStore.Assignments(item).ToArray();
            model = new TagSelectionViewModel(store.Definitions.Select(tag => new TagRow(tag, assigned: baseline.Contains(tag.Id))).ToArray());
            Content = new TagSelectionView { DataContext = model };
        }
        public object Content { get; }
        private string[] SelectedIds => model.SelectedIds.Concat(baseline.Where(id => !model.Rows.Any(row => row.TagId == id))).Order(StringComparer.Ordinal).ToArray();
        public bool IsChanged => !baseline.Order(StringComparer.Ordinal).SequenceEqual(SelectedIds);
        public async Task CommitAsync(CancellationToken cancellationToken)
        {
            await store.SetAssignmentsAsync(item, SelectedIds, cancellationToken);
            baseline = SelectedIds;
        }
        public void Dispose() => catalog.Dispose();
    }
}
