using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using WPilot.Core.Services;

namespace WPilot.Cli.Commands;

/// <summary>
/// 要素が表示されるまで待機するコマンド
/// </summary>
public class WaitCommand
{
    private readonly IServiceProvider _serviceProvider;

    public WaitCommand(IServiceProvider serviceProvider)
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

        var selectorOption = new Option<string?>(
            aliases: new[] { "--selector", "-s" },
            description: "要素セレクタ (XPathまたはプロパティ指定)");

        var nameOption = new Option<string?>(
            aliases: new[] { "--name", "-n" },
            description: "要素名");

        var automationIdOption = new Option<string?>(
            aliases: new[] { "--automationid", "-a" },
            description: "AutomationId");

        var timeoutOption = new Option<int>(
            aliases: new[] { "--timeout", "-t" },
            description: "タイムアウト秒数",
            getDefaultValue: () => 30);

        var command = new Command("wait", "要素が表示されるまで待機");
        command.AddOption(processOption);
        command.AddOption(selectorOption);
        command.AddOption(nameOption);
        command.AddOption(automationIdOption);
        command.AddOption(timeoutOption);

        command.SetHandler(async (process, selector, name, automationId, timeout) =>
        {
            await ExecuteAsync(process, selector, name, automationId, timeout);
        }, processOption, selectorOption, nameOption, automationIdOption, timeoutOption);

        return command;
    }

    private async Task ExecuteAsync(string process, string? selector, string? name, string? automationId, int timeoutSeconds)
    {
        using var automationService = _serviceProvider.GetRequiredService<IAutomationService>();

        // セレクタを構築
        string finalSelector = BuildSelector(selector, name, automationId);
        if (string.IsNullOrEmpty(finalSelector))
        {
            Console.Error.WriteLine("エラー: セレクタ、要素名、またはAutomationIdのいずれかを指定してください");
            Environment.ExitCode = 1;
            return;
        }

        var timeout = TimeSpan.FromSeconds(timeoutSeconds);
        var result = await automationService.WaitForElementAsync(process, finalSelector, timeout);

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

    private string BuildSelector(string? selector, string? name, string? automationId)
    {
        if (!string.IsNullOrEmpty(selector))
        {
            return selector;
        }

        if (!string.IsNullOrEmpty(automationId))
        {
            return $"#{automationId}";
        }

        if (!string.IsNullOrEmpty(name))
        {
            return $"[@name='{name}']";
        }

        return string.Empty;
    }
}
