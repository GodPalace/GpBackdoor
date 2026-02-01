using System.Security.Cryptography;
using System.Text;
using Serilog;

namespace GpServer;

public static class Program
{
    public static void Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.WriteLine("Usage: GpServer.exe <port> <password>");
            return;
        }

        var success = int.TryParse(args[0], out var port);
        if (!success || port is <= 0 or > 65535)
        {
            Console.WriteLine("Invalid port number.");
            return;
        }
        var passwordHash = SHA256.HashData(Encoding.UTF8.GetBytes(args[1]));

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Async(a => a.Console())
            .CreateLogger();
        
        // 读取服务器权限列表
        var server = new Server(port, passwordHash);
        var cmdHandler = new CmdHandler(server);
        _ = server.StartAsync();
        
        while (true)
        {
            var input = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(input)) continue;
            
            var cmd = input.Split(' ');
            if (cmdHandler.Process(cmd)) break;
        }
        
        server.Dispose();
    }
}