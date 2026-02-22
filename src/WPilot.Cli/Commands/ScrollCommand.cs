using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using WPilot.Core.Services;

namespace WPilot.Cli.Commands;

/// <summary>
/// スクロール操作を行うコマンド
/// </summary>
public class ScrollCommand
{
    private readonly IServiceProvider _serviceProvider;

    public ScrollCommand(IServiceProvider serviceProvider)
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

        var directionOption = new Option<string>(
            aliases: new[] { "--direction", "-d" },
            description: "スクロール方向 (up/down/left/right)")
        {
            IsRequired = true
        };

        var amountOption = new Option<int>(
            aliases: new[] { "--amount" },
            description: "スクロール回数",
            getDefaultValue: () => 1);

        var command = new Command("scroll", "要素をスクロール");
        command.AddOption(processOption);
        command.AddOption(selectorOption);
        command.AddOption(nameOption);
        command.AddOption(automationIdOption);
        command.AddOption(directionOption);
        command.AddOption(amountOption);

        command.SetHandler(async (process, selector, name, automationId, direction, amount) =>
        {
            await ExecuteAsync(process, selector, name, automationId, direction, amount);
        }, processOption, selectorOption, nameOption, automationIdOption, directionOption, amountOption);

        return command;
    }

    private async Task ExecuteAsync(string process, string? selector, string? name, string? automationId, string direction, int amount)
    {
        using var automationService = _serviceProvider.GetRequiredService<IAutomationService>();

        string finalSelector = BuildSelector(selector, name, automationId);
        if (string.IsNullOrEmpty(finalSelector))
        {
            Console.Error.WriteLine("エラー: セレクタ、要素名、またはAutomationIdのいずれかを指定してください");
            Environment.ExitCode = 1;
            return;
        }

        var result = await automationService.ScrollAsync(process, finalSelector, direction, amount);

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
        if (!string.IsNullOrEmpty(selector)) return selector;
        if (!string.IsNullOrEmpty(automationId)) return $"#{automationId}";
        if (!string.IsNullOrEmpty(name)) return $"[@name='{name}']";
        return string.Empty;
    }
}
