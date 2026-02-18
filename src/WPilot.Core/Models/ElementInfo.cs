namespace WPilot.Core.Models;

/// <summary>
/// UI要素の情報を表すモデル
/// </summary>
public class ElementInfo
{
    public required string AutomationId { get; set; }
    public required string Name { get; set; }
    public required string ClassName { get; set; }
    public required string ControlType { get; set; }
    public bool IsEnabled { get; set; }
    public bool IsOffscreen { get; set; }
    public string? HelpText { get; set; }
    public string? Value { get; set; }
    public BoundingBox? BoundingRectangle { get; set; }
    public List<ElementInfo>? Children { get; set; }
}

/// <summary>
/// 要素の位置とサイズ
/// </summary>
public class BoundingBox
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
}
