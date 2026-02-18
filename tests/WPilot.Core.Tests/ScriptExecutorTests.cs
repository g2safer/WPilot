using Moq;
using WPilot.Core.Models;
using WPilot.Core.Scripting;
using WPilot.Core.Scripting.Models;
using WPilot.Core.Services;

namespace WPilot.Core.Tests;

public class ScriptExecutorTests
{
    private readonly Mock<IAutomationService> _mockService;
    private readonly ScriptExecutor _executor;

    public ScriptExecutorTests()
    {
        _mockService = new Mock<IAutomationService>();
        _executor = new ScriptExecutor(_mockService.Object);
    }

    // ─── 基本動作 ─────────────────────────────────────────────

    [Fact]
    public async Task ExecuteAsync_EmptySteps_ReturnsSuccess()
    {
        var script = new Script { Name = "空スクリプト", Process = "notepad" };

        var result = await _executor.ExecuteAsync(script);

        Assert.True(result.Success);
        Assert.Contains("空スクリプト", result.Message);
    }

    [Fact]
    public async Task ExecuteAsync_MissingProcess_ReturnsFail()
    {
        var script = new Script { Name = "テスト", Process = "" };

        var result = await _executor.ExecuteAsync(script);

        Assert.False(result.Success);
        Assert.Contains("process", result.Message);
    }

    // ─── click アクション ─────────────────────────────────────

    [Fact]
    public async Task ExecuteAsync_ClickWithAutomationId_CallsClickAsync()
    {
        _mockService
            .Setup(s => s.ClickAsync("notepad", "#okButton"))
            .ReturnsAsync(OperationResult.Ok("クリック完了"));

        var script = new Script
        {
            Name = "クリックテスト",
            Process = "notepad",
            Steps = [new Step { Action = "click", AutomationId = "okButton" }]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.True(result.Success);
        _mockService.Verify(s => s.ClickAsync("notepad", "#okButton"), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_ClickWithName_BuildsCorrectSelector()
    {
        _mockService
            .Setup(s => s.ClickAsync("notepad", "Button[@name='OK']"))
            .ReturnsAsync(OperationResult.Ok("クリック完了"));

        var script = new Script
        {
            Name = "テスト",
            Process = "notepad",
            Steps = [new Step { Action = "click", Name = "OK" }]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.True(result.Success);
        _mockService.Verify(s => s.ClickAsync("notepad", "Button[@name='OK']"), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_ClickWithSelector_UsesRawSelector()
    {
        _mockService
            .Setup(s => s.ClickAsync("notepad", "//Button[@Name='OK']"))
            .ReturnsAsync(OperationResult.Ok("クリック完了"));

        var script = new Script
        {
            Name = "テスト",
            Process = "notepad",
            Steps = [new Step { Action = "click", Selector = "//Button[@Name='OK']" }]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.True(result.Success);
    }

    [Fact]
    public async Task ExecuteAsync_ClickWithNoSelector_ReturnsFail()
    {
        var script = new Script
        {
            Name = "テスト",
            Process = "notepad",
            Steps = [new Step { Action = "click" }]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.False(result.Success);
        Assert.Contains("selector", result.Message);
    }

    [Fact]
    public async Task ExecuteAsync_ClickFails_StopsExecution()
    {
        _mockService
            .Setup(s => s.ClickAsync("notepad", "#btn1"))
            .ReturnsAsync(OperationResult.Fail("要素が見つかりません"));

        var script = new Script
        {
            Name = "テスト",
            Process = "notepad",
            Steps =
            [
                new Step { Action = "click", AutomationId = "btn1" },
                new Step { Action = "click", AutomationId = "btn2" }  // 実行されないはず
            ]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.False(result.Success);
        _mockService.Verify(s => s.ClickAsync("notepad", "#btn2"), Times.Never);
    }

    // ─── type アクション ──────────────────────────────────────

    [Fact]
    public async Task ExecuteAsync_TypeWithText_CallsTypeTextAsync()
    {
        _mockService
            .Setup(s => s.TypeTextAsync("notepad", "#input", "hello", false))
            .ReturnsAsync(OperationResult.Ok("入力完了"));

        var script = new Script
        {
            Name = "テスト",
            Process = "notepad",
            Steps = [new Step { Action = "type", AutomationId = "input", Text = "hello" }]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.True(result.Success);
        _mockService.Verify(s => s.TypeTextAsync("notepad", "#input", "hello", false), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_TypeWithClear_PassesClearFlagTrue()
    {
        _mockService
            .Setup(s => s.TypeTextAsync("notepad", "#input", "world", true))
            .ReturnsAsync(OperationResult.Ok("入力完了"));

        var script = new Script
        {
            Name = "テスト",
            Process = "notepad",
            Steps = [new Step { Action = "type", AutomationId = "input", Text = "world", Clear = true }]
        };

        await _executor.ExecuteAsync(script);

        _mockService.Verify(s => s.TypeTextAsync("notepad", "#input", "world", true), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_TypeWithNoText_ReturnsFail()
    {
        var script = new Script
        {
            Name = "テスト",
            Process = "notepad",
            Steps = [new Step { Action = "type", AutomationId = "input" }]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.False(result.Success);
        Assert.Contains("text", result.Message);
    }

    // ─── read アクション ──────────────────────────────────────

    [Fact]
    public async Task ExecuteAsync_ReadWithVariable_StoresValueInVariables()
    {
        _mockService
            .Setup(s => s.ReadTextAsync("calc", "#result"))
            .ReturnsAsync(OperationResult<string>.Ok("42"));

        var script = new Script
        {
            Name = "テスト",
            Process = "calc",
            Steps = [new Step { Action = "read", AutomationId = "result", Variable = "myVar" }]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.True(result.Success);
        Assert.Equal("42", result.Variables!["myVar"]);
    }

    [Fact]
    public async Task ExecuteAsync_ReadWithoutVariable_DoesNotFail()
    {
        _mockService
            .Setup(s => s.ReadTextAsync("calc", "#result"))
            .ReturnsAsync(OperationResult<string>.Ok("42"));

        var script = new Script
        {
            Name = "テスト",
            Process = "calc",
            Steps = [new Step { Action = "read", AutomationId = "result" }]  // variable なし
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.True(result.Success);
    }

    // ─── screenshot アクション ────────────────────────────────

    [Fact]
    public async Task ExecuteAsync_Screenshot_CallsCaptureScreenshotAsync()
    {
        _mockService
            .Setup(s => s.CaptureScreenshotAsync("app", "./out.png"))
            .ReturnsAsync(OperationResult.Ok("保存完了"));

        var script = new Script
        {
            Name = "テスト",
            Process = "app",
            Steps = [new Step { Action = "screenshot", Output = "./out.png" }]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.True(result.Success);
        _mockService.Verify(s => s.CaptureScreenshotAsync("app", "./out.png"), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_ScreenshotWithNoOutput_ReturnsFail()
    {
        var script = new Script
        {
            Name = "テスト",
            Process = "app",
            Steps = [new Step { Action = "screenshot" }]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.False(result.Success);
        Assert.Contains("output", result.Message);
    }

    // ─── echo アクション ──────────────────────────────────────

    [Fact]
    public async Task ExecuteAsync_Echo_ReturnsSuccess()
    {
        var script = new Script
        {
            Name = "テスト",
            Process = "app",
            Steps = [new Step { Action = "echo", Message = "こんにちは" }]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.True(result.Success);
    }

    // ─── 変数展開 ─────────────────────────────────────────────

    [Fact]
    public async Task ExecuteAsync_VariableExpansion_ExpandsInSelector()
    {
        _mockService
            .Setup(s => s.ClickAsync("app", "#submitBtn"))
            .ReturnsAsync(OperationResult.Ok("クリック完了"));

        var script = new Script
        {
            Name = "テスト",
            Process = "app",
            Variables = new Dictionary<string, string> { ["btnId"] = "submitBtn" },
            Steps = [new Step { Action = "click", AutomationId = "{{btnId}}" }]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.True(result.Success);
        _mockService.Verify(s => s.ClickAsync("app", "#submitBtn"), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_VariableExpansion_ExpandsReadResultInText()
    {
        _mockService
            .Setup(s => s.ReadTextAsync("app", "#source"))
            .ReturnsAsync(OperationResult<string>.Ok("world"));
        _mockService
            .Setup(s => s.TypeTextAsync("app", "#target", "hello world", false))
            .ReturnsAsync(OperationResult.Ok("入力完了"));

        var script = new Script
        {
            Name = "テスト",
            Process = "app",
            Steps =
            [
                new Step { Action = "read",  AutomationId = "source", Variable = "val" },
                new Step { Action = "type",  AutomationId = "target", Text = "hello {{val}}" }
            ]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.True(result.Success);
        _mockService.Verify(s => s.TypeTextAsync("app", "#target", "hello world", false), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_UndefinedVariable_KeepsPlaceholder()
    {
        _mockService
            .Setup(s => s.ClickAsync("app", "#{{undefined}}"))
            .ReturnsAsync(OperationResult.Ok("クリック完了"));

        var script = new Script
        {
            Name = "テスト",
            Process = "app",
            Steps = [new Step { Action = "click", AutomationId = "{{undefined}}" }]
        };

        // 未定義変数はそのままプレースホルダーが残る
        await _executor.ExecuteAsync(script);

        _mockService.Verify(s => s.ClickAsync("app", "#{{undefined}}"), Times.Once);
    }

    // ─── 不明アクション ───────────────────────────────────────

    [Fact]
    public async Task ExecuteAsync_UnknownAction_ReturnsFail()
    {
        var script = new Script
        {
            Name = "テスト",
            Process = "app",
            Steps = [new Step { Action = "unknownAction" }]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.False(result.Success);
        Assert.Contains("unknownAction", result.Message);
    }

    // ─── wait アクション ──────────────────────────────────────

    [Fact]
    public async Task ExecuteAsync_Wait_CallsWaitForElementAsync()
    {
        _mockService
            .Setup(s => s.WaitForElementAsync("app", "#btn", TimeSpan.FromSeconds(15)))
            .ReturnsAsync(OperationResult.Ok("要素が見つかりました"));

        var script = new Script
        {
            Name = "テスト",
            Process = "app",
            Steps = [new Step { Action = "wait", AutomationId = "btn", Timeout = 15 }]
        };

        var result = await _executor.ExecuteAsync(script);

        Assert.True(result.Success);
        _mockService.Verify(
            s => s.WaitForElementAsync("app", "#btn", TimeSpan.FromSeconds(15)),
            Times.Once);
    }

    // ─── RunAsync（ファイルなし） ─────────────────────────────

    [Fact]
    public async Task RunAsync_FileNotFound_ReturnsFail()
    {
        var result = await _executor.RunAsync("./nonexistent.yaml");

        Assert.False(result.Success);
        Assert.Contains("nonexistent.yaml", result.Message);
    }
}
