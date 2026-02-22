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

    /// <summary>
    /// キーボードショートカットを送信
    /// </summary>
    Task<OperationResult> SendKeysAsync(string processNameOrId, string keys);

    /// <summary>
    /// 要素を右クリック
    /// </summary>
    Task<OperationResult> RightClickAsync(string processNameOrId, string selector);

    /// <summary>
    /// 要素をダブルクリック
    /// </summary>
    Task<OperationResult> DoubleClickAsync(string processNameOrId, string selector);

    /// <summary>
    /// コンボボックス/リストボックスのアイテムを選択
    /// </summary>
    Task<OperationResult> SelectItemAsync(string processNameOrId, string selector, string itemText);

    /// <summary>
    /// スクロール操作
    /// </summary>
    Task<OperationResult> ScrollAsync(string processNameOrId, string selector, string direction, int amount = 1);

    /// <summary>
    /// ウィンドウにフォーカスを設定（最前面化）
    /// </summary>
    Task<OperationResult> FocusWindowAsync(string processNameOrId);

    /// <summary>
    /// プロセスを起動してウィンドウが表示されるまで待機
    /// </summary>
    Task<OperationResult<WindowInfo>> LaunchAsync(string executablePath, string? arguments = null, TimeSpan? waitTimeout = null);

    /// <summary>
    /// ドラッグ&ドロップ操作
    /// </summary>
    Task<OperationResult> DragDropAsync(string processNameOrId, string sourceSelector, string targetSelector);

    /// <summary>
    /// メニュー操作（例: "ファイル > 開く"）
    /// </summary>
    Task<OperationResult> InvokeMenuAsync(string processNameOrId, string menuPath);
}
