using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SkyCD.Plugin.Feature.Tags.Models;
using SkyCD.SDK.Database.Catalog;
using SkyCD.SDK.Database.Catalog.Items;
using SkyCD.SDK.Localization;

namespace SkyCD.Plugin.Feature.Tags.Views;

public sealed partial class TagsDialogViewModel : ObservableObject
{
    private readonly TagStore store;
    private readonly ICatalogCollection catalogs;
    private readonly ITranslationService text;
    private readonly CancellationToken cancellationToken;

    internal TagsDialogViewModel(TagStore store, ICatalogCollection catalogs, ITranslationService text, CancellationToken cancellationToken)
    {
        this.store = store;
        this.catalogs = catalogs;
        this.text = text;
        this.cancellationToken = cancellationToken;
        Refresh();
    }

    public ObservableCollection<TagRow> Tags { get; } = [];
    public ObservableCollection<CatalogItem> FilterResults { get; } = [];
    [ObservableProperty] private TagRow? selectedTag;
    [ObservableProperty] private TagRow? mergeTarget;
    [ObservableProperty] private CatalogItem? selectedResult;
    [ObservableProperty] private string newTagName = string.Empty;
    [ObservableProperty] private string renameTo = string.Empty;
    [ObservableProperty] private string statusText = string.Empty;
    [ObservableProperty] private bool dialogAccepted;
    public string Title => text.Get("tags.manage");
    public string TagsLabel => text.Get("tags.tags");
    public string CreateLabel => text.Get("tags.create");
    public string RenameLabel => text.Get("tags.rename");
    public string MergeLabel => text.Get("tags.merge");
    public string DeleteLabel => text.Get("tags.delete");
    public string ShowLabel => text.Get("tags.show");
    public string OpenLabel => text.Get("tags.open");
    public string CloseLabel => text.Get("tags.close");

    partial void OnSelectedTagChanged(TagRow? value)
    {
        RenameTo = value?.Name ?? string.Empty;
        FilterResults.Clear();
        StatusText = string.Empty;
    }

    private void Refresh(string? id = null)
    {
        id ??= SelectedTag?.TagId;
        Tags.Clear();
        var counts = store.CountUsages();
        foreach (var tag in store.Definitions)
            Tags.Add(new TagRow(tag, counts.GetValueOrDefault(tag.Id)));
        SelectedTag = Tags.FirstOrDefault(tag => tag.TagId == id) ?? Tags.FirstOrDefault();
    }

    [RelayCommand]
    private async Task CreateTagAsync()
    {
        await ExecuteAsync(async () =>
        {
            var tag = await store.CreateAsync(NewTagName, cancellationToken);
            NewTagName = string.Empty;
            Refresh(tag.Id);
            StatusText = text.Format("tags.created", tag.Name);
        });
    }

    [RelayCommand]
    private async Task RenameTagAsync()
    {
        if (SelectedTag is { } tag)
            await ExecuteAsync(async () =>
            {
                var name = RenameTo.Trim();
                await store.RenameAsync(tag.TagId, name, cancellationToken);
                Refresh(tag.TagId);
                StatusText = text.Format("tags.renamed", name);
            });
    }

    [RelayCommand]
    private async Task MergeTagsAsync()
    {
        if (SelectedTag is { } source && MergeTarget is { } target && source.TagId != target.TagId)
            await ExecuteAsync(async () =>
            {
                await store.RemoveAsync(source.TagId, target.TagId, cancellationToken);
                MergeTarget = null;
                Refresh(target.TagId);
                StatusText = text.Format("tags.merged", source.Name, target.Name);
            });
    }

    internal Func<TagRow, Task<bool>>? ConfirmDelete { get; set; }

    [RelayCommand]
    private async Task DeleteTagAsync()
    {
        if (SelectedTag is { } tag && ConfirmDelete is not null && await ConfirmDelete(tag))
            await ExecuteAsync(async () =>
            {
                await store.RemoveAsync(tag.TagId, null, cancellationToken);
                Refresh();
                StatusText = text.Format("tags.deleted", tag.Name);
            });
    }

    [RelayCommand]
    private void ShowItems()
    {
        FilterResults.Clear();
        if (SelectedTag is not { } tag) return;
        foreach (var item in store.ItemsWithTag(tag.TagId).OrderBy(item => item.Path, StringComparer.OrdinalIgnoreCase))
            FilterResults.Add(item);
        StatusText = text.Format("tags.matches", FilterResults.Count, tag.Name);
    }

    [RelayCommand]
    private async Task NavigateToSelectedAsync()
    {
        if (SelectedResult is { } result && await catalogs.SelectItemAsync(result.Id, cancellationToken)) DialogAccepted = true;
    }

    [RelayCommand]
    private void Confirm() => DialogAccepted = true;

    private async Task ExecuteAsync(Func<Task> action)
    {
        try { await action(); }
        catch (ArgumentException) { StatusText = text.Get("tags.invalid_name"); }
        catch (InvalidOperationException) { StatusText = text.Get("tags.unavailable"); }
    }
}
