using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using WPilot.Automation;
using WPilot.Cli.Commands;
using WPilot.Core.Services;

namespace WPilot.Cli;

class Program
{
    static async Task<int> Main(string[] args)
    {
        // サービスコレクションの構築
        var services = new ServiceCollection();
        ConfigureServices(services);
        var serviceProvider = services.BuildServiceProvider();

        // ルートコマンドの作成
        var rootCommand = new RootCommand("WPilot - WPFアプリ自動操作CLIツール");

        // コマンド登録
        var listCommand = new ListCommand(serviceProvider);
        var inspectCommand = new InspectCommand(serviceProvider);
        var clickCommand = new ClickCommand(serviceProvider);
        var typeCommand = new TypeCommand(serviceProvider);
        var readCommand = new ReadCommand(serviceProvider);
        var waitCommand = new WaitCommand(serviceProvider);
        var screenshotCommand = new ScreenshotCommand(serviceProvider);
        var runCommand = new RunCommand(serviceProvider);
        var keyCommand = new KeyCommand(serviceProvider);
        var rightClickCommand = new RightClickCommand(serviceProvider);
        var doubleClickCommand = new DoubleClickCommand(serviceProvider);
        var selectCommand = new SelectCommand(serviceProvider);
        var scrollCommand = new ScrollCommand(serviceProvider);
        var focusCommand = new FocusCommand(serviceProvider);
        var launchCommand = new LaunchCommand(serviceProvider);
        var dragCommand = new DragCommand(serviceProvider);
        var menuCommand = new MenuCommand(serviceProvider);

        rootCommand.AddCommand(listCommand.CreateCommand());
        rootCommand.AddCommand(inspectCommand.CreateCommand());
        rootCommand.AddCommand(clickCommand.CreateCommand());
        rootCommand.AddCommand(typeCommand.CreateCommand());
        rootCommand.AddCommand(readCommand.CreateCommand());
        rootCommand.AddCommand(waitCommand.CreateCommand());
        rootCommand.AddCommand(screenshotCommand.CreateCommand());
        rootCommand.AddCommand(runCommand.CreateCommand());
        rootCommand.AddCommand(keyCommand.CreateCommand());
        rootCommand.AddCommand(rightClickCommand.CreateCommand());
        rootCommand.AddCommand(doubleClickCommand.CreateCommand());
        rootCommand.AddCommand(selectCommand.CreateCommand());
        rootCommand.AddCommand(scrollCommand.CreateCommand());
        rootCommand.AddCommand(focusCommand.CreateCommand());
        rootCommand.AddCommand(launchCommand.CreateCommand());
        rootCommand.AddCommand(dragCommand.CreateCommand());
        rootCommand.AddCommand(menuCommand.CreateCommand());

        return await rootCommand.InvokeAsync(args);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // ロギング
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        // サービス（各コマンド実行時に新しいインスタンスを作成）
        services.AddTransient<IAutomationService, AutomationService>();
    }
}
