using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using WPilot.Core.Services;

namespace WPilot.Cli.Commands;

/// <summary>
/// スクリーンショットを撮影するコマンド
/// </summary>
public class ScreenshotCommand
{
    private readonly IServiceProvider _serviceProvider;

    public ScreenshotCommand(IServiceProvider serviceProvider)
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

        var outputOption = new Option<string>(
            aliases: new[] { "--output", "-o" },
            description: "出力ファイルパス",
            getDefaultValue: () => $"screenshot_{DateTime.Now:yyyyMMdd_HHmmss}.png");

        var command = new Command("screenshot", "スクリーンショットを撮影");
        command.AddOption(processOption);
        command.AddOption(outputOption);

        command.SetHandler(async (process, output) =>
        {
            await ExecuteAsync(process, output);
        }, processOption, outputOption);

        return command;
    }

    private async Task ExecuteAsync(string process, string outputPath)
    {
        using var automationService = _serviceProvider.GetRequiredService<IAutomationService>();

        var result = await automationService.CaptureScreenshotAsync(process, outputPath);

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
