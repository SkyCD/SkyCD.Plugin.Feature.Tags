using CommunityToolkit.Mvvm.ComponentModel;

namespace SkyCD.Plugin.Feature.Tags.Models;

public sealed partial class TagRow(TagDefinition tag, int usageCount = 0, bool assigned = false) : ObservableObject
{
    public string TagId => tag.Id;
    public string Name => tag.Name;
    public int UsageCount => usageCount;

    [ObservableProperty]
    private bool isAssigned = assigned;
}
