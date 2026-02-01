using System.Net;
using System.Net.Sockets;
using GpBackdoorShardLib;
using GpBackdoorShardLib.Network;
using Serilog;

namespace GpServer;

public class TargetMgr(Server server)
{
    private static IdPool IdPool { get; } = new(0, int.MaxValue);
    
    internal Dictionary<int, Target> Targets { get; } = [];
    
    public void ConnectTarget(IPAddress address)
    {
        var client = new TcpClient();
        client.Connect(address, BindingPorts.GpControlled.MainListener);
        
        var connection = new PacketConnection(client);
        _ = connection.StartListenAsync();
        var target = new Target(IdPool.Acquire(), GetTargetName(client), address, connection);
        Targets.Add(target.Id, target);
        
        connection.OnPacketReceived += (_, packet) =>
        {
            var memberId = packet.ReadInt();
            var operation = packet.ReadPacket();
                
            Packet.Builder(ServerCmd.S2CPacket)
                .WriteInt(target.Id)
                .WritePacket(operation)
                .Build()
                .SendTo(server.Ids[memberId].Connection);
        };

        connection.OnDisconnecting += (_, _) =>
        {
            IdPool.Release(target.Id);
            Targets.Remove(target.Id);
            
            foreach (var member in server.Members.Values) {
                Packet.Builder(ServerCmd.S2CTargetDisconnect)
                    .WriteInt(target.Id)
                    .Build()
                    .SendTo(member.Connection);
            }

            Log.Information("Target {TargetId}:{TargetAddress} disconnected.", target.Id, target.Address);
        };
        
        var addressBytes = address.GetAddressBytes();
        foreach (var member in server.Members.Values)
        {
            Packet.Builder(ServerCmd.S2CTargetConnect)
                .WriteInt(target.Id)
                .WriteString(target.Name)
                .WriteInt(addressBytes.Length)
                .WriteBytes(addressBytes)
                .Build()
                .SendTo(member.Connection);
        }
        
        Log.Information("Target {TargetAddress} connected.", address);
    }
    
    public void DisconnectTarget(int targetId)
    {
        if (!Targets.Remove(targetId, out var target)) return;
        target.Connection.Dispose();
        
        foreach (var member in server.Members.Values)
        {
            Packet.Builder(ServerCmd.S2CTargetDisconnect)
                .WriteInt(target.Id)
                .Build()
                .SendTo(member.Connection);
        }
        
        Log.Information("Target {TargetId}:{TargetAddress} disconnected.", target.Id, target.Address);
    }
    
    public void ScanTargets()
    {
    }
    
    private static string GetTargetName(TcpClient client)
    {
        try
        {
            if (client.Client.RemoteEndPoint is not IPEndPoint remoteEndPoint) return "";

            var hostEntry = Dns.GetHostEntry(remoteEndPoint.Address);
            return hostEntry.HostName;
        }
        catch (Exception e)
        {
            Log.Error(e, "Error occurred.");
            return client.Client.RemoteEndPoint?.ToString() ?? "";
        }
    }
}