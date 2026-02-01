namespace GpBackdoorShardLib;

public static class MemberPermission
{
    // 只可以浏览
    public const short Visitor = 0x01;
    
    // 可以操作被控端
    public const short Member = 0x02;
    
    // 可以管理服务器
    public const short Admin = 0x03;
    
    public static string GetPermissionString(short permission)
    {
        return permission switch
        {
            Visitor => "旁观者",
            Member => "成员",
            Admin => "管理员",
            _ => "未知"
        };
    }

    public static bool TryParse(string permission, out short permissionNumber)
    {
        switch (permission)
        {
            case "旁观者" or "Visitor":
                permissionNumber = Visitor;
                return true;
            case "成员" or "Member":
                permissionNumber = Member;
                return true;
            case "管理员" or "Admin":
                permissionNumber = Admin;
                return true;
            default:
                permissionNumber = -1;
                return false;
        }
    }
}