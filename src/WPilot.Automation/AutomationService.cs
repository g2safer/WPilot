using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.UIA3;
using WPilot.Core.Models;
using WPilot.Core.Selectors;
using WPilot.Core.Services;
using System.Diagnostics;

namespace WPilot.Automation;

/// <summary>
/// FlaUIを使用したUI自動化サービスの実装
/// </summary>
public class AutomationService : IAutomationService
{
    private readonly UIA3Automation _automation;
    private bool _disposed;

    public AutomationService()
    {
        _automation = new UIA3Automation();
    }

    public async Task<OperationResult<IEnumerable<WindowInfo>>> ListWindowsAsync(string? processNameFilter = null)
    {
        return await Task.Run(() =>
        {
            try
            {
                var desktop = _automation.GetDesktop();
                var allWindows = desktop.FindAllChildren(cf => cf.ByControlType(FlaUI.Core.Definitions.ControlType.Window));

                var windows = new List<WindowInfo>();

                foreach (var window in allWindows)
                {
                    try
                    {
                        // プロセスIDを取得
                        var processId = window.Properties.ProcessId.ValueOrDefault;
                        if (processId == 0) continue;

                        var process = Process.GetProcessById(processId);

                        // フィルタリング
                        if (!string.IsNullOrWhiteSpace(processNameFilter))
                        {
                            if (!process.ProcessName.Contains(processNameFilter, StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }
                        }

                        var windowInfo = new WindowInfo
                        {
                            ProcessId = processId,
                            ProcessName = process.ProcessName,
                            Title = window.Name ?? string.Empty,
                            AutomationId = window.Properties.AutomationId.ValueOrDefault ?? string.Empty,
                            IsResponding = process.Responding,
                            State = ConvertWindowState(window.AsWindow())
                        };

                        windows.Add(windowInfo);
                    }
                    catch (Exception ex)
                    {
                        // デバッグ用: エラーを出力
                        Console.WriteLine($"Window error: {ex.Message}");
                        continue;
                    }
                }

                return OperationResult<IEnumerable<WindowInfo>>.Ok(windows, $"{windows.Count}個のウィンドウを検出");
            }
            catch (Exception ex)
            {
                return OperationResult<IEnumerable<WindowInfo>>.Fail("ウィンドウ一覧の取得に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult<WindowInfo>> GetMainWindowAsync(string processNameOrId)
    {
        return await Task.Run(() =>
        {
            try
            {
                var process = GetProcess(processNameOrId);
                if (process == null)
                {
                    return OperationResult<WindowInfo>.Fail($"プロセスが見つかりません: {processNameOrId}");
                }

                if (process.MainWindowHandle == IntPtr.Zero)
                {
                    return OperationResult<WindowInfo>.Fail($"プロセス '{process.ProcessName}' にメインウィンドウがありません");
                }

                var window = _automation.FromHandle(process.MainWindowHandle).AsWindow();
                var windowInfo = new WindowInfo
                {
                    ProcessId = process.Id,
                    ProcessName = process.ProcessName,
                    Title = window.Title ?? string.Empty,
                    AutomationId = window.Properties.AutomationId.ValueOrDefault ?? string.Empty,
                    IsResponding = process.Responding,
                    State = ConvertWindowState(window)
                };

                return OperationResult<WindowInfo>.Ok(windowInfo);
            }
            catch (Exception ex)
            {
                return OperationResult<WindowInfo>.Fail("ウィンドウ情報の取得に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult<ElementInfo>> InspectElementsAsync(string processNameOrId, int maxDepth = 3)
    {
        return await Task.Run(() =>
        {
            try
            {
                var window = GetWindowElement(processNameOrId);
                if (window == null)
                {
                    return OperationResult<ElementInfo>.Fail($"ウィンドウが見つかりません: {processNameOrId}");
                }

                var rootElement = ConvertToElementInfo(window, maxDepth, 0);
                return OperationResult<ElementInfo>.Ok(rootElement, "UI要素ツリーを取得");
            }
            catch (Exception ex)
            {
                return OperationResult<ElementInfo>.Fail("UI要素の検査に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult<ElementInfo>> FindElementAsync(string processNameOrId, string selector)
    {
        return await Task.Run(() =>
        {
            try
            {
                var window = GetWindowElement(processNameOrId);
                if (window == null)
                {
                    return OperationResult<ElementInfo>.Fail($"ウィンドウが見つかりません: {processNameOrId}");
                }

                var parsedSelector = SelectorParser.Parse(selector);
                var element = FindElement(window, parsedSelector);

                if (element == null)
                {
                    return OperationResult<ElementInfo>.Fail($"要素が見つかりません: {selector}");
                }

                var elementInfo = ConvertToElementInfo(element, 0, 0);
                return OperationResult<ElementInfo>.Ok(elementInfo);
            }
            catch (Exception ex)
            {
                return OperationResult<ElementInfo>.Fail("要素の検索に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult> ClickAsync(string processNameOrId, string selector)
    {
        return await Task.Run(() =>
        {
            try
            {
                var window = GetWindowElement(processNameOrId);
                if (window == null)
                {
                    return OperationResult.Fail($"ウィンドウが見つかりません: {processNameOrId}");
                }

                var parsedSelector = SelectorParser.Parse(selector);
                var element = FindElement(window, parsedSelector);

                if (element == null)
                {
                    return OperationResult.Fail($"要素が見つかりません: {selector}");
                }

                element.Click();
                return OperationResult.Ok($"要素をクリック: {selector}");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail("クリック操作に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult> TypeTextAsync(string processNameOrId, string selector, string text, bool clearFirst = false)
    {
        return await Task.Run(() =>
        {
            try
            {
                var window = GetWindowElement(processNameOrId);
                if (window == null)
                {
                    return OperationResult.Fail($"ウィンドウが見つかりません: {processNameOrId}");
                }

                var parsedSelector = SelectorParser.Parse(selector);
                var element = FindElement(window, parsedSelector);

                if (element == null)
                {
                    return OperationResult.Fail($"要素が見つかりません: {selector}");
                }

                // フォーカスを設定
                element.Focus();

                // テキストボックスの場合
                if (element.Patterns.Value.TryGetPattern(out var valuePattern))
                {
                    if (clearFirst)
                    {
                        valuePattern.SetValue(string.Empty);
                    }
                    valuePattern.SetValue(clearFirst ? text : ((valuePattern.Value.ValueOrDefault ?? string.Empty) + text));
                }
                else
                {
                    // キーボード入力でテキストを送信
                    if (clearFirst)
                    {
                        var textBox = element.AsTextBox();
                        if (textBox != null)
                        {
                            textBox.Text = text;
                        }
                    }
                    else
                    {
                        FlaUI.Core.Input.Keyboard.Type(text);
                    }
                }

                return OperationResult.Ok($"テキスト入力完了: {text}");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail("テキスト入力に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult<string>> ReadTextAsync(string processNameOrId, string selector)
    {
        return await Task.Run(() =>
        {
            try
            {
                var window = GetWindowElement(processNameOrId);
                if (window == null)
                {
                    return OperationResult<string>.Fail($"ウィンドウが見つかりません: {processNameOrId}");
                }

                var parsedSelector = SelectorParser.Parse(selector);
                var element = FindElement(window, parsedSelector);

                if (element == null)
                {
                    return OperationResult<string>.Fail($"要素が見つかりません: {selector}");
                }

                // まずNameプロパティを試す
                string text = element.Name ?? string.Empty;

                // Valueパターンがあればそれを使う
                if (element.Patterns.Value.TryGetPattern(out var valuePattern))
                {
                    text = valuePattern.Value.ValueOrDefault ?? text;
                }

                // Textパターンがあればそれを使う
                if (element.Patterns.Text.TryGetPattern(out var textPattern))
                {
                    text = textPattern.DocumentRange.GetText(-1);
                }

                return OperationResult<string>.Ok(text, "テキスト読み取り完了");
            }
            catch (Exception ex)
            {
                return OperationResult<string>.Fail("テキスト読み取りに失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult> WaitForElementAsync(string processNameOrId, string selector, TimeSpan timeout)
    {
        return await Task.Run(() =>
        {
            try
            {
                var window = GetWindowElement(processNameOrId);
                if (window == null)
                {
                    return OperationResult.Fail($"ウィンドウが見つかりません: {processNameOrId}");
                }

                var parsedSelector = SelectorParser.Parse(selector);
                var startTime = DateTime.Now;

                while (DateTime.Now - startTime < timeout)
                {
                    var element = FindElement(window, parsedSelector);
                    if (element != null && !element.IsOffscreen)
                    {
                        return OperationResult.Ok($"要素が見つかりました: {selector}");
                    }

                    Thread.Sleep(500);
                }

                return OperationResult.Fail($"タイムアウト: 要素が見つかりません: {selector}");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail("要素の待機に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult> CaptureScreenshotAsync(string processNameOrId, string outputPath)
    {
        return await Task.Run(() =>
        {
            try
            {
                var window = GetWindowElement(processNameOrId);
                if (window == null)
                {
                    return OperationResult.Fail($"ウィンドウが見つかりません: {processNameOrId}");
                }

                var screenshot = window.Capture();
                screenshot.Save(outputPath);

                return OperationResult.Ok($"スクリーンショット保存完了: {outputPath}");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail("スクリーンショット撮影に失敗", ex.Message);
            }
        });
    }

    private Process? GetProcess(string processNameOrId)
    {
        if (int.TryParse(processNameOrId, out int pid))
        {
            try
            {
                return Process.GetProcessById(pid);
            }
            catch
            {
                return null;
            }
        }

        var processes = Process.GetProcessesByName(processNameOrId);
        return processes.FirstOrDefault(p => p.MainWindowHandle != IntPtr.Zero);
    }

    private Window? GetWindowElement(string processNameOrId)
    {
        var process = GetProcess(processNameOrId);
        if (process == null || process.MainWindowHandle == IntPtr.Zero)
        {
            return null;
        }

        return _automation.FromHandle(process.MainWindowHandle).AsWindow();
    }

    private AutomationElement? FindElement(AutomationElement parent, Selector selector)
    {
        if (selector.IsXPath)
        {
            // XPath検索
            try
            {
                return parent.FindFirstByXPath(selector.Value);
            }
            catch
            {
                return null;
            }
        }

        // プロパティベース検索
        var descendants = parent.FindAllDescendants();

        foreach (var element in descendants)
        {
            if (MatchesSelector(element, selector))
            {
                return element;
            }
        }

        return null;
    }

    private bool MatchesSelector(AutomationElement element, Selector selector)
    {
        foreach (var prop in selector.Properties)
        {
            string? value;
            try
            {
                value = prop.Key switch
                {
                    "Name" => element.Properties.Name.ValueOrDefault,
                    "AutomationId" => element.Properties.AutomationId.ValueOrDefault,
                    "ClassName" => element.Properties.ClassName.ValueOrDefault,
                    "ControlType" => element.ControlType.ToString().Replace("ControlType.", ""),
                    "IsEnabled" => element.Properties.IsEnabled.ValueOrDefault.ToString(),
                    "HelpText" => element.Properties.HelpText.ValueOrDefault,
                    _ => null
                };
            }
            catch
            {
                return false;
            }

            if (value == null || !value.Equals(prop.Value, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private ElementInfo ConvertToElementInfo(AutomationElement element, int maxDepth, int currentDepth)
    {
        var elementInfo = new ElementInfo
        {
            AutomationId = element.Properties.AutomationId.ValueOrDefault ?? string.Empty,
            Name = element.Properties.Name.ValueOrDefault ?? string.Empty,
            ClassName = element.Properties.ClassName.ValueOrDefault ?? string.Empty,
            ControlType = element.ControlType.ToString().Replace("ControlType.", ""),
            IsEnabled = element.Properties.IsEnabled.ValueOrDefault,
            IsOffscreen = element.Properties.IsOffscreen.ValueOrDefault,
            HelpText = element.Properties.HelpText.ValueOrDefault
        };

        // Valueパターンがあれば値を取得
        if (element.Patterns.Value.TryGetPattern(out var valuePattern))
        {
            elementInfo.Value = valuePattern.Value.ValueOrDefault;
        }

        // BoundingRectangleを取得
        try
        {
            var rect = element.BoundingRectangle;
            elementInfo.BoundingRectangle = new BoundingBox
            {
                X = rect.X,
                Y = rect.Y,
                Width = rect.Width,
                Height = rect.Height
            };
        }
        catch
        {
            // BoundingRectangleが取得できない場合は無視
        }

        // 子要素を再帰的に取得
        if (currentDepth < maxDepth)
        {
            try
            {
                var children = element.FindAllChildren();
                if (children.Length > 0)
                {
                    elementInfo.Children = children
                        .Select(child => ConvertToElementInfo(child, maxDepth, currentDepth + 1))
                        .ToList();
                }
            }
            catch
            {
                // 子要素の取得に失敗しても続行
            }
        }

        return elementInfo;
    }

    private static WindowState ConvertWindowState(Window window)
    {
        if (window.Patterns.Window.TryGetPattern(out var windowPattern))
        {
            return windowPattern.WindowVisualState.Value switch
            {
                FlaUI.Core.Definitions.WindowVisualState.Maximized => WindowState.Maximized,
                FlaUI.Core.Definitions.WindowVisualState.Minimized => WindowState.Minimized,
                _ => WindowState.Normal
            };
        }

        return WindowState.Normal;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _automation?.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
