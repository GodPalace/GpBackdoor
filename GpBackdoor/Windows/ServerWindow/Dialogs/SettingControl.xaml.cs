using System.Windows;
using HandyControl.Controls;

namespace GpBackdoor.Windows.ServerWindow.Dialogs;

public partial class SettingControl
{
    public SettingControl()
    {
        InitializeComponent();
    }
    
    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Dialog.Close("Server");
    }
}