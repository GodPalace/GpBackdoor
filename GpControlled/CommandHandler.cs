using GpBackdoorShardLib;
using GpBackdoorShardLib.Network;

namespace GpControlled;

public class CommandHandler
{
    private bool _isAuthed;
    
    public void HandleCommand(PacketConnection connection, Packet packet)
    {
        if (!_isAuthed && packet.Type != OperationCmd.C2SAuthRequest)
        {
            return;
        }
        
        switch (packet.Type)
        {
            case OperationCmd.C2SAuthRequest:
                HandleC2SAuthRequest(packet, connection);
                break;
        }
    }
    
    private void HandleC2SAuthRequest(Packet packet, PacketConnection connection)
    {
        if (_isAuthed)
        {
            Packet.Builder(OperationCmd.S2CAuthResponse)
                .WriteBool(false)
                .WriteShort(AuthFailReason.Repetition)
                .Build()
                .SendTo(connection);
            return;
        }
                
        var identity = packet.ReadLong();
        var libVersion = packet.ReadShort();

        var idMatch = identity == LibInfo.Identity;
        var versionMatch = libVersion == LibInfo.LibVersion;
        var isAccept = idMatch && versionMatch;
        var reason = isAccept? AuthFailReason.None :
            idMatch? AuthFailReason.VersionMismatch :
            AuthFailReason.IdentityMismatch;

        Packet.Builder(OperationCmd.S2CAuthResponse)
            .WriteBool(isAccept)
            .WriteShort(reason)
            .Build()
            .SendTo(connection);
        _isAuthed |= isAccept;
    }
}