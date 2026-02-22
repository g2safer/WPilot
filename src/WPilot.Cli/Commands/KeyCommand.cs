using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using WPilot.Core.Services;

namespace WPilot.Cli.Commands;

/// <summary>
/// キーボードショートカットを送信するコマンド
/// </summary>
public class KeyCommand
{
    private readonly IServiceProvider _serviceProvider;

    public KeyCommand(IServiceProvider serviceProvider)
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

        var keysOption = new Option<string>(
            aliases: new[] { "--keys", "-k" },
            description: "送信するキー文字列 (例: \"{Ctrl+C}\", \"Hello{Enter}\", \"{Alt+F4}\")")
        {
            IsRequired = true
        };

        var command = new Command("key", "キーボードショートカットを送信");
        command.AddOption(processOption);
        command.AddOption(keysOption);

        command.SetHandler(async (process, keys) =>
        {
            await ExecuteAsync(process, keys);
        }, processOption, keysOption);

        return command;
    }

    private async Task ExecuteAsync(string process, string keys)
    {
        using var automationService = _serviceProvider.GetRequiredService<IAutomationService>();

        var result = await automationService.SendKeysAsync(process, keys);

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
