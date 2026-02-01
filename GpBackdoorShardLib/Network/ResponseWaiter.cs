namespace GpBackdoorShardLib.Network;

public class ResponseWaiter
{
    private readonly PacketConnection _connection;
    private readonly int _id;
    
    internal ResponseWaiter(PacketConnection connection, int id)
    {
        _connection = connection;
        _id = id;
    }
    
    public Packet WaitForResponse()
    {
        return WaitForResponseAsync().GetAwaiter().GetResult();
    }
    
    public async Task<Packet> WaitForResponseAsync()
    {
        return await _connection.WaitForResponseAsync(_id);
    }
}