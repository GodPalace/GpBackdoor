using System.Net;
using System.Net.Sockets;
using GpBackdoorShardLib.Network;

namespace GpBackdoorShardLib;

public class Target(int id, string name, IPAddress address, PacketConnection connection)
{
    public int Id { get; } = id;
    public string Name { get; } = name;
    public IPAddress Address { get; } = address;
    public PacketConnection Connection { get; } = connection;
}