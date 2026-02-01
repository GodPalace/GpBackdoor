using System.Collections.Concurrent;
using System.Net.Sockets;

namespace GpBackdoorShardLib.Network;

public class PacketConnection : IDisposable
{
    public static readonly PacketConnection None = new(new TcpClient());
    
    private readonly ConcurrentDictionary<int, Packet> _packets = new();
    private readonly ConcurrentDictionary<int, TaskCompletionSource<Packet>> _waitingTasks = new();
 
    public TcpClient Client { get; }
    
    public event EventHandler<Packet>? OnPacketReceived;
    public event EventHandler? OnDisconnecting;
    
    public PacketConnection(TcpClient client)
    {
        Client = client;
        Client.NoDelay = true;
    }
    
    public async Task StartListenAsync(CancellationToken token = default)
    {
        if (this == None) return;
        
        try
        {
            while (Client.Connected)
            {
                var packet = await Packet.ReadFromAsync(this, token);
                _packets.TryAdd(packet.Id, packet);
                
                OnPacketReceived?.Invoke(this, packet);
                if (_waitingTasks.TryRemove(packet.Id, out var tcs))
                {
                    tcs.SetResult(packet);
                }
            }
        }
        catch (EndOfStreamException)
        {
        }
        catch (SocketException e) when (e.SocketErrorCode == SocketError.ConnectionReset)
        {
        }
        finally
        {
            foreach (var tcs in _waitingTasks.Values)
            {
                tcs.SetCanceled(token);
            }
            _waitingTasks.Clear();
            
            OnDisconnecting?.Invoke(this, EventArgs.Empty);
            Client.Close();
        }
    }
    
    public void SetTimeout(int timeout)
    {
        Client.ReceiveTimeout = timeout;
        Client.SendTimeout = timeout;
    }

    internal async Task<Packet> WaitForResponseAsync(int id, CancellationToken cancellationToken = default)
    {
        if (_packets.TryRemove(id, out var packet))
        {
            return packet;
        }
        
        var tcs = _waitingTasks.GetOrAdd(id, _ => new TaskCompletionSource<Packet>());
        await using (cancellationToken.Register(() => tcs.SetCanceled(cancellationToken)))
        {
            return await tcs.Task;
        }
    }

    public void Dispose()
    {
        foreach (var tcs in _waitingTasks.Values)
        {
            tcs.SetCanceled();
        }
        _waitingTasks.Clear();
        
        Client.Close();
        GC.SuppressFinalize(this);
    }

    public bool IsConnected()
    {
        return Client.Connected;
    }
}
