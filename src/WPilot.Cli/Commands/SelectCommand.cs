using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using WPilot.Core.Services;

namespace WPilot.Cli.Commands;

/// <summary>
/// コンボボックス/リストボックスのアイテムを選択するコマンド
/// </summary>
public class SelectCommand
{
    private readonly IServiceProvider _serviceProvider;

    public SelectCommand(IServiceProvider serviceProvider)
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
            description: "コンボボックス/リストボックスの要素名");

        var automationIdOption = new Option<string?>(
            aliases: new[] { "--automationid", "-a" },
            description: "AutomationId");

        var itemOption = new Option<string>(
            aliases: new[] { "--item", "-i" },
            description: "選択するアイテムのテキスト")
        {
            IsRequired = true
        };

        var command = new Command("select", "コンボボックス/リストボックスのアイテムを選択");
        command.AddOption(processOption);
        command.AddOption(selectorOption);
        command.AddOption(nameOption);
        command.AddOption(automationIdOption);
        command.AddOption(itemOption);

        command.SetHandler(async (process, selector, name, automationId, item) =>
        {
            await ExecuteAsync(process, selector, name, automationId, item);
        }, processOption, selectorOption, nameOption, automationIdOption, itemOption);

        return command;
    }

    private async Task ExecuteAsync(string process, string? selector, string? name, string? automationId, string item)
    {
        using var automationService = _serviceProvider.GetRequiredService<IAutomationService>();

        string finalSelector = BuildSelector(selector, name, automationId);
        if (string.IsNullOrEmpty(finalSelector))
        {
            Console.Error.WriteLine("エラー: セレクタ、要素名、またはAutomationIdのいずれかを指定してください");
            Environment.ExitCode = 1;
            return;
        }

        var result = await automationService.SelectItemAsync(process, finalSelector, item);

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
