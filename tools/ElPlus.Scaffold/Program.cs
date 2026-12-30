using ElPlus.Scaffold;

if (args.Length == 0 || args.Contains("--help") || args.Contains("-h"))
{
    PrintUsage();
    return args.Length == 0 ? 1 : 0;
}

string? name = null;
string? root = null;
var baseType = ElScaffoldBase.Control;
var force = false;

for (var i = 0; i < args.Length; i++)
{
    var arg = args[i];
    switch (arg)
    {
        case "--base":
        case "-b":
            if (i + 1 >= args.Length)
            {
                Console.Error.WriteLine("错误: --base 需要 Control | ContentControl | Button | ToggleButton | ItemsControl。");
                return 2;
            }

            var baseText = args[++i];
            if (int.TryParse(baseText, out _)
                || !Enum.TryParse(baseText, ignoreCase: true, out baseType)
                || !Enum.IsDefined(typeof(ElScaffoldBase), baseType))
            {
                Console.Error.WriteLine("错误: --base 需要 Control | ContentControl | Button | ToggleButton | ItemsControl。");
                return 2;
            }

            break;
        case "--root":
            if (i + 1 >= args.Length)
            {
                Console.Error.WriteLine("错误: --root 需要一个目录参数。");
                return 2;
            }

            root = args[++i];
            break;
        case "--force":
        case "-f":
            force = true;
            break;
        default:
            if (arg.StartsWith('-'))
            {
                Console.Error.WriteLine($"错误: 未知选项 {arg}。");
                PrintUsage();
                return 2;
            }

            if (name is not null)
            {
                Console.Error.WriteLine($"错误: 只能指定一个控件名，多余参数 {arg}。");
                return 2;
            }

            name = arg;
            break;
    }
}

if (name is null)
{
    Console.Error.WriteLine("错误: 缺少控件名，例如 ElButton。");
    PrintUsage();
    return 2;
}

try
{
    var result = ElScaffold.Generate(new ElScaffoldRequest(name, baseType, root, force));
    Console.WriteLine($"已生成控件骨架 {name}（基类 {baseType}）：");
    Console.WriteLine($"  控件类      {result.ControlPath}");
    Console.WriteLine($"  默认样式    {result.StylePath}");
    Console.WriteLine($"  单元测试    {result.TestPath}");
    Console.WriteLine(result.FoundationUpdated
        ? $"  Foundation  {result.FoundationPath}（已追加样式字典合并）"
        : $"  Foundation  {result.FoundationPath}（已存在合并项，未改动）");
    return 0;
}
catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"错误: {ex.Message}");
    return 1;
}

static void PrintUsage()
{
    Console.WriteLine("用法: ElPlus.Scaffold <El控件名> [--base Control|ContentControl|Button|ToggleButton|ItemsControl] [--root <仓库根目录>] [--force]");
    Console.WriteLine("示例: dotnet run --project tools/ElPlus.Scaffold -- ElTag --base ContentControl");
    Console.WriteLine("会在 src/ElPlus.Wpf/Controls、src/ElPlus.Wpf/Themes/Controls、tests/ElPlus.Tests 生成三件套，并把样式字典合并进 Foundation.xaml。");
}
