using WPilot.Core;

namespace WPilot.Core.Tests;

/// <summary>
/// KeyParser のユニットテスト
/// </summary>
public class KeyParserTests
{
    // ─── 単純テキスト ────────────────────────────────────────

    [Fact]
    public void Parse_SimpleText_ReturnsCharacterActions()
    {
        var actions = KeyParser.Parse("Hello");

        Assert.Equal(5, actions.Count);
        Assert.All(actions, a => Assert.NotNull(a.Character));
        Assert.Equal('H', actions[0].Character);
        Assert.Equal('e', actions[1].Character);
        Assert.Equal('l', actions[2].Character);
        Assert.Equal('l', actions[3].Character);
        Assert.Equal('o', actions[4].Character);
    }

    // ─── 単一特殊キー ────────────────────────────────────────

    [Fact]
    public void Parse_SingleSpecialKey_ReturnsKeyAction()
    {
        var actions = KeyParser.Parse("{Enter}");

        Assert.Single(actions);
        Assert.Equal("Enter", actions[0].Key);
        Assert.Empty(actions[0].Modifiers);
        Assert.Null(actions[0].Character);
    }

    // ─── 修飾キー + キー ─────────────────────────────────────

    [Fact]
    public void Parse_ModifierPlusKey_ReturnsModifiersAndKey()
    {
        var actions = KeyParser.Parse("{Ctrl+C}");

        Assert.Single(actions);
        Assert.Equal("C", actions[0].Key);
        Assert.Single(actions[0].Modifiers);
        Assert.Equal("Ctrl", actions[0].Modifiers[0]);
        Assert.Null(actions[0].Character);
    }

    // ─── 複合修飾キー ────────────────────────────────────────

    [Fact]
    public void Parse_MultipleModifiers_ReturnsAllModifiers()
    {
        var actions = KeyParser.Parse("{Ctrl+Shift+S}");

        Assert.Single(actions);
        Assert.Equal("S", actions[0].Key);
        Assert.Equal(2, actions[0].Modifiers.Count);
        Assert.Contains("Ctrl", actions[0].Modifiers);
        Assert.Contains("Shift", actions[0].Modifiers);
    }

    // ─── 混合入力 ────────────────────────────────────────────

    [Fact]
    public void Parse_MixedTextAndSpecialKey_ReturnsCharactersAndSpecialKeys()
    {
        var actions = KeyParser.Parse("Hello{Enter}");

        Assert.Equal(6, actions.Count);
        // 最初の5件は通常文字
        Assert.Equal('H', actions[0].Character);
        Assert.Equal('e', actions[1].Character);
        Assert.Equal('l', actions[2].Character);
        Assert.Equal('l', actions[3].Character);
        Assert.Equal('o', actions[4].Character);
        // 6件目は Enter
        Assert.Equal("Enter", actions[5].Key);
        Assert.Null(actions[5].Character);
    }

    // ─── 複数特殊キー ────────────────────────────────────────

    [Fact]
    public void Parse_MultipleSpecialKeys_ReturnsBothKeys()
    {
        var actions = KeyParser.Parse("{Tab}{Enter}");

        Assert.Equal(2, actions.Count);
        Assert.Equal("Tab", actions[0].Key);
        Assert.Equal("Enter", actions[1].Key);
    }

    // ─── 空文字列 ────────────────────────────────────────────

    [Fact]
    public void Parse_EmptyString_ReturnsEmptyList()
    {
        var actions = KeyParser.Parse("");

        Assert.Empty(actions);
    }
}
