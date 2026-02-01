using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace GpBackdoor.Windows;

public partial class TargetInfoWindow
{
    public double Proportion { get; private set; } = 0.5;
    private readonly CheckBox _checkBox;
    private readonly MainWindow _parent;
    
    public TargetInfoWindow(CheckBox checkBox, MainWindow parent)
    {
        _checkBox = checkBox;
        _parent = parent;
        InitializeComponent();
    }
    
    private void TargetInfoWindow_OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!e.HeightChanged) return;
        Proportion = e.NewSize.Height / (_parent.Height - MainWindow.Separator);
        _parent.UpdateServerWindow();
    }

    private void TargetInfoWindow_OnClosing(object? sender, CancelEventArgs e)
    {
        Hide();
        _checkBox.IsChecked = false;
        e.Cancel = true;
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
    }
}