using System.CommandLine;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WPilot.Core.Services;

namespace WPilot.Cli.Commands;

/// <summary>
/// ウィンドウ一覧を表示するコマンド
/// </summary>
public class ListCommand
{
    private readonly IServiceProvider _serviceProvider;

    public ListCommand(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Command CreateCommand()
    {
        var filterOption = new Option<string?>(
            aliases: new[] { "--filter", "-f" },
            description: "プロセス名でフィルタリング");

        var outputOption = new Option<string>(
            aliases: new[] { "--output", "-o" },
            description: "出力形式 (text, json)",
            getDefaultValue: () => "text");

        var command = new Command("list", "ウィンドウ一覧を表示");
        command.AddOption(filterOption);
        command.AddOption(outputOption);

        command.SetHandler(async (filter, output) =>
        {
            await ExecuteAsync(filter, output);
        }, filterOption, outputOption);

        return command;
    }

    private async Task ExecuteAsync(string? filter, string outputFormat)
    {
        using var automationService = _serviceProvider.GetRequiredService<IAutomationService>();

        var result = await automationService.ListWindowsAsync(filter);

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

        var windows = result.Data ?? Array.Empty<Core.Models.WindowInfo>();

        if (outputFormat.Equals("json", StringComparison.OrdinalIgnoreCase))
        {
            var json = JsonSerializer.Serialize(windows, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            Console.WriteLine(json);
        }
        else
        {
            Console.WriteLine($"検出されたウィンドウ: {windows.Count()}個");
            Console.WriteLine();

            foreach (var window in windows)
            {
                Console.WriteLine($"プロセスID: {window.ProcessId}");
                Console.WriteLine($"プロセス名: {window.ProcessName}");
                Console.WriteLine($"タイトル: {window.Title}");
                Console.WriteLine($"応答状態: {(window.IsResponding ? "応答中" : "応答なし")}");
                Console.WriteLine($"ウィンドウ状態: {window.State}");
                Console.WriteLine(new string('-', 50));
            }
        }
    }
}
