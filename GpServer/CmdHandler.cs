using GpBackdoorShardLib;

namespace GpServer;

public class CmdHandler(Server server)
{
    public bool Process(string[] cmd)
    {
        switch (cmd[0])
        {
            case "exit":
                return true;
                
            case "help":
                PrintHelp();
                break;
                
            case "members":
                if (!CheckArgLength(cmd, 0))
                {
                    Console.WriteLine("必须没有参数");
                    break;
                }
                
                Console.WriteLine("成员列表:");
                foreach (var (endPoint, member) in server.Members)
                {
                    Console.WriteLine($"{member.Name}({member.Id}):");
                    Console.WriteLine($"  地址: {endPoint}");
                    Console.WriteLine($"  权限: {MemberPermission.GetPermissionString(member.Permission)}");
                }
                
                break;
                
            case "kick":
                if (!CheckArgLength(cmd, 2))
                {
                    Console.WriteLine("必须有2个参数");
                    break;
                }
                
                if (!int.TryParse(cmd[1], out var id))
                {
                    Console.WriteLine("请输入一个有效的ID.");
                    break;
                }
                
                if (!server.Ids.TryRemove(id, out var member2))
                {
                    Console.WriteLine("未找到该成员.");
                    break;
                }

                server.Kick(member2, cmd[2]);
                Console.WriteLine($"已踢出{member2.Name}({member2.Id}).");
                break;
            
            case "permission":
                if (CheckArgLength(cmd, 1))
                {
                    if (!int.TryParse(cmd[1], out var id2))
                    {
                        Console.WriteLine("请输入一个有效的ID.");
                        break;
                    }
                
                    if (!server.Ids.TryGetValue(id2, out var member3))
                    {
                        Console.WriteLine("未找到该成员.");
                        break;
                    }
                    
                    Console.WriteLine($"{member3.Name}({member3.Id}): {MemberPermission.GetPermissionString(member3.Permission)}");
                } else if (CheckArgLength(cmd, 2))
                {
                    if (!int.TryParse(cmd[1], out var id2))
                    {
                        Console.WriteLine("请输入一个有效的ID.");
                        break;
                    }
                    
                    if (!server.Ids.TryGetValue(id2, out var member3))
                    {
                        Console.WriteLine("未找到该成员.");
                        break;
                    }
                    
                    if (!MemberPermission.TryParse(cmd[2], out var permission))
                    {
                        Console.WriteLine("请输入一个有效的权限.");
                        break;
                    }
                    
                    server.SetPermission(member3, permission);
                    Console.WriteLine($"已设置{member3.Name}({member3.Id})的权限为{MemberPermission.GetPermissionString(permission)}.");
                }
                else
                {
                    Console.WriteLine("必须有1个或2个参数");
                }
                
                break;
                
            default:
                Console.WriteLine("未知命令, 请输入help获取帮助.");
                break;
        }

        return false;
    }

    private static bool CheckArgLength(string[] cmd, int length)
    {
        return cmd.Length - 1 == length;
    }
    
    private static void PrintHelp()
    {
        Console.WriteLine("""
                          可用命令:
                            exit - 关闭服务器
                            help - 显示此消息
                            
                            members - 显示成员列表
                            kick [id] [reason] - 踢出一个成员
                            permission [id] - 查看一个成员的权限
                            permission [id] [new] - 设置一个成员的权限
                              可用的成员权限:
                              - Visitor: 旁观者, 无法操作目标
                              - Member: 普通成员, 可用操作目标
                              - Admin: 管理员, 可用管理服务器
                            
                            targets - 显示目标列表
                          """);
    }
}