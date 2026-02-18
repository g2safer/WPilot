# WPilot - WPFアプリ自動操作CLIツール

他社製WPFアプリを外部から自動操作するCLIツールです。Windows UI Automation APIを使用してUI要素を探索・操作します。

## 実装状況

### ✅ 完成した機能

#### Coreライブラリ (`WPilot.Core`)
- ✅ `ElementInfo`, `WindowInfo`, `OperationResult` モデル
- ✅ `IAutomationService` インターフェース定義
- ✅ `SelectorParser` - セレクタ文字列パーサー
  - XPath形式サポート (`//Button[@Name='Login']`)
  - プロパティ指定形式サポート (`Button[@name='Login']`, `#automationId`, `.ClassName`)

#### Automationライブラリ (`WPilot.Automation`)
- ✅ `AutomationService` - FlaUI 5.0を使用した完全実装
- ✅ ウィンドウ一覧取得
- ✅ UI要素ツリー検査
- ✅ 要素検索（XPath/プロパティ指定）
- ✅ クリック操作
- ✅ テキスト入力
- ✅ テキスト/値読み取り
- ✅ 要素待機
- ✅ スクリーンショット撮影

#### CLIプロジェクト (`WPilot.Cli`)
- ✅ すべてのコマンドが実装済み・動作確認済み：
  - `list` - ウィンドウ一覧
  - `inspect` - UI要素ツリー表示
  - `click` - クリック
  - `type` - テキスト入力
  - `read` - テキスト/値読み取り
  - `wait` - 要素待機
  - `screenshot` - スクリーンショット

#### Scriptingライブラリ (`WPilot.Core`)
- ✅ `Script` / `Step` モデル（YAMLスクリプト形式）
- ✅ `ScriptExecutor` - YAMLスクリプト実行エンジン
  - アクション: click / type / read / wait / screenshot / echo
  - 変数展開（`{{varName}}` 形式）
  - 変数定義（`variables:` セクション）
  - readアクションで変数キャプチャ

#### CLIプロジェクト (`WPilot.Cli`)
- ✅ `run` コマンド - YAMLスクリプト実行

#### テスト
- ✅ 72件の単体テスト（全て成功）
  - `SelectorParserTests` (20件)
  - `OperationResultTests` (10件)
  - `AutomationServiceMockTests` (21件)
  - `ScriptExecutorTests` (21件)

## 技術スタック

- **言語**: C# / .NET 8.0 (LTS)
- **UI Automation**: FlaUI 5.0 (UIA3)
- **CLIフレームワーク**: System.CommandLine 2.0.0-beta4
- **スクリプト形式**: YAML (YamlDotNet 16.3.0)
- **テスト**: xUnit + Moq
- **ログ**: Microsoft.Extensions.Logging

## プロジェクト構造

```
WPilot/
├── src/
│   ├── WPilot.Cli/              # CLIエントリポイント
│   │   ├── Program.cs           # コマンド登録・DI構成
│   │   └── Commands/            # 各コマンド実装
│   ├── WPilot.Core/             # ビジネスロジック
│   │   ├── Models/              # ElementInfo, WindowInfo, OperationResult
│   │   ├── Selectors/           # セレクタパーサー
│   │   ├── Scripting/           # YAMLスクリプト実行エンジン（未実装）
│   │   └── Services/            # IAutomationService インターフェース
│   └── WPilot.Automation/       # FlaUI ラッパー
│       └── AutomationService.cs # IAutomationService 実装
└── tests/
    ├── WPilot.Core.Tests/       # Core層の単体テスト
    └── WPilot.Integration.Tests/# 統合テスト

## ビルド・実行

```bash
# ビルド
dotnet build

# ヘルプ表示
dotnet run --project src/WPilot.Cli/WPilot.Cli.csproj -- --help

# コマンドのヘルプ
dotnet run --project src/WPilot.Cli/WPilot.Cli.csproj -- list --help
```

## 配布用バイナリのビルド

`dotnet publish` で .NET ランタイム込みの単一実行ファイル（`wpilot.exe`）を生成します。

```bash
dotnet publish src/WPilot.Cli/WPilot.Cli.csproj \
  -c Release \
  -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:PublishTrimmed=false \
  -o publish/win-x64
```

または発行プロファイルを使用：

```bash
dotnet publish src/WPilot.Cli/WPilot.Cli.csproj \
  -p:PublishProfile=win-x64
```

生成物:
```
publish/win-x64/
└── wpilot.exe   # 配布に必要なのはこのファイルのみ（約157MB、ランタイム込み）
```

> **Note**: パスを通すか `wpilot.exe` を任意のディレクトリに配置するだけで使用可能です。
> `.NET` のインストールは不要です。

## 次のステップ（オプション）

1. **スクリプト機能拡張**
   - 条件分岐（`if` アクション）
   - ループ（`foreach` アクション）
   - ステップ間ディレイ設定（高速実行時の安定性向上）
   - エラー時のリトライ設定

2. **インストーラー作成**
   - MSI / NSIS によるインストーラー
   - PATH への自動追加

## 使用予定の例

```bash
# ウィンドウ一覧
wpilot list

# UI要素ツリー表示
wpilot inspect -p CalculatorApp --depth 3

# クリック操作
wpilot click -p CalculatorApp --name "Two"

# テキスト入力
wpilot type -p MyApp --name "Username" --text "admin" --clear

# テキスト読み取り
wpilot read -p CalculatorApp --xpath "//Text[@AutomationId='CalculatorResults']"

# 要素待機
wpilot wait -p MyApp --name "OK" --timeout 30

# スクリーンショット
wpilot screenshot -p MyApp --output ./result.png

# YAMLスクリプト実行
wpilot run ./scenario.yaml
```

## ライセンス

（未定）
