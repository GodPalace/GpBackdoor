using System.Security.Cryptography;
using System.Text;
using System.Windows;
using GpBackdoor.Network;
using GpServer;
using HandyControl.Controls;
using Serilog;
using MessageBox = HandyControl.Controls.MessageBox;

namespace GpBackdoor.Windows.ServerWindow.Dialogs;

public partial class CreateServerControl
{
    public int BindPort { get; set; }
    public string Username { get; set; } = "";

    private readonly ServerWindow _parent;

    public CreateServerControl(ServerWindow parent)
    {
        _parent = parent;
        DataContext = this;
        InitializeComponent();
    }

    private void CreateButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (BindPort is <= 0 or > 65535)
            {
                MessageBox.Error("请输入正确的端口号", "错误");
                return;
            }

            if (string.IsNullOrWhiteSpace(PasswordBox.Password))
            {
                MessageBox.Error("请输入密码", "错误");
                return;
            }
            
            if (string.IsNullOrWhiteSpace(Username))
            {
                MessageBox.Error("请输入用户名", "错误");
                return;
            }
            
            var passwordHash = SHA256.HashData(Encoding.UTF8.GetBytes(PasswordBox.Password));
            var server = new Server(BindPort, passwordHash);
            AppDomain.CurrentDomain.ProcessExit += (_, _) => server.Dispose();
            _ = server.StartAsync(async () => await ConnectionMgr.ConnectServerAsync(server, Username));
            
            Dialog.Close("Server");
            _parent.Connected = true;
            MessageBox.Success("创建成功", "成功");
        } catch (Exception ex)
        {
            Log.Error(ex, "Failed to create server.");
            MessageBox.Error("创建服务器失败", "错误");
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Dialog.Close("Server");
    }
}