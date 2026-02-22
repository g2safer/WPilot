using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using WPilot.Core.Services;

namespace WPilot.Cli.Commands;

/// <summary>
/// プロセスを起動するコマンド
/// </summary>
public class LaunchCommand
{
    private readonly IServiceProvider _serviceProvider;

    public LaunchCommand(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Command CreateCommand()
    {
        var pathOption = new Option<string>(
            aliases: new[] { "--path" },
            description: "起動する実行ファイルのパス")
        {
            IsRequired = true
        };

        var argsOption = new Option<string?>(
            aliases: new[] { "--args" },
            description: "コマンドライン引数");

        var timeoutOption = new Option<int>(
            aliases: new[] { "--timeout", "-t" },
            description: "ウィンドウ表示待機タイムアウト秒数",
            getDefaultValue: () => 10);

        var command = new Command("launch", "プロセスを起動してウィンドウが表示されるまで待機");
        command.AddOption(pathOption);
        command.AddOption(argsOption);
        command.AddOption(timeoutOption);

        command.SetHandler(async (path, args, timeout) =>
        {
            await ExecuteAsync(path, args, timeout);
        }, pathOption, argsOption, timeoutOption);

        return command;
    }

    private async Task ExecuteAsync(string path, string? args, int timeoutSeconds)
    {
        using var automationService = _serviceProvider.GetRequiredService<IAutomationService>();

        var timeout = TimeSpan.FromSeconds(timeoutSeconds);
        var result = await automationService.LaunchAsync(path, args, timeout);

        if (!result.Success)
        {
            Console.Error.WriteLine($"エラー: {result.Message}");
            if (!string.IsNullOrEmpty(result.ErrorDetails))
            {
                Console.Error.WriteLine($"詳細: {result.ErrorDetails}");
            }
            Environment.ExitCode = 1;
            return;
        }

        Console.WriteLine(result.Message);
        if (result.Data != null)
        {
            Console.WriteLine($"  プロセスID: {result.Data.ProcessId}");
            Console.WriteLine($"  プロセス名: {result.Data.ProcessName}");
            Console.WriteLine($"  タイトル: {result.Data.Title}");
        }
    }
}
