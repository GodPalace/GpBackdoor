namespace GpBackdoorShardLib;


// ?: 可有可无
// {}: 列表
public static class ServerCmd
{
    // 服务器到客户端的成功响应
    // [AttachData]?
    public const ushort S2CSuccess = 0x01;

    // 服务器到客户端的失败响应
    // [Reason]
    public const ushort S2CFail = 0x02;
    
    // 客户端到服务器的连接请求
    // [Name][PasswordHashLength(4bytes)][PasswordHash]
    public const ushort C2SConnect = 0x03;

    // 服务器到客户端的成员加入通知
    // [MemberId][MemberName][MemberPermission(2bytes)]
    public const ushort S2CMemberJoin = 0x04;

    // 服务器到客户端的成员离开通知
    // [MemberId]
    public const ushort S2CMemberLeave = 0x05;
    
    // 客户端到服务器的列出成员请求
    public const ushort C2SListMembers = 0x06;

    // 服务器到客户端的成员列表响应
    // [MemberCount(4bytes)]{[MemberId][MemberName][MemberPermission(2bytes)]}
    public const ushort S2CListMembers = 0x07;
    
    // 客户端到服务器的聊天请求
    // [Message]
    public const ushort C2SChat = 0x08;
    
    // 服务器到客户端的成员聊天通知
    // [MemberId][Message]
    public const ushort S2CChat = 0x09;

    // 客户端到服务器的踢出成员请求
    // [MemberId][Reason]
    public const ushort C2SKick = 0x0A;
    
    // 服务器到客户端的踢出通知
    // [Reason]
    public const ushort S2CKick = 0x0B;
    
    // 客户端到服务器的设置权限请求
    // [MemberId][Permission(2bytes)]
    public const ushort C2SSetPermission = 0x0C;

    // 服务器到客户端的权限设置通知
    // [MemberId][Permission(2bytes)]
    public const ushort S2CSetPermission = 0x0D;

    // 客户端到服务器的列出目标请求
    public const ushort C2SListTargets = 0x0E;

    // 服务器到客户端的目标列表响应
    // [TargetCount(4bytes)]{[TargetId][TargetName][TargetAddressLength][TargetAddress]}
    public const ushort S2CListTargets = 0x0F;
    
    // 客户端到服务器的扫描目标请求
    public const ushort C2SScanTargets = 0x10;
    
    // 客户端到服务器的连接目标请求
    // [TargetAddressLength][TargetAddress]
    public const ushort C2SConnectTarget = 0x11;

    // 服务器到客户端的目标连接通知
    // [TargetId][TargetName][TargetAddressLength][TargetAddress]
    public const ushort S2CTargetConnect = 0x12;
    
    // 客户端到服务器的断开目标请求
    // [TargetId]
    public const ushort C2SDisconnectTarget = 0x13;

    // 服务器到客户端的目标断开通知
    // [TargetId]
    public const ushort S2CTargetDisconnect = 0x14;
    
    // 客户端到服务器的数据包转发请求
    // [TargetId][PacketLength][Packet]
    public const ushort C2SPacket = 0x15;
    
    // 服务器到客户端的数据包转发响应
    // [TargetId][PacketLength][Packet]
    public const ushort S2CPacket = 0x16;

    // 客户端到服务器的操作数据包请求
    // [MemberId][PacketLength][Packet]
    public const ushort C2SOperatePacket = 0x17;
    
    // 服务器到客户端的操作数据包响应
    // [MemberId][PacketLength][Packet]
    public const ushort S2COperatePacket = 0x18;
}
