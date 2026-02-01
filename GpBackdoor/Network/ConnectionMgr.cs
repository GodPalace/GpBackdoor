using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using GpBackdoor.UI;
using GpBackdoorShardLib;
using GpBackdoorShardLib.Exceptions;
using GpBackdoorShardLib.Network;
using GpServer;
using HandyControl.Controls;
using Serilog;

namespace GpBackdoor.Network;

public static class ConnectionMgr
{
    private static readonly ObservableCollection<Target> Targets = [];
    private static readonly ObservableCollection<Member> Members = [];
    private static readonly ObservableCollection<string> Messages = [];
    public static readonly ViewModel Model = new();
    
    private static PacketConnection? _connection;
    
    private static int? _id;
    private static short? _permission;
    
    static ConnectionMgr()
    {
        Application.Current.Exit += (_, _) =>
        {
            _connection?.Dispose();
        };
    }
    
    public static async Task ConnectServerAsync(Server server, string username)
    {
        await ConnectServerAsync(IPAddress.Loopback, server.Port, username, server.PasswordHash);
    }

    public static async Task ConnectServerAsync(IPAddress ip, int port, string username, byte[] passwordHash)
    {
        var client = new TcpClient();
        await client.ConnectAsync(ip, port);
        _connection = new PacketConnection(client);
        _ = _connection.StartListenAsync();
        _connection.OnPacketReceived += OnPacketReceived;
        _connection.OnDisconnecting += (_, _) =>
        {
            Targets.Clear();
            Members.Clear();
            Messages.Clear();
            Growl.Info("已断开与服务器的连接", "MainNotify");
            Log.Information("Disconnected from the server.");
        };

        try
        {
            _connection.SetTimeout(5000);

            var response = await Packet.Builder(ServerCmd.C2SConnect)
                .WriteString(username)
                .WriteInt(passwordHash.Length)
                .WriteBytes(passwordHash)
                .Build()
                .SendTo(_connection)
                .WaitForResponseAsync();
            
            Targets.Clear();
            Members.Clear();
            Messages.Clear();
            
            switch (response.Type)
            {
                case ServerCmd.S2CSuccess:
                    _id = response.ReadInt();
                    _permission = response.ReadShort();
                    
                    var memberCount = response.ReadInt();
                    for (var i = 0; i < memberCount; i++)
                    {
                        var member = new Member(
                            response.ReadInt(),
                            response.ReadString(),
                            response.ReadShort(),
                            PacketConnection.None
                            );
                        Members.Add(member);
                    }
                    
                    break;

                case ServerCmd.S2CFail:
                    var reason = response.ReadString();
                    throw new AuthException(reason);

                default:
                    throw new InvalidDataException("Invalid packet type.");
            }

            _connection.SetTimeout(Timeout.Infinite);
            Log.Information("Connected to the server, id: {Id}, permission: {Permission}", _id, _permission);
        }
        catch (Exception)
        {
            if (!_connection.IsConnected()) throw;
            _connection.Dispose();
            throw;
        }
    }

    public static void Chat(string message)
    {
        if (_connection is null) throw new InvalidOperationException("Not connected to the server.");
        
        Packet.Builder(ServerCmd.C2SChat)
            .WriteString(message)
            .Build()
            .SendTo(_connection);
    }

    private static void OnPacketReceived(object? sender, Packet e)
    {
        switch (e.Type)
        {
            case ServerCmd.S2CChat:
                var memberId = e.ReadInt();
                var message = e.ReadString();
                Messages.Add($"{DateTime.Now:HH:mm:ss}\n{Members.First(m => m.Id == memberId).Name}: {message}");
                break;
            
            case ServerCmd.S2CKick:
                Growl.Info($"你已被服务器踢出\n原因: {e.ReadString()}", "MainNotify");
                _connection!.Dispose();
                break;
            
            case ServerCmd.S2CSetPermission:
                var memberId2 = e.ReadInt();
                var permission = e.ReadShort();

                if (memberId2 == _id)
                {
                    Growl.Info($"你的权限已更新为{MemberPermission.GetPermissionString(permission)}", "MainNotify");
                    _permission = permission;
                }
                
                Members.First(m => m.Id == memberId2).Permission = permission;
                break;
        }
    }

    private sealed class PermissionToString : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value switch
            {
                short permission => MemberPermission.GetPermissionString(permission),
                _ => throw new ArgumentOutOfRangeException(nameof(value))
            };
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value;
        }
    }

    public sealed class ViewModel : INotifyPropertyChanged
    {
        public DataGrid TargetDataGrid { get; } = new();
        public DataGrid MemberDataGrid { get; } = new();
        public ListBox MessagesListBox { get; } = new()
        {
            ItemsSource = Messages
        };

        public ViewModel()
        {
            TargetDataGrid.GpBackdoorInit(Targets);
            MemberDataGrid.GpBackdoorInit(Members);
        
            TargetDataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "ID",
                Binding = new Binding("Id")
            });
            TargetDataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "名称",
                Binding = new Binding("Name")
            });
            TargetDataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "地址",
                Binding = new Binding("Address")
            });
        
            MemberDataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "ID",
                Binding = new Binding("Id")
            });
            MemberDataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "名称",
                Binding = new Binding("Name")
            });
            MemberDataGrid.Columns.Add(new DataGridTextColumn
            {
                Header = "权限",
                Binding = new Binding("Permission")
                {
                    Converter = new PermissionToString()
                }
            });
        }
        
        public event PropertyChangedEventHandler? PropertyChanged;
    }
}