namespace WPilot.Core.Models;

/// <summary>
/// ウィンドウ情報を表すモデル
/// </summary>
public class WindowInfo
{
    public required int ProcessId { get; set; }
    public required string ProcessName { get; set; }
    public required string Title { get; set; }
    public required string AutomationId { get; set; }
    public bool IsResponding { get; set; }
    public WindowState State { get; set; }
}

/// <summary>
/// ウィンドウの状態
/// </summary>
public enum WindowState
{
    Normal,
    Maximized,
    Minimized
}
