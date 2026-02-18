using System.Text.RegularExpressions;

namespace WPilot.Core.Selectors;

/// <summary>
/// セレクタ文字列をパースするクラス
/// </summary>
public static partial class SelectorParser
{
    /// <summary>
    /// セレクタ文字列をパース
    /// </summary>
    public static Selector Parse(string selectorString)
    {
        if (string.IsNullOrWhiteSpace(selectorString))
        {
            throw new ArgumentException("セレクタ文字列が空です", nameof(selectorString));
        }

        selectorString = selectorString.Trim();

        // XPath形式の判定 (//で始まる or /で始まる)
        if (selectorString.StartsWith("//") || selectorString.StartsWith('/'))
        {
            return new Selector
            {
                Type = SelectorType.XPath,
                Value = selectorString
            };
        }

        // AutomationId指定 (#id形式)
        if (selectorString.StartsWith('#'))
        {
            return new Selector
            {
                Type = SelectorType.Property,
                Properties = new Dictionary<string, string>
                {
                    ["AutomationId"] = selectorString[1..]
                }
            };
        }

        // ClassName指定 (.class形式)
        if (selectorString.StartsWith('.'))
        {
            return new Selector
            {
                Type = SelectorType.Property,
                Properties = new Dictionary<string, string>
                {
                    ["ClassName"] = selectorString[1..]
                }
            };
        }

        // プロパティ形式をパース (例: Button[@name='Login'][@type='Invoke'])
        return ParsePropertySelector(selectorString);
    }

    /// <summary>
    /// プロパティ形式のセレクタをパース
    /// </summary>
    private static Selector ParsePropertySelector(string selectorString)
    {
        var selector = new Selector
        {
            Type = SelectorType.Property
        };

        // ControlType部分を抽出 (例: Button)
        var controlTypeMatch = ControlTypeRegex().Match(selectorString);
        if (controlTypeMatch.Success)
        {
            selector.Properties["ControlType"] = controlTypeMatch.Groups[1].Value;
        }

        // 属性部分を抽出 (例: [@name='Login'][@enabled='true'])
        var attributeMatches = AttributeRegex().Matches(selectorString);
        foreach (Match match in attributeMatches)
        {
            string attrName = match.Groups[1].Value;
            string attrValue = match.Groups[2].Value;

            // 属性名を正規化 (小文字 -> PascalCase)
            string normalizedName = NormalizeAttributeName(attrName);
            selector.Properties[normalizedName] = attrValue;
        }

        // プロパティが1つもない場合はControlTypeとして扱う
        if (selector.Properties.Count == 0)
        {
            selector.Properties["ControlType"] = selectorString;
        }

        return selector;
    }

    /// <summary>
    /// 属性名を正規化 (name → Name, automationid → AutomationId)
    /// </summary>
    private static string NormalizeAttributeName(string attrName)
    {
        return attrName.ToLowerInvariant() switch
        {
            "name" => "Name",
            "automationid" => "AutomationId",
            "classname" => "ClassName",
            "controltype" => "ControlType",
            "enabled" => "IsEnabled",
            "helptext" => "HelpText",
            _ => char.ToUpper(attrName[0]) + attrName[1..].ToLowerInvariant()
        };
    }

    // ControlType部分のマッチング (先頭の英数字部分)
    [GeneratedRegex(@"^([A-Za-z][A-Za-z0-9]*)")]
    private static partial Regex ControlTypeRegex();

    // 属性部分のマッチング ([@attr='value'] or [@attr=""value""])
    [GeneratedRegex(@"\[@([A-Za-z][A-Za-z0-9]*)\s*=\s*['""]([^'""]*)['""]?\]")]
    private static partial Regex AttributeRegex();
}
