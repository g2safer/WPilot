using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using FlaUI.Core.Input;
using FlaUI.Core.WindowsAPI;
using FlaUI.UIA3;
using WPilot.Core;
using WPilot.Core.Models;
using WPilot.Core.Selectors;
using WPilot.Core.Services;
using System.Diagnostics;
using System.Drawing;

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

                        string automationId;
                        try { automationId = window.Properties.AutomationId.ValueOrDefault ?? string.Empty; }
                        catch { automationId = string.Empty; }

                        WindowState windowState;
                        try { windowState = ConvertWindowState(window.AsWindow()); }
                        catch { windowState = WindowState.Normal; }

                        var windowInfo = new WindowInfo
                        {
                            ProcessId = processId,
                            ProcessName = process.ProcessName,
                            Title = window.Name ?? string.Empty,
                            AutomationId = automationId,
                            IsResponding = process.Responding,
                            State = windowState
                        };

                        windows.Add(windowInfo);
                    }
                    catch
                    {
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

    public async Task<OperationResult> SendKeysAsync(string processNameOrId, string keys)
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

                window.SetForeground();
                Thread.Sleep(100);

                ParseAndSendKeys(keys);

                return OperationResult.Ok($"キー送信完了: {keys}");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail("キー送信に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult> RightClickAsync(string processNameOrId, string selector)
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

                element.RightClick();
                return OperationResult.Ok($"右クリック完了: {selector}");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail("右クリック操作に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult> DoubleClickAsync(string processNameOrId, string selector)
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

                element.DoubleClick();
                return OperationResult.Ok($"ダブルクリック完了: {selector}");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail("ダブルクリック操作に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult> SelectItemAsync(string processNameOrId, string selector, string itemText)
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

                // ExpandCollapsePatternでドロップダウンを展開
                if (element.Patterns.ExpandCollapse.TryGetPattern(out var expandPattern))
                {
                    expandPattern.Expand();
                    Thread.Sleep(300);
                }

                // 子要素からテキストに一致するアイテムを検索
                var allDescendants = element.FindAllDescendants();
                var targetItem = allDescendants.FirstOrDefault(e =>
                    string.Equals(e.Name, itemText, StringComparison.OrdinalIgnoreCase));

                if (targetItem == null)
                {
                    return OperationResult.Fail($"アイテムが見つかりません: {itemText}");
                }

                // SelectionItemPatternで選択
                if (targetItem.Patterns.SelectionItem.TryGetPattern(out var selectionPattern))
                {
                    selectionPattern.Select();
                    return OperationResult.Ok($"アイテム選択完了: {itemText}");
                }

                // フォールバック: クリック
                targetItem.Click();
                return OperationResult.Ok($"アイテムをクリックで選択: {itemText}");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail("アイテム選択に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult> ScrollAsync(string processNameOrId, string selector, string direction, int amount = 1)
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

                // ScrollPatternを使用
                if (element.Patterns.Scroll.TryGetPattern(out var scrollPattern))
                {
                    for (int i = 0; i < amount; i++)
                    {
                        switch (direction.ToLowerInvariant())
                        {
                            case "up":
                                scrollPattern.Scroll(ScrollAmount.NoAmount, ScrollAmount.SmallDecrement);
                                break;
                            case "down":
                                scrollPattern.Scroll(ScrollAmount.NoAmount, ScrollAmount.SmallIncrement);
                                break;
                            case "left":
                                scrollPattern.Scroll(ScrollAmount.SmallDecrement, ScrollAmount.NoAmount);
                                break;
                            case "right":
                                scrollPattern.Scroll(ScrollAmount.SmallIncrement, ScrollAmount.NoAmount);
                                break;
                            default:
                                return OperationResult.Fail($"無効なスクロール方向: {direction} (up/down/left/right)");
                        }
                        Thread.Sleep(50);
                    }
                    return OperationResult.Ok($"スクロール完了: {direction} x{amount}");
                }

                // フォールバック: マウスホイール
                var rect = element.BoundingRectangle;
                var centerX = (int)(rect.X + rect.Width / 2);
                var centerY = (int)(rect.Y + rect.Height / 2);
                Mouse.Position = new Point(centerX, centerY);

                int wheelDelta = direction.ToLowerInvariant() switch
                {
                    "up" => 1,
                    "down" => -1,
                    _ => -1
                };

                for (int i = 0; i < amount; i++)
                {
                    Mouse.Scroll(wheelDelta);
                    Thread.Sleep(50);
                }

                return OperationResult.Ok($"マウスホイールでスクロール完了: {direction} x{amount}");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail("スクロール操作に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult> FocusWindowAsync(string processNameOrId)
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

                // 最小化されている場合は復元
                if (window.Patterns.Window.TryGetPattern(out var windowPattern))
                {
                    if (windowPattern.WindowVisualState.Value == WindowVisualState.Minimized)
                    {
                        windowPattern.SetWindowVisualState(WindowVisualState.Normal);
                        Thread.Sleep(300);
                    }
                }

                window.SetForeground();
                return OperationResult.Ok($"ウィンドウをフォーカス: {processNameOrId}");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail("ウィンドウフォーカスに失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult<WindowInfo>> LaunchAsync(string executablePath, string? arguments = null, TimeSpan? waitTimeout = null)
    {
        return await Task.Run(() =>
        {
            try
            {
                var timeout = waitTimeout ?? TimeSpan.FromSeconds(10);

                var startInfo = new ProcessStartInfo
                {
                    FileName = executablePath,
                    Arguments = arguments ?? string.Empty,
                    UseShellExecute = true
                };

                var process = Process.Start(startInfo);
                if (process == null)
                {
                    return OperationResult<WindowInfo>.Fail($"プロセスの起動に失敗: {executablePath}");
                }

                // ウィンドウが表示されるまでポーリング
                var startTime = DateTime.Now;
                while (DateTime.Now - startTime < timeout)
                {
                    process.Refresh();
                    if (process.MainWindowHandle != IntPtr.Zero)
                    {
                        Thread.Sleep(500); // ウィンドウが完全に初期化されるまで待機
                        try
                        {
                            var window = _automation.FromHandle(process.MainWindowHandle).AsWindow();
                            string automationId;
                            try { automationId = window.Properties.AutomationId.ValueOrDefault ?? string.Empty; }
                            catch { automationId = string.Empty; }

                            WindowState windowState;
                            try { windowState = ConvertWindowState(window); }
                            catch { windowState = WindowState.Normal; }

                            var windowInfo = new WindowInfo
                            {
                                ProcessId = process.Id,
                                ProcessName = process.ProcessName,
                                Title = window.Title ?? string.Empty,
                                AutomationId = automationId,
                                IsResponding = process.Responding,
                                State = windowState
                            };
                            return OperationResult<WindowInfo>.Ok(windowInfo, $"プロセス起動完了: {process.ProcessName} (PID: {process.Id})");
                        }
                        catch
                        {
                            // ウィンドウ情報取得失敗、再試行
                        }
                    }
                    Thread.Sleep(500);
                }

                return OperationResult<WindowInfo>.Fail($"タイムアウト: ウィンドウが表示されませんでした ({timeout.TotalSeconds}秒)");
            }
            catch (Exception ex)
            {
                return OperationResult<WindowInfo>.Fail("プロセス起動に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult> DragDropAsync(string processNameOrId, string sourceSelector, string targetSelector)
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

                var parsedSource = SelectorParser.Parse(sourceSelector);
                var sourceElement = FindElement(window, parsedSource);
                if (sourceElement == null)
                {
                    return OperationResult.Fail($"ソース要素が見つかりません: {sourceSelector}");
                }

                var parsedTarget = SelectorParser.Parse(targetSelector);
                var targetElement = FindElement(window, parsedTarget);
                if (targetElement == null)
                {
                    return OperationResult.Fail($"ターゲット要素が見つかりません: {targetSelector}");
                }

                var sourceRect = sourceElement.BoundingRectangle;
                var targetRect = targetElement.BoundingRectangle;

                var sourceCenter = new Point(
                    (int)(sourceRect.X + sourceRect.Width / 2),
                    (int)(sourceRect.Y + sourceRect.Height / 2));
                var targetCenter = new Point(
                    (int)(targetRect.X + targetRect.Width / 2),
                    (int)(targetRect.Y + targetRect.Height / 2));

                Mouse.Position = sourceCenter;
                Thread.Sleep(100);
                Mouse.Down(MouseButton.Left);
                Thread.Sleep(200);

                // 段階的に移動
                var steps = 10;
                for (int i = 1; i <= steps; i++)
                {
                    var x = sourceCenter.X + (targetCenter.X - sourceCenter.X) * i / steps;
                    var y = sourceCenter.Y + (targetCenter.Y - sourceCenter.Y) * i / steps;
                    Mouse.Position = new Point(x, y);
                    Thread.Sleep(30);
                }

                Mouse.Up(MouseButton.Left);

                return OperationResult.Ok($"ドラッグ&ドロップ完了: {sourceSelector} -> {targetSelector}");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail("ドラッグ&ドロップ操作に失敗", ex.Message);
            }
        });
    }

    public async Task<OperationResult> InvokeMenuAsync(string processNameOrId, string menuPath)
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

                window.SetForeground();
                Thread.Sleep(100);

                var menuItems = menuPath.Split('>').Select(s => s.Trim()).ToArray();

                AutomationElement? currentParent = window;
                foreach (var menuItemName in menuItems)
                {
                    if (currentParent == null)
                    {
                        return OperationResult.Fail($"メニューパスが無効です: {menuPath}");
                    }

                    var allDescendants = currentParent.FindAllDescendants();
                    var menuItem = allDescendants.FirstOrDefault(e =>
                        string.Equals(e.Name, menuItemName, StringComparison.OrdinalIgnoreCase) &&
                        (e.ControlType == ControlType.MenuItem || e.ControlType == ControlType.Menu));

                    // コントロールタイプを問わず名前で検索（フォールバック）
                    if (menuItem == null)
                    {
                        menuItem = allDescendants.FirstOrDefault(e =>
                            string.Equals(e.Name, menuItemName, StringComparison.OrdinalIgnoreCase));
                    }

                    if (menuItem == null)
                    {
                        return OperationResult.Fail($"メニューアイテムが見つかりません: {menuItemName}");
                    }

                    // InvokePatternがあれば使用
                    if (menuItem.Patterns.Invoke.TryGetPattern(out var invokePattern))
                    {
                        invokePattern.Invoke();
                    }
                    else if (menuItem.Patterns.ExpandCollapse.TryGetPattern(out var expandPattern))
                    {
                        expandPattern.Expand();
                    }
                    else
                    {
                        menuItem.Click();
                    }

                    Thread.Sleep(300);
                    currentParent = window; // 次のアイテム検索は常にウィンドウ全体から
                }

                return OperationResult.Ok($"メニュー操作完了: {menuPath}");
            }
            catch (Exception ex)
            {
                return OperationResult.Fail("メニュー操作に失敗", ex.Message);
            }
        });
    }

    private void ParseAndSendKeys(string keys)
    {
        // KeyParser で解析してから FlaUI Keyboard で送信
        var actions = KeyParser.Parse(keys);
        foreach (var action in actions)
        {
            if (action.Character.HasValue)
            {
                Keyboard.Type(action.Character.Value);
            }
            else if (action.Key != null)
            {
                SendKeyAction(action);
            }
        }
    }

    private void SendKeyAction(KeyAction action)
    {
        var modifiers = action.Modifiers
            .Select(m => m.ToUpperInvariant() switch
            {
                "CTRL" or "CONTROL" => VirtualKeyShort.CONTROL,
                "ALT" => VirtualKeyShort.ALT,
                "SHIFT" => VirtualKeyShort.SHIFT,
                "WIN" or "WINDOWS" => VirtualKeyShort.LWIN,
                _ => VirtualKeyShort.CONTROL
            })
            .ToList();

        var mainKey = ParseVirtualKey(action.Key!);

        if (modifiers.Count > 0)
        {
            Keyboard.TypeSimultaneously(modifiers.Concat(new[] { mainKey }).ToArray());
        }
        else
        {
            Keyboard.Press(mainKey);
            Keyboard.Release(mainKey);
        }
    }

    private VirtualKeyShort ParseVirtualKey(string key)
    {
        return key.ToUpperInvariant() switch
        {
            "ENTER" or "RETURN" => VirtualKeyShort.RETURN,
            "TAB" => VirtualKeyShort.TAB,
            "ESCAPE" or "ESC" => VirtualKeyShort.ESCAPE,
            "SPACE" => VirtualKeyShort.SPACE,
            "BACKSPACE" or "BS" => VirtualKeyShort.BACK,
            "DELETE" or "DEL" => VirtualKeyShort.DELETE,
            "INSERT" or "INS" => VirtualKeyShort.INSERT,
            "HOME" => VirtualKeyShort.HOME,
            "END" => VirtualKeyShort.END,
            "PAGEUP" or "PGUP" => VirtualKeyShort.PRIOR,
            "PAGEDOWN" or "PGDN" => VirtualKeyShort.NEXT,
            "UP" => VirtualKeyShort.UP,
            "DOWN" => VirtualKeyShort.DOWN,
            "LEFT" => VirtualKeyShort.LEFT,
            "RIGHT" => VirtualKeyShort.RIGHT,
            "F1" => VirtualKeyShort.F1,
            "F2" => VirtualKeyShort.F2,
            "F3" => VirtualKeyShort.F3,
            "F4" => VirtualKeyShort.F4,
            "F5" => VirtualKeyShort.F5,
            "F6" => VirtualKeyShort.F6,
            "F7" => VirtualKeyShort.F7,
            "F8" => VirtualKeyShort.F8,
            "F9" => VirtualKeyShort.F9,
            "F10" => VirtualKeyShort.F10,
            "F11" => VirtualKeyShort.F11,
            "F12" => VirtualKeyShort.F12,
            "A" => VirtualKeyShort.KEY_A,
            "B" => VirtualKeyShort.KEY_B,
            "C" => VirtualKeyShort.KEY_C,
            "D" => VirtualKeyShort.KEY_D,
            "E" => VirtualKeyShort.KEY_E,
            "F" => VirtualKeyShort.KEY_F,
            "G" => VirtualKeyShort.KEY_G,
            "H" => VirtualKeyShort.KEY_H,
            "I" => VirtualKeyShort.KEY_I,
            "J" => VirtualKeyShort.KEY_J,
            "K" => VirtualKeyShort.KEY_K,
            "L" => VirtualKeyShort.KEY_L,
            "M" => VirtualKeyShort.KEY_M,
            "N" => VirtualKeyShort.KEY_N,
            "O" => VirtualKeyShort.KEY_O,
            "P" => VirtualKeyShort.KEY_P,
            "Q" => VirtualKeyShort.KEY_Q,
            "R" => VirtualKeyShort.KEY_R,
            "S" => VirtualKeyShort.KEY_S,
            "T" => VirtualKeyShort.KEY_T,
            "U" => VirtualKeyShort.KEY_U,
            "V" => VirtualKeyShort.KEY_V,
            "W" => VirtualKeyShort.KEY_W,
            "X" => VirtualKeyShort.KEY_X,
            "Y" => VirtualKeyShort.KEY_Y,
            "Z" => VirtualKeyShort.KEY_Z,
            _ => VirtualKeyShort.RETURN // デフォルトはEnter
        };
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
