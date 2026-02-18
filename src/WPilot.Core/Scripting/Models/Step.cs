namespace WPilot.Core.Scripting.Models;

/// <summary>
/// スクリプトの1ステップ
/// </summary>
public class Step
{
    /// <summary>
    /// 実行アクション種別。
    /// click / type / read / wait / screenshot / echo
    /// </summary>
    public string Action { get; set; } = string.Empty;

    // ─── 要素指定（click / type / read / wait 共通） ─────────

    /// <summary>セレクタ文字列（XPath または プロパティ形式）</summary>
    public string? Selector { get; set; }

    /// <summary>要素名（Name プロパティ）</summary>
    public string? Name { get; set; }

    /// <summary>AutomationId</summary>
    public string? AutomationId { get; set; }

    // ─── type ────────────────────────────────────────────────

    /// <summary>入力テキスト（type アクション）</summary>
    public string? Text { get; set; }

    /// <summary>入力前にフィールドをクリアするか（type アクション）</summary>
    public bool Clear { get; set; }

    // ─── read ────────────────────────────────────────────────

    /// <summary>読み取った値を格納する変数名（read アクション）</summary>
    public string? Variable { get; set; }

    // ─── wait ────────────────────────────────────────────────

    /// <summary>タイムアウト秒数（wait アクション、デフォルト: 10）</summary>
    public int Timeout { get; set; } = 10;

    // ─── screenshot ──────────────────────────────────────────

    /// <summary>保存先パス（screenshot アクション）</summary>
    public string? Output { get; set; }

    // ─── echo ────────────────────────────────────────────────

    /// <summary>出力メッセージ（echo アクション）</summary>
    public string? Message { get; set; }
}
