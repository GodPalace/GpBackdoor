using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using GpBackdoor.Network;
using GpBackdoorShardLib.Exceptions;
using HandyControl.Controls;
using Serilog;
using MessageBox = HandyControl.Controls.MessageBox;

namespace GpBackdoor.Windows.ServerWindow.Dialogs;

public partial class ConnectServerControl
{
    public string Ip { get; set; } = "";
    public int Port { get; set; }
    public string Username { get; set; } = "";
    
    private readonly ServerWindow _parent;

    public ConnectServerControl(ServerWindow parent)
    {
        _parent = parent;
        DataContext = this;
        InitializeComponent();
    }

    private async void ConnectButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(Ip))
            {
                MessageBox.Error("请输入服务器IP", "错误");
                return;
            }
            
            if (Port is <= 0 or > 65535)
            {
                MessageBox.Error("请输入正确的端口号", "错误");
                return;
            }
            
            if (string.IsNullOrWhiteSpace(Username))
            {
                MessageBox.Error("请输入用户名", "错误");
                return;
            }
            
            if (string.IsNullOrWhiteSpace(PasswordBox.Password))
            {
                MessageBox.Error("请输入密码", "错误");
                return;
            }

            var passwordHash = SHA256.HashData(Encoding.UTF8.GetBytes(PasswordBox.Password));
            await ConnectionMgr.ConnectServerAsync(IPAddress.Parse(Ip), Port, Username, passwordHash);
            
            Dialog.Close("Server");
            _parent.Connected = true;
            MessageBox.Success("连接成功", "成功");
        }
        catch (InvalidDataException)
        {
            MessageBox.Error("服务器数据包异常", "错误");
        }
        catch (AuthException ex)
        {
            MessageBox.Error($"用户名或密码错误: {ex.Message}", "错误");
        }
        catch (RepeatException)
        {
            MessageBox.Warning("重复连接", "警告");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to connect to the server.");
            MessageBox.Error("连接服务器失败", "错误");
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Dialog.Close("Server");
    }
}