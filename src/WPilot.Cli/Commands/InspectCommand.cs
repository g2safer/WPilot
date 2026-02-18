using System.CommandLine;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WPilot.Core.Models;
using WPilot.Core.Services;

namespace WPilot.Cli.Commands;

/// <summary>
/// UI要素ツリーを検査するコマンド
/// </summary>
public class InspectCommand
{
    private readonly IServiceProvider _serviceProvider;

    public InspectCommand(IServiceProvider serviceProvider)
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

        var depthOption = new Option<int>(
            aliases: new[] { "--depth", "-d" },
            description: "検査する階層の深さ",
            getDefaultValue: () => 3);

        var outputOption = new Option<string>(
            aliases: new[] { "--output", "-o" },
            description: "出力形式 (text, json)",
            getDefaultValue: () => "text");

        var command = new Command("inspect", "UI要素ツリーを検査");
        command.AddOption(processOption);
        command.AddOption(depthOption);
        command.AddOption(outputOption);

        command.SetHandler(async (process, depth, output) =>
        {
            await ExecuteAsync(process, depth, output);
        }, processOption, depthOption, outputOption);

        return command;
    }

    private async Task ExecuteAsync(string process, int depth, string outputFormat)
    {
        using var automationService = _serviceProvider.GetRequiredService<IAutomationService>();

        var result = await automationService.InspectElementsAsync(process, depth);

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

        var rootElement = result.Data!;

        if (outputFormat.Equals("json", StringComparison.OrdinalIgnoreCase))
        {
            var json = JsonSerializer.Serialize(rootElement, new JsonSerializerOptions
            {
                WriteIndented = true
            });
            Console.WriteLine(json);
        }
        else
        {
            PrintElementTree(rootElement, 0);
        }
    }

    private void PrintElementTree(ElementInfo element, int indentLevel)
    {
        var indent = new string(' ', indentLevel * 2);
        Console.WriteLine($"{indent}[{element.ControlType}] {element.Name}");

        if (!string.IsNullOrEmpty(element.AutomationId))
        {
            Console.WriteLine($"{indent}  AutomationId: {element.AutomationId}");
        }

        if (!string.IsNullOrEmpty(element.ClassName))
        {
            Console.WriteLine($"{indent}  ClassName: {element.ClassName}");
        }

        if (!string.IsNullOrEmpty(element.Value))
        {
            Console.WriteLine($"{indent}  Value: {element.Value}");
        }

        Console.WriteLine($"{indent}  IsEnabled: {element.IsEnabled}");

        if (element.Children != null && element.Children.Count > 0)
        {
            foreach (var child in element.Children)
            {
                PrintElementTree(child, indentLevel + 1);
            }
        }
    }
}
