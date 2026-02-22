using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using WPilot.Core.Services;

namespace WPilot.Cli.Commands;

/// <summary>
/// ウィンドウにフォーカスを設定するコマンド
/// </summary>
public class FocusCommand
{
    private readonly IServiceProvider _serviceProvider;

    public FocusCommand(IServiceProvider serviceProvider)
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

        var command = new Command("focus", "ウィンドウを最前面にフォーカス");
        command.AddOption(processOption);

        command.SetHandler(async (process) =>
        {
            await ExecuteAsync(process);
        }, processOption);

        return command;
    }

    private async Task ExecuteAsync(string process)
    {
        using var automationService = _serviceProvider.GetRequiredService<IAutomationService>();

        var result = await automationService.FocusWindowAsync(process);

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
