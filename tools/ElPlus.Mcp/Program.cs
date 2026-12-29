using System.Text;

namespace ElPlus.Mcp;

/// <summary>ElPlus MCP Server 命令行入口（stdio 传输）。</summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            return Run(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"ElPlus.Mcp 启动失败: {ex.Message}");
            return 1;
        }
    }

    private static int Run(string[] args)
    {
        string? root = null;
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case "--stdio":
                    break;
                case "--root":
                    if (i + 1 >= args.Length)
                    {
                        Console.Error.WriteLine("--root 需要一个目录参数");
                        return 2;
                    }

                    root = args[++i];
                    break;
                case "--version":
                    Console.WriteLine($"ElPlus.Mcp {McpServer.ServerVersion}");
                    return 0;
                case "--list-tools":
                    foreach (var tool in McpTools.BuildToolSchemas())
                    {
                        Console.WriteLine(tool?["name"]?.GetValue<string>() ?? string.Empty);
                    }

                    return 0;
                case "--help":
                case "-h":
                    PrintUsage();
                    return 0;
                default:
                    Console.Error.WriteLine($"未知参数: {arg}");
                    PrintUsage();
                    return 2;
            }
        }

        if (!string.IsNullOrWhiteSpace(root) && !Directory.Exists(root))
        {
            Console.Error.WriteLine($"--root 目录不存在: {root}");
            return 2;
        }

        var context = RepositoryContext.Detect(root);
        var server = new McpServer(context);
        using var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true, bufferSize: 4096, leaveOpen: true);
        using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false), bufferSize: 4096, leaveOpen: true)
        {
            AutoFlush = true,
            NewLine = "\n",
        };
        server.Run(input, output);
        return 0;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("用法: ElPlus.Mcp [--stdio] [--root <仓库根目录>]");
        Console.WriteLine("  默认以 MCP stdio（逐行 JSON-RPC）运行；--root 可指定 ElPlus 仓库根目录（默认从当前目录 / 程序目录向上查找 ElPlus.sln）。");
        Console.WriteLine("  --version     输出版本");
        Console.WriteLine("  --list-tools  列出工具名称");
    }
}
