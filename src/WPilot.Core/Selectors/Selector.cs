namespace WPilot.Core.Selectors;

/// <summary>
/// UI要素セレクタ
/// </summary>
public class Selector
{
    public SelectorType Type { get; set; }
    public string Value { get; set; } = string.Empty;
    public Dictionary<string, string> Properties { get; set; } = new();

    public bool IsXPath => Type == SelectorType.XPath;
    public bool IsProperty => Type == SelectorType.Property;
}

/// <summary>
/// セレクタの種類
/// </summary>
public enum SelectorType
{
    /// <summary>
    /// XPath形式 (例: //Button[@Name='Login'])
    /// </summary>
    XPath,

    /// <summary>
    /// プロパティ指定形式 (例: Button[@name='Login'], #automationId, .ClassName)
    /// </summary>
    Property
}
