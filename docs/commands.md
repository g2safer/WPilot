# WPilot コマンドリファレンス

WPilot は WPF/Windows アプリケーションを CLI から自動操作するツールです。

```
wpilot <コマンド> [オプション]
```

---

## 目次

- [共通概念](#共通概念)
  - [プロセスの指定方法](#プロセスの指定方法)
  - [セレクタ構文](#セレクタ構文)
- [コマンド一覧](#コマンド一覧)
  - [list](#list) — ウィンドウ一覧を表示
  - [inspect](#inspect) — UI 要素ツリーを検査
  - [click](#click) — 要素をクリック
  - [rightclick](#rightclick) — 要素を右クリック
  - [doubleclick](#doubleclick) — 要素をダブルクリック
  - [type](#type) — テキストを入力
  - [read](#read) — テキスト/値を読み取り
  - [key](#key) — キーボードショートカットを送信
  - [select](#select) — リストのアイテムを選択
  - [scroll](#scroll) — スクロール操作
  - [wait](#wait) — 要素の出現を待機
  - [focus](#focus) — ウィンドウをフォーカス
  - [launch](#launch) — プロセスを起動
  - [drag](#drag) — ドラッグ&ドロップ
  - [menu](#menu) — メニュー操作
  - [screenshot](#screenshot) — スクリーンショット撮影
  - [run](#run) — YAML スクリプトを実行
- [キー文字列リファレンス](#キー文字列リファレンス)
- [YAML スクリプトリファレンス](#yaml-スクリプトリファレンス)

---

## 共通概念

### プロセスの指定方法

`--process` (`-p`) オプションは **プロセス名** または **プロセスID** のどちらでも指定できます。

```
# プロセス名で指定（拡張子なし）
--process notepad

# プロセスID で指定
--process 12345
```

プロセス名に複数のウィンドウが存在する場合は、メインウィンドウを持つ最初のプロセスが対象になります。正確に絞り込みたいときはプロセスID を使ってください。

---

### セレクタ構文

要素を指定する方法は 4 種類あります。

#### 1. AutomationId 形式（推奨）

```
#<AutomationId>
```

| 例 | 対象 |
|---|---|
| `#okButton` | AutomationId が `okButton` の要素 |
| `#CalculatorResults` | AutomationId が `CalculatorResults` の要素 |

#### 2. ClassName 形式

```
.<ClassName>
```

| 例 | 対象 |
|---|---|
| `.TextBox` | ClassName が `TextBox` の最初の要素 |

#### 3. プロパティ形式

```
[ControlType][@属性名='値'][@属性名='値']
```

属性名には `name`、`automationid`、`classname`、`controltype`、`enabled`、`helptext` が使えます（大文字小文字不問）。

| 例 | 対象 |
|---|---|
| `Button[@name='OK']` | Name が `OK` のボタン |
| `[@name='ログイン']` | Name が `ログイン` の要素（ControlType 不問） |
| `TextBox[@enabled='true']` | 有効状態のテキストボックス |

#### 4. XPath 形式

```
//要素パス
```

| 例 | 対象 |
|---|---|
| `//Button[@Name='OK']` | XPath で指定 |
| `//Window/Panel/Button[1]` | 階層指定 |

> **優先順位**: `--selector` > `--automationid` > `--name`

---

## コマンド一覧

---

### list

現在実行中のウィンドウ一覧を表示します。

```
wpilot list [--filter <プロセス名>] [--output <形式>]
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--filter` | `-f` | プロセス名でフィルタリング（部分一致） | なし（全件） |
| `--output` | `-o` | 出力形式: `text` または `json` | `text` |

#### 使用例

```bash
# すべてのウィンドウを表示
wpilot list

# メモ帳のウィンドウだけ表示
wpilot list --filter notepad

# JSON 形式で出力（パイプや後処理に便利）
wpilot list --output json

# フィルタ + JSON
wpilot list -f calc -o json
```

#### 出力例（text）

```
検出されたウィンドウ: 3個

プロセスID: 12345
プロセス名: notepad
タイトル: 無題 - メモ帳
応答状態: 応答中
ウィンドウ状態: Normal
--------------------------------------------------
```

---

### inspect

指定プロセスの UI 要素ツリーを検査します。セレクタを調べるときに使います。

```
wpilot inspect --process <プロセス> [--depth <深さ>] [--output <形式>]
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |
| `--depth` | `-d` | 取得する階層の深さ | `3` |
| `--output` | `-o` | 出力形式: `text` または `json` | `text` |

#### 使用例

```bash
# メモ帳の UI ツリーを表示
wpilot inspect --process notepad

# 深さ 5 まで取得
wpilot inspect -p notepad --depth 5

# JSON で出力して保存
wpilot inspect -p calc --output json > elements.json
```

#### 出力例（text）

```
[Window] 無題 - メモ帳
  AutomationId: Notepad
  [MenuBar] アプリケーション
    [MenuItem] ファイル(F)
    [MenuItem] 編集(E)
  [Edit] テキストエディター
    AutomationId: 15
    ClassName: RichEditD2DPT
    IsEnabled: True
```

> **ヒント**: `--depth 1` でトップレベルのみ確認、`--depth 5` 以上で深い階層を確認できます。

---

### click

UI 要素をクリックします。

```
wpilot click --process <プロセス> (--selector <セレクタ> | --automationid <ID> | --name <名前>)
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |
| `--selector` | `-s` | セレクタ文字列 | いずれか必須 |
| `--automationid` | `-a` | AutomationId | いずれか必須 |
| `--name` | `-n` | 要素名（Name プロパティ） | いずれか必須 |

#### 使用例

```bash
# AutomationId でクリック（最もシンプル・確実）
wpilot click --process calc --automationid num5Button

# 要素名でクリック
wpilot click --process notepad --name "ファイル(F)"

# セレクタ形式でクリック
wpilot click -p calc --selector "Button[@name='=']"

# XPath でクリック
wpilot click -p myapp --selector "//Button[@AutomationId='submitBtn']"
```

---

### rightclick

UI 要素を右クリックします。コンテキストメニューの表示などに使います。

```
wpilot rightclick --process <プロセス> (--selector <セレクタ> | --automationid <ID> | --name <名前>)
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |
| `--selector` | `-s` | セレクタ文字列 | いずれか必須 |
| `--automationid` | `-a` | AutomationId | いずれか必須 |
| `--name` | `-n` | 要素名 | いずれか必須 |

#### 使用例

```bash
# ファイルを右クリックしてコンテキストメニューを開く
wpilot rightclick --process explorer --name "document.txt"

# AutomationId で右クリック
wpilot rightclick -p myapp --automationid listItem1
```

---

### doubleclick

UI 要素をダブルクリックします。ファイルを開く・アイテムを編集モードにする場合などに使います。

```
wpilot doubleclick --process <プロセス> (--selector <セレクタ> | --automationid <ID> | --name <名前>)
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |
| `--selector` | `-s` | セレクタ文字列 | いずれか必須 |
| `--automationid` | `-a` | AutomationId | いずれか必須 |
| `--name` | `-n` | 要素名 | いずれか必須 |

#### 使用例

```bash
# リストアイテムをダブルクリック
wpilot doubleclick --process myapp --automationid listItem1

# 名前でダブルクリック
wpilot doubleclick -p explorer --name "フォルダ名"
```

---

### type

テキストフィールドにテキストを入力します。

```
wpilot type --process <プロセス> (--selector | --automationid | --name) --text <テキスト> [--clear]
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |
| `--selector` | `-s` | セレクタ文字列 | いずれか必須 |
| `--automationid` | `-a` | AutomationId | いずれか必須 |
| `--name` | `-n` | 要素名 | いずれか必須 |
| `--text` | `-t` | 入力するテキスト | **必須** |
| `--clear` | `-c` | 入力前に既存テキストをクリア | `false` |

#### 使用例

```bash
# テキストボックスに文字を追記
wpilot type --process notepad --automationid 15 --text "Hello, World!"

# クリアしてから入力
wpilot type -p myapp --automationid inputField --text "新しい値" --clear

# 名前でテキストボックスを指定
wpilot type -p myapp --name "検索" --text "キーワード"
```

---

### read

UI 要素のテキストや値を読み取って標準出力に表示します。スクリプトと組み合わせてデータ取得に使えます。

```
wpilot read --process <プロセス> (--selector | --automationid | --name)
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |
| `--selector` | `-s` | セレクタ文字列 | いずれか必須 |
| `--automationid` | `-a` | AutomationId | いずれか必須 |
| `--name` | `-n` | 要素名 | いずれか必須 |

#### 使用例

```bash
# 電卓の結果を読み取る
wpilot read --process calc --automationid CalculatorResults

# シェルスクリプトで変数に格納
RESULT=$(wpilot read -p calc --automationid CalculatorResults)
echo "計算結果: $RESULT"
```

#### 読み取りの優先順位

内部では以下の優先順位でテキストを取得します:

1. Text パターン（テキストドキュメント）
2. Value パターン（テキストボックス等）
3. Name プロパティ（ラベル・ボタン等）

---

### key

ウィンドウにキーボードショートカットやキー入力を送信します。

```
wpilot key --process <プロセス> --keys <キー文字列>
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |
| `--keys` | `-k` | 送信するキー文字列 | **必須** |

#### 使用例

```bash
# コピー
wpilot key --process notepad --keys "{Ctrl+C}"

# 保存
wpilot key -p notepad --keys "{Ctrl+S}"

# テキストを入力してから Enter
wpilot key -p myapp --keys "Hello{Enter}"

# Alt+F4 でウィンドウを閉じる
wpilot key -p notepad --keys "{Alt+F4}"

# Tab キーでフォーカス移動
wpilot key -p myapp --keys "{Tab}{Tab}"
```

キー文字列の書き方は [キー文字列リファレンス](#キー文字列リファレンス) を参照してください。

---

### select

コンボボックス・リストボックスからアイテムを選択します。

```
wpilot select --process <プロセス> (--selector | --automationid | --name) --item <アイテム名>
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |
| `--selector` | `-s` | セレクタ文字列 | いずれか必須 |
| `--automationid` | `-a` | AutomationId | いずれか必須 |
| `--name` | `-n` | コンボボックス/リストボックスの要素名 | いずれか必須 |
| `--item` | `-i` | 選択するアイテムのテキスト（大文字小文字不問） | **必須** |

#### 使用例

```bash
# ドロップダウンから "Option A" を選択
wpilot select --process myapp --automationid comboBox1 --item "Option A"

# リストボックスからアイテムを選択
wpilot select -p myapp --name "フォント" --item "游ゴシック"
```

---

### scroll

要素をスクロールします。

```
wpilot scroll --process <プロセス> (--selector | --automationid | --name) --direction <方向> [--amount <回数>]
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |
| `--selector` | `-s` | セレクタ文字列 | いずれか必須 |
| `--automationid` | `-a` | AutomationId | いずれか必須 |
| `--name` | `-n` | 要素名 | いずれか必須 |
| `--direction` | `-d` | スクロール方向: `up` / `down` / `left` / `right` | **必須** |
| `--amount` | — | スクロール回数 | `1` |

#### 使用例

```bash
# リストを 3 回下にスクロール
wpilot scroll --process myapp --automationid listView --direction down --amount 3

# 横スクロール
wpilot scroll -p myapp --automationid dataGrid --direction right --amount 5

# 1 回上にスクロール
wpilot scroll -p myapp --name "ログ一覧" --direction up
```

> **内部動作**: ScrollPattern が使えない要素ではマウスホイールでフォールバックします（`left`/`right` はホイール未対応のためその場合は失敗します）。

---

### wait

指定した要素が画面に表示されるまで待機します。非同期で要素が現れる場面（ダイアログ表示、ロード完了など）で使います。

```
wpilot wait --process <プロセス> (--selector | --automationid | --name) [--timeout <秒>]
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |
| `--selector` | `-s` | セレクタ文字列 | いずれか必須 |
| `--automationid` | `-a` | AutomationId | いずれか必須 |
| `--name` | `-n` | 要素名 | いずれか必須 |
| `--timeout` | `-t` | タイムアウト秒数 | `30` |

#### 使用例

```bash
# OK ボタンが表示されるまで最大 10 秒待機
wpilot wait --process myapp --automationid okButton --timeout 10

# 30 秒（デフォルト）待機
wpilot wait -p myapp --name "処理完了"

# ダイアログのタイトルが出るまで待機
wpilot wait -p myapp --selector "[@name='確認']"
```

> タイムアウトすると終了コード 1 で失敗します。シェルスクリプトでは `if ! wpilot wait ...; then` で判定できます。

---

### focus

ウィンドウを最前面に表示してフォーカスを設定します。最小化されていた場合は自動的に復元します。

```
wpilot focus --process <プロセス>
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |

#### 使用例

```bash
# メモ帳を最前面に表示
wpilot focus --process notepad

# PID で指定
wpilot focus -p 12345
```

---

### launch

実行ファイルを起動し、ウィンドウが表示されるまで待機します。起動後にプロセス情報を標準出力に表示します。

```
wpilot launch --path <実行ファイルパス> [--args <引数>] [--timeout <秒>]
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--path` | — | 起動する実行ファイルのパス | **必須** |
| `--args` | — | コマンドライン引数 | なし |
| `--timeout` | `-t` | ウィンドウ表示待機タイムアウト秒数 | `10` |

#### 使用例

```bash
# メモ帳を起動
wpilot launch --path notepad.exe

# 引数付きで起動
wpilot launch --path notepad.exe --args "C:\Users\user\document.txt"

# フルパスで起動、タイムアウト 30 秒
wpilot launch --path "C:\Program Files\MyApp\myapp.exe" --timeout 30
```

#### 出力例

```
プロセス起動完了: notepad (PID: 12345)
  プロセスID: 12345
  プロセス名: notepad
  タイトル: 無題 - メモ帳
```

---

### drag

ある要素から別の要素へドラッグ&ドロップします。

```
wpilot drag --process <プロセス> --from <セレクタ> --to <セレクタ>
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |
| `--from` | — | ドラッグ元要素のセレクタ | **必須** |
| `--to` | — | ドロップ先要素のセレクタ | **必須** |

> `--from` / `--to` にはセレクタ文字列を直接渡します（AutomationId の場合は `#id` 形式）。

#### 使用例

```bash
# タスクをドラッグ&ドロップ
wpilot drag --process myapp --from "#taskItem1" --to "#doneColumn"

# 名前形式のセレクタ
wpilot drag -p myapp --from "[@name='ファイルA']" --to "[@name='フォルダB']"
```

---

### menu

メニューバーのアイテムを操作します。`>` 区切りで階層パスを指定します。

```
wpilot menu --process <プロセス> --path <メニューパス>
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |
| `--path` | — | メニューパス（`>` 区切り） | **必須** |

#### 使用例

```bash
# ファイル > 保存
wpilot menu --process notepad --path "ファイル > 保存"

# File > Save As（英語メニュー）
wpilot menu -p myapp --path "File > Save As"

# 3 階層のメニュー
wpilot menu -p myapp --path "ツール > オプション > 詳細設定"
```

> `>` の前後にスペースを入れてもなくても動作します。

---

### screenshot

ウィンドウのスクリーンショットを PNG ファイルとして保存します。

```
wpilot screenshot --process <プロセス> [--output <ファイルパス>]
```

#### オプション

| オプション | 短縮形 | 説明 | デフォルト |
|---|---|---|---|
| `--process` | `-p` | 対象プロセス名または ID | **必須** |
| `--output` | `-o` | 保存先ファイルパス（.png） | `screenshot_yyyyMMdd_HHmmss.png` |

#### 使用例

```bash
# デフォルトのファイル名で保存
wpilot screenshot --process notepad

# ファイル名を指定して保存
wpilot screenshot -p myapp --output result.png

# フルパスで保存
wpilot screenshot -p myapp -o "C:\Screenshots\before.png"
```

---

### run

YAML 形式のスクリプトファイルを読み込んで順番に実行します。

```
wpilot run <スクリプトファイル>
```

#### 引数

| 引数 | 説明 |
|---|---|
| `<スクリプトファイル>` | 実行する YAML ファイルのパス |

#### 使用例

```bash
# スクリプトを実行
wpilot run automation.yaml

# フルパスで指定
wpilot run "C:\scripts\login_flow.yaml"
```

YAML スクリプトの書き方は [YAML スクリプトリファレンス](#yaml-スクリプトリファレンス) を参照してください。

---

## キー文字列リファレンス

`key` コマンドの `--keys` オプションで使うキー文字列の書き方です。

### 基本ルール

| 書き方 | 意味 |
|---|---|
| `Hello` | 通常文字を 1 文字ずつ入力 |
| `{Enter}` | 特殊キーを `{}` で囲む |
| `{Ctrl+C}` | 修飾キー + キー を `+` でつなぐ |
| `{Ctrl+Shift+S}` | 複数の修飾キー |
| `Hello{Enter}` | 通常文字と特殊キーの混合 |

### 修飾キー

| 記述 | キー |
|---|---|
| `Ctrl` または `Control` | Ctrl キー |
| `Alt` | Alt キー |
| `Shift` | Shift キー |
| `Win` または `Windows` | Windows キー |

### 特殊キー一覧

| 記述 | キー |
|---|---|
| `Enter` または `Return` | Enter |
| `Tab` | Tab |
| `Escape` または `Esc` | Escape |
| `Space` | スペース |
| `Backspace` または `BS` | Backspace |
| `Delete` または `Del` | Delete |
| `Insert` または `Ins` | Insert |
| `Home` | Home |
| `End` | End |
| `PageUp` または `PgUp` | Page Up |
| `PageDown` または `PgDn` | Page Down |
| `Up` / `Down` / `Left` / `Right` | 矢印キー |
| `F1` ～ `F12` | ファンクションキー |
| `A` ～ `Z` | アルファベットキー |

### 使用例

```bash
# 全選択してコピー
wpilot key -p notepad --keys "{Ctrl+A}{Ctrl+C}"

# 名前を付けて保存（Alt+F → A）
wpilot key -p notepad --keys "{Alt+F}A"

# ダイアログに文字を入力して確定
wpilot key -p myapp --keys "report_2024{Enter}"

# Shift+Tab で前のフォーカスに移動
wpilot key -p myapp --keys "{Shift+Tab}"
```

---

## YAML スクリプトリファレンス

`run` コマンドで実行できる YAML スクリプトの仕様です。

### 基本構造

```yaml
name: スクリプト名
process: notepad          # プロセス名またはPID
variables:                # 変数定義（省略可）
  username: admin
  password: secret
steps:
  - action: click
    automationId: okButton
  - action: type
    automationId: inputField
    text: Hello
```

### トップレベルフィールド

| フィールド | 説明 | 必須 |
|---|---|---|
| `name` | スクリプトの名前（ログに表示） | 推奨 |
| `process` | 対象プロセス名または ID | **必須** |
| `variables` | 変数の初期値（キーバリュー形式） | 省略可 |
| `steps` | 実行するステップのリスト | **必須** |

### 変数展開

`{{変数名}}` の形式で変数を展開できます。

```yaml
variables:
  username: admin

steps:
  - action: type
    automationId: usernameField
    text: "{{username}}"
```

`read` アクションで取得した値を変数に格納することもできます。

```yaml
steps:
  - action: read
    automationId: resultLabel
    variable: result         # result 変数に格納
  - action: echo
    message: "結果: {{result}}"
```

---

### アクション一覧

#### click — 要素をクリック

```yaml
- action: click
  automationId: submitButton   # いずれか必須
  # name: OK
  # selector: "Button[@name='OK']"
```

#### type — テキストを入力

```yaml
- action: type
  automationId: inputField
  text: "入力するテキスト"
  clear: true          # 省略可（デフォルト: false）
```

#### read — テキストを読み取り

```yaml
- action: read
  automationId: resultLabel
  variable: myVar      # 省略可（変数に格納しない場合は省略）
```

#### wait — 要素が表示されるまで待機

```yaml
- action: wait
  automationId: confirmDialog
  timeout: 15          # 省略可（デフォルト: 10 秒）
```

#### screenshot — スクリーンショット撮影

```yaml
- action: screenshot
  output: result.png   # 必須
```

#### echo — メッセージを表示

```yaml
- action: echo
  message: "処理が完了しました: {{result}}"
```

---

### スクリプト例

#### 電卓で計算してキャプチャ

```yaml
name: 電卓テスト
process: calc
steps:
  - action: click
    automationId: num5Button
  - action: click
    automationId: plusButton
  - action: click
    automationId: num3Button
  - action: click
    automationId: equalButton
  - action: read
    automationId: CalculatorResults
    variable: answer
  - action: echo
    message: "答え: {{answer}}"
  - action: screenshot
    output: calc_result.png
```

#### ログインフォームに入力

```yaml
name: ログイン自動化
process: myapp
variables:
  username: testuser
  password: pass1234
steps:
  - action: wait
    automationId: loginDialog
    timeout: 10
  - action: click
    automationId: usernameField
  - action: type
    automationId: usernameField
    text: "{{username}}"
    clear: true
  - action: type
    automationId: passwordField
    text: "{{password}}"
    clear: true
  - action: click
    automationId: loginButton
  - action: wait
    automationId: mainWindow
    timeout: 15
  - action: screenshot
    output: after_login.png
```

---

## 終了コード

| コード | 意味 |
|---|---|
| `0` | 成功 |
| `1` | エラー（プロセス/要素が見つからない、タイムアウトなど） |
