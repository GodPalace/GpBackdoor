using System.Text;
using GpServer;
using Serilog;

namespace GpBackdoorShardLib.Network;

public class Packet
{
    private static readonly IdPool IdPool = new(0, int.MaxValue);
    
    public static PacketBuilder Builder(ushort type)
    {
        return new PacketBuilder(IdPool.Acquire(), type, true);
    }
    
    internal static async Task<Packet> ReadFromAsync(PacketConnection connection, CancellationToken token = default)
    {
        var lengthBytes = new byte[4];
        await connection.Client.GetStream().ReadExactlyAsync(lengthBytes, token);
        
        var length = BitConverter.ToInt32(lengthBytes);
        if (length is <= 0 or > 1024 * 1024) throw new ArgumentException("Invalid packet length.");
        
        var packetBytes = new byte[length];
        await connection.Client.GetStream().ReadExactlyAsync(packetBytes, token);
        return new Packet(packetBytes, false);
    }
    
    internal int Id { get; }
    public ushort Type { get; }
    private byte[] Data { get; }

    private readonly bool _activelyAllocateId;
    private int _pos;

    private Packet(byte[] payload, bool activelyAllocateId)
    {
        var span = payload.AsSpan();
        Id = BitConverter.ToInt32(span[..4]);
        Type = BitConverter.ToUInt16(span[4..6]);
        Data = span[6..].ToArray();
        _activelyAllocateId = activelyAllocateId;
    }

    private Packet(int id, ushort type, byte[] data, bool activelyAllocateId)
    {
        Id = id;
        Type = type;
        Data = data;
        _activelyAllocateId = activelyAllocateId;
    }
    
    ~Packet()
    {
        if(_activelyAllocateId && IdPool.Contains(Id))
        {
            IdPool.Release(Id);
        }
    }
    
    public bool ReadBool()
    {
        return ReadByte() == 1;
    }
    
    public byte ReadByte()
    {
        return Data[_pos++];
    }
    
    public short ReadShort()
    {
        var value = BitConverter.ToInt16(Data.AsSpan()[_pos..(_pos + 2)]);
        _pos += 2;
        return value;
    }
    
    public int ReadInt()
    {
        var value = BitConverter.ToInt32(Data.AsSpan()[_pos..(_pos + 4)]);
        _pos += 4;
        return value;
    }
    
    public long ReadLong()
    {
        var value = BitConverter.ToInt64(Data.AsSpan()[_pos..(_pos + 8)]);
        _pos += 8;
        return value;
    }
    
    public string ReadString()
    {
        var length = ReadInt();
        var value = Encoding.UTF8.GetString(Data.AsSpan()[_pos..(_pos + length)]);
        _pos += length;
        return value;
    }
    
    public byte[] ReadBytes(int length)
    {
        var value = Data.AsSpan()[_pos..(_pos + length)];
        _pos += length;
        return value.ToArray();
    }
    
    public Packet ReadPacket()
    {
        var length = ReadInt();
        var payload = ReadBytes(length);
        return new Packet(payload, _activelyAllocateId);
    }
    
    public ResponseWaiter SendTo(PacketConnection connection)
    {
        connection.Client.GetStream().Write(ToBytes());
        return new ResponseWaiter(connection, Id);
    }
    
    public void SendTo(IEnumerable<PacketConnection> connections)
    {
        foreach (var connection in connections)
        {
            try
            {
                SendTo(connection);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Failed to send packet to {EndPoint}, skipping", connection.Client.Client.RemoteEndPoint);
            }
        }
    }

    public override bool Equals(object? obj)
    {
        return obj is Packet packet &&
               Id == packet.Id &&
               Type == packet.Type &&
               Data.SequenceEqual(packet.Data);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Id, Type, Data);
    }

    public override string ToString()
    {
        return $"Id: {Id}, Type: {Type}, Data: {BitConverter.ToString(Data)}";
    }

    private byte[] ToBytes()
    {
        var id = BitConverter.GetBytes(Id);
        var type = BitConverter.GetBytes(Type);
        var length = 6 + Data.Length;
        byte[] buffer = [..BitConverter.GetBytes(length), ..id, ..type, ..Data];
        return buffer;
    }
    
    public PacketBuilder ResponseBuilder(ushort type)
    {
        return new PacketBuilder(Id, type, false);
    }

    public class PacketBuilder(int id, ushort type, bool activelyAllocateId)
    {
        private readonly MemoryStream _stream = new();
        
        public PacketBuilder WriteBool(bool value)
        {
            return WriteByte(value ? (byte) 1 : (byte) 0);
        }
        
        public PacketBuilder WriteByte(byte value)
        {
            _stream.WriteByte(value);
            return this;
        }

        public PacketBuilder WriteShort(short value)
        {
            _stream.Write(BitConverter.GetBytes(value));
            return this;
        }
        
        public PacketBuilder WriteInt(int value)
        {
            _stream.Write(BitConverter.GetBytes(value));
            return this;
        }
        
        public PacketBuilder WriteLong(long value)
        {
            _stream.Write(BitConverter.GetBytes(value));
            return this;
        }
        
        public PacketBuilder WriteString(string value)
        {
            var bytes = Encoding.UTF8.GetBytes(value);
            _stream.Write(BitConverter.GetBytes(bytes.Length));
            _stream.Write(bytes);
            return this;
        }
        
        public PacketBuilder WriteBytes(byte[] value)
        {
            _stream.Write(value);
            return this;
        }
        
        public PacketBuilder WritePacket(Packet packet)
        {
            _stream.Write(packet.ToBytes());
            return this;
        }
        
        public PacketBuilder Function(Action<PacketBuilder> action)
        {
            action(this);
            return this;
        }
        
        public Packet Build()
        {
            return new Packet(id, type, _stream.ToArray(), activelyAllocateId);
        }
    }
}