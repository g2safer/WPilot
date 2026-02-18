using WPilot.Core.Models;

namespace WPilot.Core.Services;

/// <summary>
/// UI自動化サービスのインターフェース
/// </summary>
public interface IAutomationService : IDisposable
{
    /// <summary>
    /// ウィンドウ一覧を取得
    /// </summary>
    Task<OperationResult<IEnumerable<WindowInfo>>> ListWindowsAsync(string? processNameFilter = null);

    /// <summary>
    /// 指定プロセスのメインウィンドウを取得
    /// </summary>
    Task<OperationResult<WindowInfo>> GetMainWindowAsync(string processNameOrId);

    /// <summary>
    /// UI要素ツリーを取得
    /// </summary>
    Task<OperationResult<ElementInfo>> InspectElementsAsync(string processNameOrId, int maxDepth = 3);

    /// <summary>
    /// 要素を検索
    /// </summary>
    Task<OperationResult<ElementInfo>> FindElementAsync(string processNameOrId, string selector);

    /// <summary>
    /// 要素をクリック
    /// </summary>
    Task<OperationResult> ClickAsync(string processNameOrId, string selector);

    /// <summary>
    /// 要素にテキストを入力
    /// </summary>
    Task<OperationResult> TypeTextAsync(string processNameOrId, string selector, string text, bool clearFirst = false);

    /// <summary>
    /// 要素のテキスト/値を読み取り
    /// </summary>
    Task<OperationResult<string>> ReadTextAsync(string processNameOrId, string selector);

    /// <summary>
    /// 要素が表示されるまで待機
    /// </summary>
    Task<OperationResult> WaitForElementAsync(string processNameOrId, string selector, TimeSpan timeout);

    /// <summary>
    /// スクリーンショットを取得
    /// </summary>
    Task<OperationResult> CaptureScreenshotAsync(string processNameOrId, string outputPath);
}
