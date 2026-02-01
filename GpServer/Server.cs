using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using GpBackdoorShardLib;
using GpBackdoorShardLib.Network;
using Serilog;

namespace GpServer;

public class Server : IDisposable
{
    private static IdPool IdPool { get; } = new(0, int.MaxValue);
    
    internal readonly ConcurrentDictionary<EndPoint, Member> Members = [];
    internal readonly ConcurrentDictionary<int, Member> Ids = [];
    
    public readonly int Port;
    public readonly byte[] PasswordHash;
    
    private readonly TargetMgr _targetMgr;
    private readonly TcpListener _listener;
    
    private bool _disposed;
    
    public Server(int port, byte[] passwordHash)
    {
        Port = port;
        PasswordHash = passwordHash;
        
        _targetMgr = new TargetMgr(this);
        _listener = new TcpListener(IPAddress.Any, port);

        AppDomain.CurrentDomain.ProcessExit += (_, _) => Dispose();
    }
    
    public async Task StartAsync()
    {
        await StartAsync(() => Task.CompletedTask);
    }
    
    public async Task StartAsync(Func<Task> runAfterStart)
    {
        try
        {
            _listener.Start();
            Log.Debug("Started listening port {Port}...", Port);
            await runAfterStart();

            while (true)
            {
                var client = await _listener.AcceptTcpClientAsync();
                client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
                
                var connection = new PacketConnection(client);
                _ = connection.StartListenAsync();
                connection.SetTimeout(5000);
                connection.OnPacketReceived += HandlePacket;
                connection.OnDisconnecting += (_, _) =>
                {
                    if (connection.Client.Client.RemoteEndPoint is null) return;
                    Members.TryRemove(connection.Client.Client.RemoteEndPoint, out var member);

                    if (member is null) return;
                    Ids.TryRemove(member.Id, out _);
                    IdPool.Release(member.Id);

                    Packet.Builder(ServerCmd.S2CMemberLeave)
                        .WriteInt(member.Id)
                        .Build()
                        .SendTo(Members.Values.Select(m => m.Connection));
                    
                    Log.Information("{Permission} {Name}({Id}) disconnected.", MemberPermission.GetPermissionString(member.Permission), member.Name, member.Id);
                };
            }
        }
        catch (Exception e)
        {
            Log.Error(e, "Error occurred.");
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        
        _listener.Stop();
        _disposed = true;
        GC.SuppressFinalize(this);
    }

    private void HandlePacket(object? sender, Packet request)
    {
        var connection = (PacketConnection) sender!;
        var remote = connection.Client.Client.RemoteEndPoint;
        
        switch (request.Type)
        {
            case ServerCmd.C2SConnect:
            {
                var name = request.ReadString();
                var passwordHashLength = request.ReadInt();
                var cPasswordHash = request.ReadBytes(passwordHashLength);

                var accept = cPasswordHash.SequenceEqual(PasswordHash);
                var repeat = Members.Any(member => member.Value.Name == name);

                var success = false;
                var id = 0;
                var permission = MemberPermission.Member;
                if (accept && !repeat && remote is not null && !Members.ContainsKey(remote))
                {
                    id = IdPool.Acquire();
                    
                    Packet.Builder(ServerCmd.S2CMemberJoin)
                        .WriteInt(id)
                        .WriteString(name)
                        .WriteShort(permission)
                        .Build()
                        .SendTo(Members.Values.Select(m => m.Connection));
                    
                    Members[remote] = new Member(id, name, permission, connection);
                    Ids[id] = Members[remote];
                    
                    connection.SetTimeout(Timeout.Infinite);
                    success = true;
                    
                    Log.Information("{Permission} {Name}({Id}) connected.", MemberPermission.GetPermissionString(permission), name, id);
                }

                if (success)
                {
                    request.ResponseBuilder(ServerCmd.S2CSuccess)
                        .WriteInt(id)
                        .WriteShort(permission)
                        .Function(packetBuilder =>
                        {
                            packetBuilder.WriteInt(Members.Count);
                            
                            foreach (var (_, (_, member)) in Members.Index()) 
                            {
                                packetBuilder.WriteInt(member.Id)
                                    .WriteString(member.Name)
                                    .WriteShort(member.Permission);
                            }
                        })
                        .Build()
                        .SendTo(connection);
                }
                else
                {
                    request.ResponseBuilder(ServerCmd.S2CFail)
                        .WriteString(accept? "Member already exists." : "Password mismatch.")
                        .Build()
                        .SendTo(connection);
                }
                
                if (!success) connection.Dispose();
                break;
            }

            case ServerCmd.C2SListMembers:
            {
                if (!VerifyPermission(remote, MemberPermission.Visitor))
                {
                    request.ResponseBuilder(ServerCmd.S2CFail)
                        .WriteString("Permission denied.")
                        .Build()
                        .SendTo(connection);
                    break;
                }

                var builder = Packet.Builder(ServerCmd.S2CListMembers)
                    .WriteInt(Members.Count);
                
                foreach (var member in Members.Values)
                {
                    builder.WriteString(member.Name);
                    builder.WriteShort(member.Permission);
                }
                
                builder.Build().SendTo(connection);
                break;
            }

            case ServerCmd.C2SChat:
            {
                if (!VerifyPermission(remote, MemberPermission.Visitor))
                {
                    request.ResponseBuilder(ServerCmd.S2CFail)
                        .WriteString("Permission denied.")
                        .Build()
                        .SendTo(connection);
                    break;
                }

                if (remote is not null && Members.TryGetValue(remote, out var member))
                {
                    Packet.Builder(ServerCmd.S2CChat)
                        .WriteInt(member.Id)
                        .WriteString(request.ReadString())
                        .Build()
                        .SendTo(Members.Values.Select(m => m.Connection));
                }
                
                break;
            }

            case ServerCmd.C2SKick:
            {
                if (!VerifyPermission(remote, MemberPermission.Admin))
                {
                    request.ResponseBuilder(ServerCmd.S2CFail)
                        .WriteString("Permission denied.")
                        .Build()
                        .SendTo(connection);
                    break;
                }
                
                var memberId = request.ReadInt();
                var reason = request.ReadString();

                if (Ids.TryGetValue(memberId, out var member))
                {
                    Kick(member, reason);
                    request.ResponseBuilder(ServerCmd.S2CSuccess)
                        .Build()
                        .SendTo(connection);
                }
                else
                {
                    request.ResponseBuilder(ServerCmd.S2CFail)
                        .WriteString("Member not found.")
                        .Build()
                        .SendTo(connection);
                }

                member?.Connection.Dispose();
                break;
            }

            case ServerCmd.C2SSetPermission:
            {
                if (!VerifyPermission(remote, MemberPermission.Admin))
                {
                    request.ResponseBuilder(ServerCmd.S2CFail)
                        .WriteString("Permission denied.")
                        .Build()
                        .SendTo(connection);
                    break;
                }
                
                var memberId = request.ReadInt();
                var permission = request.ReadShort();

                if (Ids.TryGetValue(memberId, out var member))
                {
                    SetPermission(member, permission);
                    request.ResponseBuilder(ServerCmd.S2CSuccess)
                        .Build()
                        .SendTo(connection);
                }
                else
                {
                    request.ResponseBuilder(ServerCmd.S2CFail)
                        .WriteString("Member not found.")
                        .Build()
                        .SendTo(connection);
                }
                
                break;
            }

            case ServerCmd.C2SListTargets:
            {
                if (!VerifyPermission(remote, MemberPermission.Member))
                {
                    request.ResponseBuilder(ServerCmd.S2CFail)
                        .WriteString("Permission denied.")
                        .Build()
                        .SendTo(connection);
                    break;
                }
                
                var builder = request.ResponseBuilder(ServerCmd.S2CListTargets)
                    .WriteInt(_targetMgr.Targets.Count);
                
                foreach (var (i, target) in _targetMgr.Targets)
                {
                    builder.WriteInt(i);
                    builder.WriteString(target.Name);
                    
                    var addressBytes = target.Address.GetAddressBytes();
                    builder.WriteInt(addressBytes.Length);
                    builder.WriteBytes(addressBytes);
                }
                
                builder.Build().SendTo(connection);
                break;
            }

            case ServerCmd.C2SScanTargets:
            {
                if (!VerifyPermission(remote, MemberPermission.Member))
                {
                    request.ResponseBuilder(ServerCmd.S2CFail)
                        .WriteString("Permission denied.")
                        .Build()
                        .SendTo(connection);
                    break;
                }
                
                _targetMgr.ScanTargets();
                break;
            }

            case ServerCmd.C2SConnectTarget:
            {
                if (!VerifyPermission(remote, MemberPermission.Member))
                {
                    request.ResponseBuilder(ServerCmd.S2CFail)
                        .WriteString("Permission denied.")
                        .Build()
                        .SendTo(connection);
                    break;
                }
                
                var addressLength = request.ReadInt();
                var addressBytes = request.ReadBytes(addressLength);
                
                _targetMgr.ConnectTarget(IPAddress.Parse(addressBytes));
                break;
            }

            case ServerCmd.C2SDisconnectTarget:
            {
                if (!VerifyPermission(remote, MemberPermission.Member))
                {
                    request.ResponseBuilder(ServerCmd.S2CFail)
                        .WriteString("Permission denied.")
                        .Build()
                        .SendTo(connection);
                    break;
                }
                
                var targetId = request.ReadInt();
                _targetMgr.DisconnectTarget(targetId);
                
                break;
            }

            case ServerCmd.C2SPacket:
            {
                if (!VerifyPermission(remote, MemberPermission.Member))
                {
                    request.ResponseBuilder(ServerCmd.S2CFail)
                        .WriteString("Permission denied.")
                        .Build()
                        .SendTo(connection);
                    break;
                }
                
                var targetId = request.ReadInt();
                var operation = request.ReadPacket();
                
                Packet.Builder(ServerCmd.S2COperatePacket)
                    .WriteInt(Members[remote!].Id)
                    .WritePacket(operation)
                    .Build()
                    .SendTo(_targetMgr.Targets[targetId].Connection);
                
                break;
            }
        }
    }

    internal void Kick(Member member, string reason)
    {
        Packet.Builder(ServerCmd.S2CKick)
            .WriteString(reason)
            .Build()
            .SendTo(member.Connection);
        Members.TryRemove(member.Connection.Client.Client.RemoteEndPoint!, out _);
    }
    
    internal void SetPermission(Member member, short permission)
    {
        member.Permission = permission;
        Packet.Builder(ServerCmd.S2CSetPermission)
            .WriteInt(member.Id)
            .WriteShort(permission)
            .Build()
            .SendTo(Members.Values.Select(m => m.Connection));
    }

    private bool VerifyAuthed(EndPoint? remote)
    {
        return remote is not null && Members.ContainsKey(remote);
    }
    
    private bool VerifyPermission(EndPoint? remote, short permission)
    {
        return VerifyAuthed(remote) && Members[remote!].Permission >= permission;
    }
}