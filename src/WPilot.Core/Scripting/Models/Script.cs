namespace WPilot.Core.Scripting.Models;

/// <summary>
/// YAMLスクリプト全体
/// </summary>
public class Script
{
    /// <summary>スクリプト名</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>対象プロセス名またはID</summary>
    public string Process { get; set; } = string.Empty;

    /// <summary>変数定義</summary>
    public Dictionary<string, string> Variables { get; set; } = new();

    /// <summary>実行ステップ一覧</summary>
    public List<Step> Steps { get; set; } = new();
}
