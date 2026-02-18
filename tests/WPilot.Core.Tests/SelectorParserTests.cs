using WPilot.Core.Selectors;

namespace WPilot.Core.Tests;

public class SelectorParserTests
{
    // ─── XPath形式 ────────────────────────────────────────────

    [Fact]
    public void Parse_DoubleSlashXPath_ReturnsXPathSelector()
    {
        var selector = SelectorParser.Parse("//Button[@Name='Login']");

        Assert.Equal(SelectorType.XPath, selector.Type);
        Assert.Equal("//Button[@Name='Login']", selector.Value);
        Assert.True(selector.IsXPath);
    }

    [Fact]
    public void Parse_SingleSlashXPath_ReturnsXPathSelector()
    {
        var selector = SelectorParser.Parse("/Window");

        Assert.Equal(SelectorType.XPath, selector.Type);
        Assert.Equal("/Window", selector.Value);
        Assert.True(selector.IsXPath);
    }

    [Fact]
    public void Parse_XPath_HasEmptyProperties()
    {
        var selector = SelectorParser.Parse("//Button[@Name='OK']");

        Assert.Empty(selector.Properties);
    }

    // ─── AutomationId (#) 形式 ────────────────────────────────

    [Fact]
    public void Parse_HashPrefix_ReturnsAutomationIdSelector()
    {
        var selector = SelectorParser.Parse("#num2Button");

        Assert.Equal(SelectorType.Property, selector.Type);
        Assert.True(selector.IsProperty);
        Assert.Equal("num2Button", selector.Properties["AutomationId"]);
    }

    [Fact]
    public void Parse_HashPrefix_HasOnlyAutomationIdProperty()
    {
        var selector = SelectorParser.Parse("#myId");

        Assert.Single(selector.Properties);
        Assert.Equal("myId", selector.Properties["AutomationId"]);
    }

    // ─── ClassName (.) 形式 ───────────────────────────────────

    [Fact]
    public void Parse_DotPrefix_ReturnsClassNameSelector()
    {
        var selector = SelectorParser.Parse(".TextBlock");

        Assert.Equal(SelectorType.Property, selector.Type);
        Assert.Equal("TextBlock", selector.Properties["ClassName"]);
    }

    [Fact]
    public void Parse_DotPrefix_HasOnlyClassNameProperty()
    {
        var selector = SelectorParser.Parse(".MyClass");

        Assert.Single(selector.Properties);
        Assert.Equal("MyClass", selector.Properties["ClassName"]);
    }

    // ─── プロパティ形式 ───────────────────────────────────────

    [Fact]
    public void Parse_ControlTypeOnly_ReturnsControlTypeProperty()
    {
        var selector = SelectorParser.Parse("Button");

        Assert.Equal(SelectorType.Property, selector.Type);
        Assert.Equal("Button", selector.Properties["ControlType"]);
    }

    [Fact]
    public void Parse_ControlTypeWithName_ReturnsBothProperties()
    {
        var selector = SelectorParser.Parse("Button[@name='Login']");

        Assert.Equal("Button", selector.Properties["ControlType"]);
        Assert.Equal("Login", selector.Properties["Name"]);
    }

    [Fact]
    public void Parse_ControlTypeWithAutomationId_NormalizesKey()
    {
        var selector = SelectorParser.Parse("Button[@automationid='loginBtn']");

        Assert.Equal("loginBtn", selector.Properties["AutomationId"]);
    }

    [Fact]
    public void Parse_MultipleAttributes_ParsesAllProperties()
    {
        var selector = SelectorParser.Parse("Button[@name='Login'][@enabled='true']");

        Assert.Equal("Button", selector.Properties["ControlType"]);
        Assert.Equal("Login", selector.Properties["Name"]);
        Assert.Equal("true", selector.Properties["IsEnabled"]);
    }

    [Fact]
    public void Parse_DoubleQuoteAttribute_ParsesValue()
    {
        var selector = SelectorParser.Parse("Button[@name=\"Submit\"]");

        Assert.Equal("Submit", selector.Properties["Name"]);
    }

    // ─── 属性名の正規化 ───────────────────────────────────────

    [Theory]
    [InlineData("name", "Name")]
    [InlineData("automationid", "AutomationId")]
    [InlineData("classname", "ClassName")]
    [InlineData("controltype", "ControlType")]
    [InlineData("enabled", "IsEnabled")]
    [InlineData("helptext", "HelpText")]
    public void Parse_AttributeNames_NormalizedToPascalCase(string attrName, string expectedKey)
    {
        var selector = SelectorParser.Parse($"Button[@{attrName}='value']");

        Assert.True(selector.Properties.ContainsKey(expectedKey),
            $"プロパティ '{expectedKey}' が見つかりません。実際のキー: {string.Join(", ", selector.Properties.Keys)}");
        Assert.Equal("value", selector.Properties[expectedKey]);
    }

    // ─── 前後空白のトリム ─────────────────────────────────────

    [Fact]
    public void Parse_WithLeadingAndTrailingWhitespace_Trims()
    {
        var selector = SelectorParser.Parse("  #myId  ");

        Assert.Equal("myId", selector.Properties["AutomationId"]);
    }

    // ─── エラーケース ─────────────────────────────────────────

    [Fact]
    public void Parse_NullString_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => SelectorParser.Parse(null!));
    }

    [Fact]
    public void Parse_EmptyString_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => SelectorParser.Parse(string.Empty));
    }

    [Fact]
    public void Parse_WhitespaceOnly_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => SelectorParser.Parse("   "));
    }

    // ─── IsXPath / IsProperty ─────────────────────────────────

    [Fact]
    public void Selector_XPathType_IsXPathTrue_IsPropertyFalse()
    {
        var selector = SelectorParser.Parse("//Button");

        Assert.True(selector.IsXPath);
        Assert.False(selector.IsProperty);
    }

    [Fact]
    public void Selector_PropertyType_IsPropertyTrue_IsXPathFalse()
    {
        var selector = SelectorParser.Parse("#myId");

        Assert.True(selector.IsProperty);
        Assert.False(selector.IsXPath);
    }
}
