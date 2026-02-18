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
}
