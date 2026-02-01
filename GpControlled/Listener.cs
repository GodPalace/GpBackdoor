using System.Net;
using System.Net.Sockets;
using GpBackdoorShardLib;
using GpBackdoorShardLib.Network;
using Serilog;

namespace GpControlled;

public class Listener(int port)
{
    private readonly TcpListener _listener = new(IPAddress.Any, port);
    private readonly CommandHandler _handler = new();

    public async Task StartAsync(CancellationToken token = default)
    {
        try
        {
            _listener.Start();
            Log.Debug("Started listening port {Port}...", port);

            while (!token.IsCancellationRequested)
            {
                using var client = await _listener.AcceptTcpClientAsync(token);
                client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
                
                var connection = new PacketConnection(client);
                _ = connection.StartListenAsync(token);
                connection.OnPacketReceived += (_, packet) => _handler.HandleCommand(connection, packet);
            }
            
            _listener.Stop();
        }
        catch (Exception e)
        {
            Log.Error(e, "Error occurred.");
        }
    }
}