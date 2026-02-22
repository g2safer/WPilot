using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using WPilot.Core.Services;

namespace WPilot.Cli.Commands;

/// <summary>
/// ドラッグ&ドロップ操作を行うコマンド
/// </summary>
public class DragCommand
{
    private readonly IServiceProvider _serviceProvider;

    public DragCommand(IServiceProvider serviceProvider)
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

        var fromOption = new Option<string>(
            aliases: new[] { "--from" },
            description: "ドラッグ元要素のセレクタ")
        {
            IsRequired = true
        };

        var toOption = new Option<string>(
            aliases: new[] { "--to" },
            description: "ドロップ先要素のセレクタ")
        {
            IsRequired = true
        };

        var command = new Command("drag", "ドラッグ&ドロップ操作");
        command.AddOption(processOption);
        command.AddOption(fromOption);
        command.AddOption(toOption);

        command.SetHandler(async (process, from, to) =>
        {
            await ExecuteAsync(process, from, to);
        }, processOption, fromOption, toOption);

        return command;
    }

    private async Task ExecuteAsync(string process, string from, string to)
    {
        using var automationService = _serviceProvider.GetRequiredService<IAutomationService>();

        var result = await automationService.DragDropAsync(process, from, to);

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
