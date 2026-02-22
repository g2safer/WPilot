namespace WPilot.Core;

/// <summary>
/// キー文字列を解析した結果を表すアクション
/// </summary>
public class KeyAction
{
    /// <summary>修飾キーのリスト (例: ["Ctrl", "Shift"])</summary>
    public List<string> Modifiers { get; set; } = new();

    /// <summary>特殊キー名 (例: "Enter", "Tab", "C")</summary>
    public string? Key { get; set; }

    /// <summary>通常文字 (通常文字入力の場合)</summary>
    public char? Character { get; set; }
}

/// <summary>
/// キー文字列パーサー。FlaUI に依存しない文字列レベルの解析を行う。
/// 対応形式: "Hello{Enter}", "{Ctrl+C}", "{Alt+F4}", "Text{Tab}More"
/// </summary>
public class KeyParser
{
    private static readonly HashSet<string> _modifierKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "CTRL", "CONTROL", "ALT", "SHIFT", "WIN", "WINDOWS"
    };

    /// <summary>
    /// キー文字列を解析して KeyAction のリストを返す
    /// </summary>
    public static List<KeyAction> Parse(string keys)
    {
        var actions = new List<KeyAction>();
        int i = 0;

        while (i < keys.Length)
        {
            if (keys[i] == '{')
            {
                int end = keys.IndexOf('}', i);
                if (end < 0) break;

                var keySpec = keys.Substring(i + 1, end - i - 1);
                actions.Add(ParseKeySpec(keySpec));
                i = end + 1;
            }
            else
            {
                actions.Add(new KeyAction { Character = keys[i] });
                i++;
            }
        }

        return actions;
    }

    private static KeyAction ParseKeySpec(string keySpec)
    {
        var parts = keySpec.Split('+');
        var modifiers = new List<string>();
        string? mainKey = null;

        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            if (_modifierKeys.Contains(trimmed.ToUpperInvariant()))
            {
                modifiers.Add(trimmed);
            }
            else
            {
                mainKey = trimmed;
            }
        }

        return new KeyAction { Modifiers = modifiers, Key = mainKey };
    }
}
