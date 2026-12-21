using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using SkyCD.Plugin.Feature.Tags.Models;
using SkyCD.Plugin.Feature.Tags.Views;
using SkyCD.SDK.UI.Catalog.Columns;
using SkyCD.SDK.UI.Catalog.PropertiesTabs;
using SkyCD.SDK.UI.Menu;
using SkyCD.SDK.UI.Modal;
using SkyCD.SDK.UI.Toolbars;
using SkyCD.SDK.Database.Catalog;
using SkyCD.SDK.Localization;
using SkyCD.SDK.Database.Catalog.Items;
using SkyCD.SDK.FileFormats;

namespace SkyCD.Plugin.Feature.Tags;

public sealed class TagsPlugin : IMenuPluginCapability, IModalPluginCapability, IDetailsColumnsCapability, IPropertiesTabsCapability, IToolbarCapability
{
    private readonly ICatalogCollection catalogs;
    private readonly ITranslationService text;
    private readonly IFileFormatService? fileFormats;
    private const string Manage = "skycd.tags.manage";
    private const string Assign = "skycd.tags.assign";
    private const string Unassign = "skycd.tags.unassign";

    public TagsPlugin(ICatalogCollection catalogs, ITranslationService text, IFileFormatService? fileFormats = null)
    {
        this.catalogs = catalogs;
        this.text = text;
        this.fileFormats = fileFormats;
        text.RegisterCatalog(new EmbeddedTranslationCatalog(typeof(TagsPlugin).Assembly, "SkyCD.Plugin.Feature.Tags.Translations."));
    }

    public ModalDescriptor Modal => new(Manage, text.Get("tags.manage"), 560, 480);
    public IReadOnlyCollection<IPositionedMenuItem> MenuContributions => [CreateItem(Manage, text.Get("tags.manage"), "Tools", needsWritable: true)];
    public IReadOnlyCollection<IPositionedMenuItem> ContextMenuContributions =>
    [
        new PluginMenuItem("skycd.tags.menu", text.Get("tags.tags"))
        {
            Submenus = [CreateItem(Assign, text.Get("tags.assign"), needsWritable: true, needsSelection: true),
                CreateItem(Unassign, text.Get("tags.unassign"), needsWritable: true, needsSelection: true),
                CreateItem(Manage, text.Get("tags.manage"), needsWritable: true)]
        }
    ];

    private PluginMenuItem CreateItem(string id, string title, string location = "", bool needsWritable = false, bool needsSelection = false) =>
        new(id, title, location)
        {
            Enabled = (_, selection) => Task.FromResult((!needsWritable || fileFormats?.DefaultWritingFormatId is not null) && (!needsSelection || selection.Count > 0)),
            Run = (active, selection, token) => ExecuteAsync(id, active, selection, token)
        };

    public IReadOnlyList<IToolbar> Toolbars =>
        [new PluginToolbar("skycd.tags", text.Get("tags.tags"), 60,
            [CreateItem(Manage, text.Get("tags.manage"), needsWritable: true) with { Icon = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 16 16\"><path fill=\"#5487ac\" fill-rule=\"evenodd\" d=\"M0.5,1.5 L8.5,1.5 L15.5,8.5 L8.5,15.5 L0.5,15.5 Z M2.5,3.5 L4.5,3.5 L4.5,5.5 L2.5,5.5 Z\"/></svg>"u8.ToArray() }])];
    public IReadOnlyList<IDetailsColumn> DetailsColumns => [new TagsColumn(text.Get("tags.tags"), ReadDefinitions)];
    public IReadOnlyList<ICatalogItemPropertiesTab> GetEntryDetailsTabs(CatalogItem entry) =>
        ReadDefinitions().Count == 0 ? [] : [new TagsPropertiesTab(text.Get("tags.tags"), entry, () => catalogs.Active)];

    private IReadOnlyList<TagDefinition> ReadDefinitions()
    {
        using var catalog = catalogs.Active;
        return new TagStore(catalog).Definitions;
    }

    private static Window? Owner => (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

    public Task<ModalOpenResult> OpenModalAsync(ModalOpenRequest request, CancellationToken cancellationToken = default) =>
        Dispatcher.UIThread.InvokeAsync(async () =>
        {
            if (Owner is not { } owner) return new ModalOpenResult { Success = false, Error = text.Get("tags.unavailable") };
            using var catalog = catalogs.Active;
            var model = new TagsDialogViewModel(new TagStore(catalog), catalogs, text, cancellationToken);
            var window = new TagsWindow { DataContext = model };
            model.ConfirmDelete = tag => new ConfirmWindow
            {
                DataContext = new ConfirmWindowModel(text.Get("tags.delete"), tag.UsageCount > 0 ? text.Format("tags.delete_in_use_confirm", tag.Name, tag.UsageCount) : text.Format("tags.delete_confirm", tag.Name), text.Get("tags.cancel"), text.Get("tags.ok"))
            }.ShowDialog<bool>(window);
            model.PropertyChanged += (_, args) => { if (args.PropertyName == nameof(model.DialogAccepted) && model.DialogAccepted) window.Close(); };
            using var cancellation = cancellationToken.Register(() => Dispatcher.UIThread.Post(window.Close));
            await window.ShowDialog(owner);
            return new ModalOpenResult { Success = true };
        });

    private async Task ExecuteAsync(string commandId, ICatalog activeCatalog, IReadOnlyCollection<CatalogItem> selectedItems, CancellationToken cancellationToken)
    {
        if (commandId == Manage)
        {
            await OpenModalAsync(new ModalOpenRequest { ModalId = Manage }, cancellationToken);
            return;
        }
        if (commandId != Assign && commandId != Unassign) return;
        await Dispatcher.UIThread.InvokeAsync(async () =>
        {
            if (Owner is not { } owner) return;
            var catalog = activeCatalog;
            var store = new TagStore(catalog);
            var model = new TagSelectionViewModel(store.Definitions.Select(tag => new TagRow(tag)).ToArray());
            var window = new SelectionWindow
            {
                DataContext = new SelectionWindowModel(text.Get(commandId == Assign ? "tags.assign" : "tags.unassign"), text.Get("tags.cancel"), text.Get("tags.ok"), model)
            };
            using var cancellation = cancellationToken.Register(() => Dispatcher.UIThread.Post(window.Close));
            if (!await window.ShowDialog<bool>(owner)) return;
            foreach (var selection in selectedItems)
            {
                var item = catalog.Items.FindById(selection.Id);
                if (item is null) continue;
                var previous = TagStore.Assignments(item);
                var next = commandId == Assign ? previous.Concat(model.SelectedIds) : previous.Except(model.SelectedIds);
                await store.SetAssignmentsAsync(item, next, cancellationToken);
            }
        });
    }
}
