using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using WPilot.Core.Services;

namespace WPilot.Cli.Commands;

/// <summary>
/// テキストを入力するコマンド
/// </summary>
public class TypeCommand
{
    private readonly IServiceProvider _serviceProvider;

    public TypeCommand(IServiceProvider serviceProvider)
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

        var textOption = new Option<string>(
            aliases: new[] { "--text", "-t" },
            description: "入力するテキスト")
        {
            IsRequired = true
        };

        var clearOption = new Option<bool>(
            aliases: new[] { "--clear", "-c" },
            description: "入力前にテキストをクリア",
            getDefaultValue: () => false);

        var command = new Command("type", "テキストを入力");
        command.AddOption(processOption);
        command.AddOption(selectorOption);
        command.AddOption(nameOption);
        command.AddOption(automationIdOption);
        command.AddOption(textOption);
        command.AddOption(clearOption);

        command.SetHandler(async (process, selector, name, automationId, text, clear) =>
        {
            await ExecuteAsync(process, selector, name, automationId, text, clear);
        }, processOption, selectorOption, nameOption, automationIdOption, textOption, clearOption);

        return command;
    }

    private async Task ExecuteAsync(string process, string? selector, string? name, string? automationId, string text, bool clear)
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

        var result = await automationService.TypeTextAsync(process, finalSelector, text, clear);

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
