using System.ComponentModel;
using GpBackdoorShardLib.Network;

namespace GpBackdoorShardLib;

public class Member(int id, string name, short permission, PacketConnection connection) : INotifyPropertyChanged
{
    public int Id { get; } = id;
    public string Name { get; } = name;
    public short Permission
    {
        get;
        set
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Permission)));
        }
    } = permission;
    public PacketConnection Connection { get; } = connection;
    
    public event PropertyChangedEventHandler? PropertyChanged;
}