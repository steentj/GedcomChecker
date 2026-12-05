using Avalonia.Controls;
using Avalonia.Interactivity;
using GedcomChecker.Presentation.ViewModels;

namespace GedcomChecker.Presentation.Views;

public sealed partial class CompletenessView : UserControl
{
    public CompletenessView() => InitializeComponent();

    private void ClearPersonSearch(object? sender, RoutedEventArgs e)
    {
        if (DataContext is WorkspaceViewModel workspace)
            workspace.Search = "";
        PersonSearch.Focus();
    }
}
