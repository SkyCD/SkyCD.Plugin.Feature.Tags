using System.Collections.Generic;
using System.Linq;
using SkyCD.Plugin.Feature.Tags.Models;

namespace SkyCD.Plugin.Feature.Tags.Views;

public sealed class TagSelectionViewModel(IReadOnlyList<TagRow> rows)
{
    public IReadOnlyList<TagRow> Rows { get; } = rows;
    public IReadOnlyList<string> SelectedIds => Rows.Where(row => row.IsAssigned).Select(row => row.TagId).ToArray();
}
