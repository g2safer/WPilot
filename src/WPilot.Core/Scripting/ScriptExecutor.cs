using System.Text.RegularExpressions;
using WPilot.Core.Models;
using WPilot.Core.Scripting.Models;
using WPilot.Core.Services;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace WPilot.Core.Scripting;

/// <summary>
/// YAMLスクリプトを読み込んで逐次実行するエグゼキューター
/// </summary>
public class ScriptExecutor
{
    private readonly IAutomationService _automationService;
    private readonly Dictionary<string, string> _variables = new();

    public ScriptExecutor(IAutomationService automationService)
    {
        _automationService = automationService;
    }

    /// <summary>
    /// YAMLファイルを読み込んで実行する
    /// </summary>
    public async Task<ScriptResult> RunAsync(string yamlPath)
    {
        if (!File.Exists(yamlPath))
        {
            return ScriptResult.Fail($"スクリプトファイルが見つかりません: {yamlPath}");
        }

        Script script;
        try
        {
            var yaml = await File.ReadAllTextAsync(yamlPath);
            script = ParseYaml(yaml);
        }
        catch (Exception ex)
        {
            return ScriptResult.Fail($"YAMLの解析に失敗しました: {ex.Message}");
        }

        return await ExecuteAsync(script);
    }

    /// <summary>
    /// スクリプトオブジェクトを直接実行する（テスト用）
    /// </summary>
    public async Task<ScriptResult> ExecuteAsync(Script script)
    {
        if (string.IsNullOrWhiteSpace(script.Process))
        {
            return ScriptResult.Fail("process が指定されていません");
        }

        // スクリプト定義の変数を初期化
        foreach (var kv in script.Variables)
        {
            _variables[kv.Key] = kv.Value;
        }

        Console.WriteLine($"[WPilot] スクリプト開始: {script.Name}");
        Console.WriteLine($"[WPilot] 対象プロセス: {script.Process}");

        for (int i = 0; i < script.Steps.Count; i++)
        {
            var step = script.Steps[i];
            Console.WriteLine($"[WPilot] ステップ {i + 1}/{script.Steps.Count}: {step.Action}");

            var result = await ExecuteStepAsync(script.Process, step);
            if (!result.Success)
            {
                Console.Error.WriteLine($"[WPilot] エラー: {result.Message}");
                if (!string.IsNullOrEmpty(result.ErrorDetails))
                {
                    Console.Error.WriteLine($"[WPilot] 詳細: {result.ErrorDetails}");
                }
                return ScriptResult.Fail($"ステップ {i + 1} ({step.Action}) で失敗: {result.Message}", result.ErrorDetails);
            }

            Console.WriteLine($"[WPilot]   → {result.Message}");
        }

        Console.WriteLine("[WPilot] スクリプト完了");
        return ScriptResult.Ok(script.Name, _variables);
    }

    private async Task<OperationResult> ExecuteStepAsync(string process, Step step)
    {
        return step.Action.ToLowerInvariant() switch
        {
            "click"      => await ExecuteClickAsync(process, step),
            "type"       => await ExecuteTypeAsync(process, step),
            "read"       => await ExecuteReadAsync(process, step),
            "wait"       => await ExecuteWaitAsync(process, step),
            "screenshot" => await ExecuteScreenshotAsync(process, step),
            "echo"       => ExecuteEcho(step),
            _ => OperationResult.Fail($"不明なアクション: {step.Action}")
        };
    }

    private async Task<OperationResult> ExecuteClickAsync(string process, Step step)
    {
        var selector = BuildSelector(step);
        if (selector == null)
        {
            return OperationResult.Fail("click には selector / name / automationId のいずれかが必要です");
        }
        return await _automationService.ClickAsync(process, selector);
    }

    private async Task<OperationResult> ExecuteTypeAsync(string process, Step step)
    {
        var selector = BuildSelector(step);
        if (selector == null)
        {
            return OperationResult.Fail("type には selector / name / automationId のいずれかが必要です");
        }
        if (step.Text == null)
        {
            return OperationResult.Fail("type には text が必要です");
        }
        var text = ExpandVariables(step.Text);
        return await _automationService.TypeTextAsync(process, selector, text, step.Clear);
    }

    private async Task<OperationResult> ExecuteReadAsync(string process, Step step)
    {
        var selector = BuildSelector(step);
        if (selector == null)
        {
            return OperationResult.Fail("read には selector / name / automationId のいずれかが必要です");
        }

        var result = await _automationService.ReadTextAsync(process, selector);
        if (!result.Success)
        {
            return OperationResult.Fail(result.Message!, result.ErrorDetails);
        }

        // 変数に格納
        if (!string.IsNullOrEmpty(step.Variable))
        {
            _variables[step.Variable] = result.Data ?? string.Empty;
        }

        return OperationResult.Ok($"読み取り完了: {result.Data}");
    }

    private async Task<OperationResult> ExecuteWaitAsync(string process, Step step)
    {
        var selector = BuildSelector(step);
        if (selector == null)
        {
            return OperationResult.Fail("wait には selector / name / automationId のいずれかが必要です");
        }
        var timeout = TimeSpan.FromSeconds(step.Timeout > 0 ? step.Timeout : 10);
        return await _automationService.WaitForElementAsync(process, selector, timeout);
    }

    private async Task<OperationResult> ExecuteScreenshotAsync(string process, Step step)
    {
        if (string.IsNullOrWhiteSpace(step.Output))
        {
            return OperationResult.Fail("screenshot には output が必要です");
        }
        var output = ExpandVariables(step.Output);
        return await _automationService.CaptureScreenshotAsync(process, output);
    }

    private OperationResult ExecuteEcho(Step step)
    {
        var message = ExpandVariables(step.Message ?? string.Empty);
        Console.WriteLine(message);
        return OperationResult.Ok($"echo: {message}");
    }

    /// <summary>
    /// ステップの要素指定からセレクタ文字列を生成する
    /// </summary>
    private string? BuildSelector(Step step)
    {
        if (!string.IsNullOrWhiteSpace(step.Selector))
        {
            return ExpandVariables(step.Selector);
        }
        if (!string.IsNullOrWhiteSpace(step.AutomationId))
        {
            return $"#{ExpandVariables(step.AutomationId)}";
        }
        if (!string.IsNullOrWhiteSpace(step.Name))
        {
            return $"Button[@name='{ExpandVariables(step.Name)}']";
        }
        return null;
    }

    /// <summary>
    /// {{varName}} 形式の変数を展開する
    /// </summary>
    private string ExpandVariables(string input)
    {
        return Regex.Replace(input, @"\{\{(\w+)\}\}", match =>
        {
            var varName = match.Groups[1].Value;
            return _variables.TryGetValue(varName, out var value) ? value : match.Value;
        });
    }

    private static Script ParseYaml(string yaml)
    {
        var deserializer = new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();

        return deserializer.Deserialize<Script>(yaml);
    }
}

/// <summary>
/// スクリプト実行結果
/// </summary>
public class ScriptResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public string? ErrorDetails { get; set; }
    public IReadOnlyDictionary<string, string>? Variables { get; set; }

    public static ScriptResult Ok(string scriptName, Dictionary<string, string> variables)
    {
        return new ScriptResult
        {
            Success = true,
            Message = $"スクリプト '{scriptName}' が正常に完了しました",
            Variables = variables
        };
    }

    public static ScriptResult Fail(string message, string? errorDetails = null)
    {
        return new ScriptResult
        {
            Success = false,
            Message = message,
            ErrorDetails = errorDetails
        };
    }
}
