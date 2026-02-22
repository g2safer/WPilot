using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using WPilot.Core.Services;

namespace WPilot.Cli.Commands;

/// <summary>
/// メニュー操作を行うコマンド
/// </summary>
public class MenuCommand
{
    private readonly IServiceProvider _serviceProvider;

    public MenuCommand(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Command CreateCommand()
    {
        var processOption = new Option<string>(
            aliases: new[] { "--process", "-p" },
            description: "対象プロセス名またはプロセスID")
        {
            IsRequired = true
        };

        var pathOption = new Option<string>(
            aliases: new[] { "--path" },
            description: "メニューパス (例: \"ファイル > 開く\", \"File > Save As\")")
        {
            IsRequired = true
        };

        var command = new Command("menu", "メニュー操作 (例: \"ファイル > 開く\")");
        command.AddOption(processOption);
        command.AddOption(pathOption);

        command.SetHandler(async (process, path) =>
        {
            await ExecuteAsync(process, path);
        }, processOption, pathOption);

        return command;
    }

    private async Task ExecuteAsync(string process, string path)
    {
        using var automationService = _serviceProvider.GetRequiredService<IAutomationService>();

        var result = await automationService.InvokeMenuAsync(process, path);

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
    }
}
