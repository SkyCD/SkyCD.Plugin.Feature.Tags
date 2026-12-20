using Avalonia.Controls;
using Avalonia.Interactivity;

namespace SkyCD.Plugin.Feature.Tags.Views;

public partial class SelectionWindow : Window
{
    public SelectionWindow() => InitializeComponent();
    private void Accept(object? sender, RoutedEventArgs e) => Close(true);
    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);
}
