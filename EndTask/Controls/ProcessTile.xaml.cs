using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using EndTask.ViewModels;

namespace EndTask.Controls;

/// <summary>
/// Interaction logic for the individual process tile.
/// Handles mouse-enter / mouse-leave to update <see cref="ProcessViewModel.IsHovered"/>
/// and applies the hover visual state to the tile border.
/// </summary>
public partial class ProcessTile : UserControl
{
    private static readonly SolidColorBrush HoverBorderBrush =
        new(Color.FromRgb(0, 120, 212));   // accent blue

    private static readonly SolidColorBrush HoverBackgroundBrush =
        new(Color.FromRgb(46, 46, 46));

    private static readonly SolidColorBrush DefaultBorderBrush =
        new(Color.FromRgb(54, 54, 54));

    private static readonly SolidColorBrush DefaultBackgroundBrush =
        new(Color.FromRgb(37, 37, 37));

    static ProcessTile()
    {
        HoverBorderBrush.Freeze();
        HoverBackgroundBrush.Freeze();
        DefaultBorderBrush.Freeze();
        DefaultBackgroundBrush.Freeze();
    }

    public ProcessTile()
    {
        InitializeComponent();
    }

    private ProcessViewModel? Vm => DataContext as ProcessViewModel;

    private void UserControl_MouseEnter(object sender, MouseEventArgs e)
    {
        if (Vm is { } vm) vm.IsHovered = true;
        TileBorder.BorderBrush = HoverBorderBrush;
        TileBorder.Background  = HoverBackgroundBrush;
    }

    private void UserControl_MouseLeave(object sender, MouseEventArgs e)
    {
        if (Vm is { } vm) vm.IsHovered = false;
        TileBorder.BorderBrush = DefaultBorderBrush;
        TileBorder.Background  = DefaultBackgroundBrush;
    }
}
