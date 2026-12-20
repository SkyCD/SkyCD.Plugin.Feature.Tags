using System;
using System.Collections;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SkyCD.Plugin.Feature.Tags.Models;
using SkyCD.Plugin.Feature.Tags.Views;
using SkyCD.SDK.Capabilities.AutoTranslation;
using SkyCD.SDK.Collections;
using SkyCD.SDK.Localization;
using SkyCD.SDK.Models;
using SkyCD.SDK.Services;
using SkyCD.Testing;
using SkyCD.UI.Localization;
using Xunit;

namespace SkyCD.Plugin.Feature.Tags.Tests;

public sealed class TagsWindowTests
{
    [AvaloniaTheory]
    [InlineData("en")]
    [InlineData("lt")]
    public async Task ManagerShowsDefinitionsAndActionsAtMinimumSize(string language)
    {
        var originalCulture = LocalizationService.Current.CurrentCulture;
        LocalizationService.Current.SetCulture(CultureInfo.GetCultureInfo(language));
        using var catalog = new InMemoryCatalogRepository();
        var store = new TagStore(catalog);
        await store.CreateAsync("Favorites", CancellationToken.None);
        await store.CreateAsync("Family photos", CancellationToken.None);
        var model = new TagsDialogViewModel(store, new Catalogs(catalog), new Translations(), CancellationToken.None);
        var window = new TagsWindow { DataContext = model, Width = 500, Height = 440 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, model.Tags.Count);
        Assert.All(window.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("text-action")), button => Assert.True(button.Bounds.Width >= 90));
        var frame = window.CaptureRenderedFrame();
        Assert.NotNull(frame);
        window.Close();
        LocalizationService.Current.SetCulture(originalCulture);
    }

    private sealed class Translations : ITranslationService
    {
        private readonly EmbeddedTranslationCatalog catalog = new(typeof(TagsPlugin).Assembly, "SkyCD.Plugin.Feature.Tags.Translations.");
        public Translations() => LocalizationService.Current.Register("skycd.tags", catalog.GetCatalog);
        public string Get(string key) => LocalizationService.Current.ForNamespace("skycd.tags").Get(key);
        public void RegisterCatalog(EmbeddedTranslationCatalog _) { }
        public IReadOnlyList<ConfiguredAutomaticTranslator> ConfiguredAutomaticTranslators => [];
        public Task<string> DoAutomaticTranslatationAsync(string serviceId, string text, string? langFrom, string langTo, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class Catalogs(ICatalog catalog) : ICatalogCollection
    {
        private IQueryable<ICatalog> Query => new[] { catalog }.AsQueryable();
        public ICatalog Active => catalog;
        public ICatalog CreateTemporary() => throw new NotSupportedException();
        public ICatalog? FindById(string id) => id == catalog.Id ? catalog : null;
        public event EventHandler<ICatalog>? Changed { add { } remove { } }
        public Type ElementType => Query.ElementType;
        public Expression Expression => Query.Expression;
        public IQueryProvider Provider => Query.Provider;
        public IEnumerator<ICatalog> GetEnumerator() => Query.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
