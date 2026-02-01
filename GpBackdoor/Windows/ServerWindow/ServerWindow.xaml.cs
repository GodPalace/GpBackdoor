using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using GpBackdoor.Network;
using GpBackdoor.Windows.ServerWindow.Dialogs;
using HandyControl.Controls;

namespace GpBackdoor.Windows.ServerWindow;

public partial class ServerWindow
{
    private readonly CheckBox _checkBox;

    internal bool Connected
    {
        set
        {
            field = value;

            ConnectServerButton.Visibility = field? Visibility.Collapsed : Visibility.Visible;
            CreateServerButton.Visibility = field? Visibility.Collapsed : Visibility.Visible;
            ChatBox.IsEnabled = field;
        }
    }
    
    public ServerWindow(CheckBox checkBox)
    {
        _checkBox = checkBox;
        InitializeComponent();
    }

    private void ServerWindow_OnClosing(object? sender, CancelEventArgs e)
    {
        Hide();
        _checkBox.IsChecked = false;
        e.Cancel = true;
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        Dialog.Show<SettingControl>("Server");
    }

    private void ConnectServerButton_Click(object sender, RoutedEventArgs e)
    {
        Dialog.Show(new ConnectServerControl(this), "Server");
    }
    
    private void CreateServerButton_Click(object sender, RoutedEventArgs e)
    {
        Dialog.Show(new CreateServerControl(this), "Server");
    }

    private void ChatBox_OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        
        ConnectionMgr.Chat(ChatBox.Text);
        ChatBox.Text = "";
    }
}