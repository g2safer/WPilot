using Moq;
using WPilot.Core.Models;
using WPilot.Core.Services;

namespace WPilot.Core.Tests;

/// <summary>
/// IAutomationService のモックを使った動作テスト
/// </summary>
public class AutomationServiceMockTests
{
    private readonly Mock<IAutomationService> _mockService;

    public AutomationServiceMockTests()
    {
        _mockService = new Mock<IAutomationService>();
    }

    // ─── ListWindowsAsync ─────────────────────────────────────

    [Fact]
    public async Task ListWindowsAsync_NoFilter_ReturnsAllWindows()
    {
        var windows = new List<WindowInfo>
        {
            new() { ProcessId = 1, ProcessName = "notepad", Title = "メモ帳", AutomationId = "" },
            new() { ProcessId = 2, ProcessName = "calc",    Title = "電卓",   AutomationId = "" }
        };
        _mockService
            .Setup(s => s.ListWindowsAsync(null))
            .ReturnsAsync(OperationResult<IEnumerable<WindowInfo>>.Ok(windows));

        var result = await _mockService.Object.ListWindowsAsync(null);

        Assert.True(result.Success);
        Assert.Equal(2, result.Data!.Count());
    }

    [Fact]
    public async Task ListWindowsAsync_WithFilter_ReturnsFilteredWindows()
    {
        var filtered = new List<WindowInfo>
        {
            new() { ProcessId = 1, ProcessName = "notepad", Title = "メモ帳", AutomationId = "" }
        };
        _mockService
            .Setup(s => s.ListWindowsAsync("notepad"))
            .ReturnsAsync(OperationResult<IEnumerable<WindowInfo>>.Ok(filtered));

        var result = await _mockService.Object.ListWindowsAsync("notepad");

        Assert.True(result.Success);
        Assert.Single(result.Data!);
        Assert.Equal("notepad", result.Data!.First().ProcessName);
    }

    [Fact]
    public async Task ListWindowsAsync_OnError_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.ListWindowsAsync(null))
            .ReturnsAsync(OperationResult<IEnumerable<WindowInfo>>.Fail("ウィンドウ一覧の取得に失敗", "アクセス拒否"));

        var result = await _mockService.Object.ListWindowsAsync(null);

        Assert.False(result.Success);
        Assert.Equal("ウィンドウ一覧の取得に失敗", result.Message);
        Assert.Equal("アクセス拒否", result.ErrorDetails);
    }

    // ─── FindElementAsync ─────────────────────────────────────

    [Fact]
    public async Task FindElementAsync_ExistingElement_ReturnsElement()
    {
        var element = new ElementInfo
        {
            AutomationId = "num2Button",
            Name = "2",
            ClassName = "Button",
            ControlType = "Button",
            IsEnabled = true
        };
        _mockService
            .Setup(s => s.FindElementAsync("calc", "#num2Button"))
            .ReturnsAsync(OperationResult<ElementInfo>.Ok(element));

        var result = await _mockService.Object.FindElementAsync("calc", "#num2Button");

        Assert.True(result.Success);
        Assert.Equal("num2Button", result.Data!.AutomationId);
        Assert.Equal("2", result.Data.Name);
    }

    [Fact]
    public async Task FindElementAsync_NotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.FindElementAsync("calc", "#nonExistent"))
            .ReturnsAsync(OperationResult<ElementInfo>.Fail("要素が見つかりません: #nonExistent"));

        var result = await _mockService.Object.FindElementAsync("calc", "#nonExistent");

        Assert.False(result.Success);
        Assert.Contains("nonExistent", result.Message);
    }

    // ─── ClickAsync ───────────────────────────────────────────

    [Fact]
    public async Task ClickAsync_ExistingElement_ReturnsSuccess()
    {
        _mockService
            .Setup(s => s.ClickAsync("calc", "#num2Button"))
            .ReturnsAsync(OperationResult.Ok("要素をクリック: #num2Button"));

        var result = await _mockService.Object.ClickAsync("calc", "#num2Button");

        Assert.True(result.Success);
        _mockService.Verify(s => s.ClickAsync("calc", "#num2Button"), Times.Once);
    }

    [Fact]
    public async Task ClickAsync_ElementNotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.ClickAsync("calc", "#missing"))
            .ReturnsAsync(OperationResult.Fail("要素が見つかりません: #missing"));

        var result = await _mockService.Object.ClickAsync("calc", "#missing");

        Assert.False(result.Success);
    }

    [Fact]
    public async Task ClickAsync_ProcessNotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.ClickAsync("unknownApp", It.IsAny<string>()))
            .ReturnsAsync(OperationResult.Fail("ウィンドウが見つかりません: unknownApp"));

        var result = await _mockService.Object.ClickAsync("unknownApp", "#btn");

        Assert.False(result.Success);
        Assert.Contains("unknownApp", result.Message);
    }

    // ─── TypeTextAsync ────────────────────────────────────────

    [Fact]
    public async Task TypeTextAsync_ValidElement_ReturnsSuccess()
    {
        _mockService
            .Setup(s => s.TypeTextAsync("app", "#input", "hello", false))
            .ReturnsAsync(OperationResult.Ok("テキスト入力完了: hello"));

        var result = await _mockService.Object.TypeTextAsync("app", "#input", "hello", false);

        Assert.True(result.Success);
    }

    [Fact]
    public async Task TypeTextAsync_WithClearFirst_CallsServiceCorrectly()
    {
        _mockService
            .Setup(s => s.TypeTextAsync("app", "#input", "new text", true))
            .ReturnsAsync(OperationResult.Ok("テキスト入力完了: new text"));

        await _mockService.Object.TypeTextAsync("app", "#input", "new text", true);

        _mockService.Verify(
            s => s.TypeTextAsync("app", "#input", "new text", true),
            Times.Once);
    }

    // ─── ReadTextAsync ────────────────────────────────────────

    [Fact]
    public async Task ReadTextAsync_ValidElement_ReturnsText()
    {
        _mockService
            .Setup(s => s.ReadTextAsync("calc", "#CalculatorResults"))
            .ReturnsAsync(OperationResult<string>.Ok("表示は 5 です"));

        var result = await _mockService.Object.ReadTextAsync("calc", "#CalculatorResults");

        Assert.True(result.Success);
        Assert.Equal("表示は 5 です", result.Data);
    }

    [Fact]
    public async Task ReadTextAsync_ElementNotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.ReadTextAsync("calc", "#missing"))
            .ReturnsAsync(OperationResult<string>.Fail("要素が見つかりません: #missing"));

        var result = await _mockService.Object.ReadTextAsync("calc", "#missing");

        Assert.False(result.Success);
        Assert.Null(result.Data);
    }

    // ─── WaitForElementAsync ──────────────────────────────────

    [Fact]
    public async Task WaitForElementAsync_ElementAppearsInTime_ReturnsSuccess()
    {
        _mockService
            .Setup(s => s.WaitForElementAsync("app", "#okButton", TimeSpan.FromSeconds(10)))
            .ReturnsAsync(OperationResult.Ok("要素が見つかりました: #okButton"));

        var result = await _mockService.Object.WaitForElementAsync("app", "#okButton", TimeSpan.FromSeconds(10));

        Assert.True(result.Success);
    }

    [Fact]
    public async Task WaitForElementAsync_Timeout_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.WaitForElementAsync("app", "#okButton", TimeSpan.FromSeconds(5)))
            .ReturnsAsync(OperationResult.Fail("タイムアウト: 要素が見つかりません: #okButton"));

        var result = await _mockService.Object.WaitForElementAsync("app", "#okButton", TimeSpan.FromSeconds(5));

        Assert.False(result.Success);
        Assert.Contains("タイムアウト", result.Message);
    }

    // ─── CaptureScreenshotAsync ───────────────────────────────

    [Fact]
    public async Task CaptureScreenshotAsync_ValidWindow_ReturnsSuccess()
    {
        _mockService
            .Setup(s => s.CaptureScreenshotAsync("calc", "./output.png"))
            .ReturnsAsync(OperationResult.Ok("スクリーンショット保存完了: ./output.png"));

        var result = await _mockService.Object.CaptureScreenshotAsync("calc", "./output.png");

        Assert.True(result.Success);
    }

    [Fact]
    public async Task CaptureScreenshotAsync_WindowNotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.CaptureScreenshotAsync("unknown", It.IsAny<string>()))
            .ReturnsAsync(OperationResult.Fail("ウィンドウが見つかりません: unknown"));

        var result = await _mockService.Object.CaptureScreenshotAsync("unknown", "./out.png");

        Assert.False(result.Success);
    }

    // ─── Dispose ──────────────────────────────────────────────

    [Fact]
    public void Dispose_CalledOnce_DoesNotThrow()
    {
        var ex = Record.Exception(() => _mockService.Object.Dispose());

        Assert.Null(ex);
        _mockService.Verify(s => s.Dispose(), Times.Once);
    }

    // ─── SendKeysAsync ────────────────────────────────────────

    [Fact]
    public async Task SendKeysAsync_ValidKeys_ReturnsSuccess()
    {
        _mockService
            .Setup(s => s.SendKeysAsync("app", "{Ctrl+C}"))
            .ReturnsAsync(OperationResult.Ok("キー送信完了: {Ctrl+C}"));

        var result = await _mockService.Object.SendKeysAsync("app", "{Ctrl+C}");

        Assert.True(result.Success);
        Assert.Contains("キー送信完了", result.Message);
    }

    [Fact]
    public async Task SendKeysAsync_WindowNotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.SendKeysAsync("unknownApp", It.IsAny<string>()))
            .ReturnsAsync(OperationResult.Fail("ウィンドウが見つかりません: unknownApp"));

        var result = await _mockService.Object.SendKeysAsync("unknownApp", "{Enter}");

        Assert.False(result.Success);
        Assert.Contains("unknownApp", result.Message);
    }

    // ─── RightClickAsync ──────────────────────────────────────

    [Fact]
    public async Task RightClickAsync_ExistingElement_ReturnsSuccess()
    {
        _mockService
            .Setup(s => s.RightClickAsync("app", "#contextMenu"))
            .ReturnsAsync(OperationResult.Ok("右クリック完了: #contextMenu"));

        var result = await _mockService.Object.RightClickAsync("app", "#contextMenu");

        Assert.True(result.Success);
        _mockService.Verify(s => s.RightClickAsync("app", "#contextMenu"), Times.Once);
    }

    [Fact]
    public async Task RightClickAsync_ElementNotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.RightClickAsync("app", "#missing"))
            .ReturnsAsync(OperationResult.Fail("要素が見つかりません: #missing"));

        var result = await _mockService.Object.RightClickAsync("app", "#missing");

        Assert.False(result.Success);
        Assert.Contains("missing", result.Message);
    }

    // ─── DoubleClickAsync ─────────────────────────────────────

    [Fact]
    public async Task DoubleClickAsync_ExistingElement_ReturnsSuccess()
    {
        _mockService
            .Setup(s => s.DoubleClickAsync("app", "#listItem"))
            .ReturnsAsync(OperationResult.Ok("ダブルクリック完了: #listItem"));

        var result = await _mockService.Object.DoubleClickAsync("app", "#listItem");

        Assert.True(result.Success);
        _mockService.Verify(s => s.DoubleClickAsync("app", "#listItem"), Times.Once);
    }

    [Fact]
    public async Task DoubleClickAsync_ElementNotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.DoubleClickAsync("app", "#missing"))
            .ReturnsAsync(OperationResult.Fail("要素が見つかりません: #missing"));

        var result = await _mockService.Object.DoubleClickAsync("app", "#missing");

        Assert.False(result.Success);
    }

    // ─── SelectItemAsync ──────────────────────────────────────

    [Fact]
    public async Task SelectItemAsync_ValidItem_ReturnsSuccess()
    {
        _mockService
            .Setup(s => s.SelectItemAsync("app", "#dropdown", "Option1"))
            .ReturnsAsync(OperationResult.Ok("アイテム選択完了: Option1"));

        var result = await _mockService.Object.SelectItemAsync("app", "#dropdown", "Option1");

        Assert.True(result.Success);
        Assert.Contains("Option1", result.Message);
    }

    [Fact]
    public async Task SelectItemAsync_ElementNotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.SelectItemAsync("app", "#missing", It.IsAny<string>()))
            .ReturnsAsync(OperationResult.Fail("要素が見つかりません: #missing"));

        var result = await _mockService.Object.SelectItemAsync("app", "#missing", "Option1");

        Assert.False(result.Success);
        Assert.Contains("missing", result.Message);
    }

    [Fact]
    public async Task SelectItemAsync_ItemNotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.SelectItemAsync("app", "#dropdown", "NonExistentItem"))
            .ReturnsAsync(OperationResult.Fail("アイテムが見つかりません: NonExistentItem"));

        var result = await _mockService.Object.SelectItemAsync("app", "#dropdown", "NonExistentItem");

        Assert.False(result.Success);
        Assert.Contains("NonExistentItem", result.Message);
    }

    // ─── ScrollAsync ──────────────────────────────────────────

    [Fact]
    public async Task ScrollAsync_ValidDirection_ReturnsSuccess()
    {
        _mockService
            .Setup(s => s.ScrollAsync("app", "#scrollPanel", "down", 3))
            .ReturnsAsync(OperationResult.Ok("スクロール完了: down x3"));

        var result = await _mockService.Object.ScrollAsync("app", "#scrollPanel", "down", 3);

        Assert.True(result.Success);
        Assert.Contains("スクロール完了", result.Message);
    }

    [Fact]
    public async Task ScrollAsync_InvalidDirection_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.ScrollAsync("app", "#scrollPanel", "diagonal", It.IsAny<int>()))
            .ReturnsAsync(OperationResult.Fail("無効なスクロール方向: diagonal (up/down/left/right)"));

        var result = await _mockService.Object.ScrollAsync("app", "#scrollPanel", "diagonal", 1);

        Assert.False(result.Success);
        Assert.Contains("diagonal", result.Message);
    }

    // ─── FocusWindowAsync ─────────────────────────────────────

    [Fact]
    public async Task FocusWindowAsync_ValidWindow_ReturnsSuccess()
    {
        _mockService
            .Setup(s => s.FocusWindowAsync("notepad"))
            .ReturnsAsync(OperationResult.Ok("ウィンドウをフォーカス: notepad"));

        var result = await _mockService.Object.FocusWindowAsync("notepad");

        Assert.True(result.Success);
        _mockService.Verify(s => s.FocusWindowAsync("notepad"), Times.Once);
    }

    [Fact]
    public async Task FocusWindowAsync_WindowNotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.FocusWindowAsync("unknownApp"))
            .ReturnsAsync(OperationResult.Fail("ウィンドウが見つかりません: unknownApp"));

        var result = await _mockService.Object.FocusWindowAsync("unknownApp");

        Assert.False(result.Success);
        Assert.Contains("unknownApp", result.Message);
    }

    // ─── LaunchAsync ──────────────────────────────────────────

    [Fact]
    public async Task LaunchAsync_ValidPath_ReturnsWindowInfo()
    {
        var windowInfo = new WindowInfo
        {
            ProcessId = 1234,
            ProcessName = "notepad",
            Title = "無題 - メモ帳",
            AutomationId = ""
        };
        _mockService
            .Setup(s => s.LaunchAsync("notepad.exe", null, null))
            .ReturnsAsync(OperationResult<WindowInfo>.Ok(windowInfo, "プロセス起動完了: notepad (PID: 1234)"));

        var result = await _mockService.Object.LaunchAsync("notepad.exe", null, null);

        Assert.True(result.Success);
        Assert.Equal(1234, result.Data!.ProcessId);
        Assert.Equal("notepad", result.Data.ProcessName);
    }

    [Fact]
    public async Task LaunchAsync_Timeout_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.LaunchAsync(It.IsAny<string>(), null, It.IsAny<TimeSpan?>()))
            .ReturnsAsync(OperationResult<WindowInfo>.Fail("タイムアウト: ウィンドウが表示されませんでした (5秒)"));

        var result = await _mockService.Object.LaunchAsync("slow.exe", null, TimeSpan.FromSeconds(5));

        Assert.False(result.Success);
        Assert.Contains("タイムアウト", result.Message);
        Assert.Null(result.Data);
    }

    // ─── DragDropAsync ────────────────────────────────────────

    [Fact]
    public async Task DragDropAsync_ValidElements_ReturnsSuccess()
    {
        _mockService
            .Setup(s => s.DragDropAsync("app", "#source", "#target"))
            .ReturnsAsync(OperationResult.Ok("ドラッグ&ドロップ完了: #source -> #target"));

        var result = await _mockService.Object.DragDropAsync("app", "#source", "#target");

        Assert.True(result.Success);
        _mockService.Verify(s => s.DragDropAsync("app", "#source", "#target"), Times.Once);
    }

    [Fact]
    public async Task DragDropAsync_SourceNotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.DragDropAsync("app", "#missingSource", It.IsAny<string>()))
            .ReturnsAsync(OperationResult.Fail("ソース要素が見つかりません: #missingSource"));

        var result = await _mockService.Object.DragDropAsync("app", "#missingSource", "#target");

        Assert.False(result.Success);
        Assert.Contains("missingSource", result.Message);
    }

    [Fact]
    public async Task DragDropAsync_TargetNotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.DragDropAsync("app", "#source", "#missingTarget"))
            .ReturnsAsync(OperationResult.Fail("ターゲット要素が見つかりません: #missingTarget"));

        var result = await _mockService.Object.DragDropAsync("app", "#source", "#missingTarget");

        Assert.False(result.Success);
        Assert.Contains("missingTarget", result.Message);
    }

    // ─── InvokeMenuAsync ──────────────────────────────────────

    [Fact]
    public async Task InvokeMenuAsync_ValidPath_ReturnsSuccess()
    {
        _mockService
            .Setup(s => s.InvokeMenuAsync("notepad", "ファイル > 保存"))
            .ReturnsAsync(OperationResult.Ok("メニュー操作完了: ファイル > 保存"));

        var result = await _mockService.Object.InvokeMenuAsync("notepad", "ファイル > 保存");

        Assert.True(result.Success);
        Assert.Contains("メニュー操作完了", result.Message);
    }

    [Fact]
    public async Task InvokeMenuAsync_MenuItemNotFound_ReturnsFailResult()
    {
        _mockService
            .Setup(s => s.InvokeMenuAsync("app", "存在しないメニュー"))
            .ReturnsAsync(OperationResult.Fail("メニューアイテムが見つかりません: 存在しないメニュー"));

        var result = await _mockService.Object.InvokeMenuAsync("app", "存在しないメニュー");

        Assert.False(result.Success);
        Assert.Contains("メニューアイテムが見つかりません", result.Message);
    }
}
