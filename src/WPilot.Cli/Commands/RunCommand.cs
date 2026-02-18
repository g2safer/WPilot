using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using WPilot.Core.Scripting;
using WPilot.Core.Services;

namespace WPilot.Cli.Commands;

/// <summary>
/// YAMLスクリプトを実行するコマンド
/// </summary>
public class RunCommand
{
    private readonly IServiceProvider _serviceProvider;

    public RunCommand(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public Command CreateCommand()
    {
        var scriptArgument = new Argument<string>(
            name: "script",
            description: "実行するYAMLスクリプトファイルのパス");

        var command = new Command("run", "YAMLスクリプトを実行");
        command.AddArgument(scriptArgument);

        command.SetHandler(async (script) =>
        {
            await ExecuteAsync(script);
        }, scriptArgument);

        return command;
    }

    private async Task ExecuteAsync(string scriptPath)
    {
        using var automationService = _serviceProvider.GetRequiredService<IAutomationService>();
        var executor = new ScriptExecutor(automationService);

        var result = await executor.RunAsync(scriptPath);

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

        // 最終的な変数一覧を表示（デバッグ用）
        if (result.Variables != null && result.Variables.Count > 0)
        {
            Console.WriteLine("\n[変数]");
            foreach (var kv in result.Variables)
            {
                Console.WriteLine($"  {kv.Key} = {kv.Value}");
            }
        }
    }
}
