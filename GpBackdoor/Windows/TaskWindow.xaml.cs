using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace GpBackdoor.Windows;

public partial class TaskWindow
{
    private readonly CheckBox _checkBox;
    
    public TaskWindow(CheckBox checkBox)
    {
        _checkBox = checkBox;
        InitializeComponent();
    }

    private void TaskWindow_OnClosing(object? sender, CancelEventArgs e)
    {
        Hide();
        _checkBox.IsChecked = false;
        e.Cancel = true;
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
    }
}