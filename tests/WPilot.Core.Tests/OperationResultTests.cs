using WPilot.Core.Models;

namespace WPilot.Core.Tests;

public class OperationResultTests
{
    // ─── OperationResult (非ジェネリック) ────────────────────

    [Fact]
    public void Ok_WithMessage_SuccessIsTrue()
    {
        var result = OperationResult.Ok("完了");

        Assert.True(result.Success);
        Assert.Equal("完了", result.Message);
        Assert.Null(result.ErrorDetails);
    }

    [Fact]
    public void Ok_WithoutArgs_SuccessIsTrue()
    {
        var result = OperationResult.Ok();

        Assert.True(result.Success);
        Assert.Null(result.Message);
    }

    [Fact]
    public void Fail_WithMessage_SuccessIsFalse()
    {
        var result = OperationResult.Fail("エラーが発生しました");

        Assert.False(result.Success);
        Assert.Equal("エラーが発生しました", result.Message);
    }

    [Fact]
    public void Fail_WithDetails_ErrorDetailsSet()
    {
        var result = OperationResult.Fail("エラー", "スタックトレース");

        Assert.False(result.Success);
        Assert.Equal("エラー", result.Message);
        Assert.Equal("スタックトレース", result.ErrorDetails);
    }

    [Fact]
    public void Fail_WithoutDetails_ErrorDetailsIsNull()
    {
        var result = OperationResult.Fail("エラー");

        Assert.Null(result.ErrorDetails);
    }

    // ─── OperationResult<T> (ジェネリック) ───────────────────

    [Fact]
    public void Generic_Ok_WithData_SuccessIsTrue()
    {
        var result = OperationResult<string>.Ok("結果データ");

        Assert.True(result.Success);
        Assert.Equal("結果データ", result.Data);
    }

    [Fact]
    public void Generic_Ok_WithDataAndMessage_BothSet()
    {
        var result = OperationResult<int>.Ok(42, "取得完了");

        Assert.True(result.Success);
        Assert.Equal(42, result.Data);
        Assert.Equal("取得完了", result.Message);
    }

    [Fact]
    public void Generic_Fail_SuccessIsFalse_DataIsDefault()
    {
        var result = OperationResult<string>.Fail("エラー");

        Assert.False(result.Success);
        Assert.Null(result.Data);
    }

    [Fact]
    public void Generic_Fail_WithDetails_ErrorDetailsSet()
    {
        var result = OperationResult<int>.Fail("エラー", "詳細");

        Assert.False(result.Success);
        Assert.Equal("詳細", result.ErrorDetails);
    }

    [Fact]
    public void Generic_Ok_WithComplexType_DataPreserved()
    {
        var windowInfo = new WindowInfo
        {
            ProcessId = 1234,
            ProcessName = "TestApp",
            Title = "テストウィンドウ",
            AutomationId = ""
        };

        var result = OperationResult<WindowInfo>.Ok(windowInfo, "ウィンドウ取得成功");

        Assert.True(result.Success);
        Assert.Equal(1234, result.Data!.ProcessId);
        Assert.Equal("TestApp", result.Data.ProcessName);
        Assert.Equal("テストウィンドウ", result.Data.Title);
    }
}
