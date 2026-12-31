[English](README.md) | 日本語

# ZukaiPad

[![CI](https://github.com/kengo-mashita/zukaipad/actions/workflows/ci.yml/badge.svg)](https://github.com/kengo-mashita/zukaipad/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
![.NET 10 / WinUI 3](https://img.shields.io/badge/.NET_10-WinUI_3-512BD4)
![Windows 11](https://img.shields.io/badge/Windows-11-0078D6)

Windows 11 向けのローカルファーストな図解デスクトップアプリ（**WinUI 3** / **.NET 10**）。  
エンジニアがキーボード主導でアーキテクチャ図・構成図を素早く描き、プレーンテキストを配置できることを最優先に設計しています。

![ZukaiPad ダークテーマ](docs/screenshot-dark.png)

<details>
<summary>ライトテーマのスクリーンショット</summary>

![ZukaiPad ライトテーマ](docs/screenshot-light.png)

</details>

## 主な特徴

- **キーボード主導の高速操作**: 単一キーのツール切替（`V` / `R` / `D` / `G` / `A` / `L` / `T`）、カラー切替（`1`〜`6`）、文字サイズ調整（`[` / `]`）、Undo / Redo（`Ctrl+Z` / `Ctrl+Y`）、即座のテキスト編集（`Enter` / `F2`）に対応。
- **テキスト入力を妨げない設計**: `TextBox` で編集中は常に文字入力が優先され、単一キーのツール切替やキャンバス操作が誤発火しません。
- **WinUI 3 標準コントロールによるネイティブ描画**: 外部描画エンジンを使わず `Canvas` / `Border` / `TextBlock` / `TextBox` / `Line` / `Path` で構成。Windows 11 の Mica 背景、ダーク／ライトテーマ切替、`CommandBarFlyout` 右クリックメニューを備えています。
- **ローカル JSON 保存**: UTF-8 / camelCase のクリーンなローカル JSON で保存。エッジ（矢印・線）は座標直書きではなく `fromNodeId` / `toNodeId` の接続関係で保持し、ノードの移動・リサイズにリアルタイム追従します。
- **ワンアクションの PNG 出力**: 選択枠やハンドルを除いた図の範囲を余白付き PNG としてクリップボードへコピー（`Ctrl+Shift+C`）またはファイル出力（`Ctrl+Shift+E`）できます。

## クイックスタート

### 動作要件

- Windows 10 (1809 以降) または Windows 11（x64 / x86 / ARM64）
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### ビルド・起動

```powershell
git clone https://github.com/kengo-mashita/zukaipad.git
cd zukaipad
dotnet build -p:Platform=x64
dotnet run -p:Platform=x64
```

## キーボードショートカット一覧

### ツール切替

| キー | 動作 |
|---|---|
| `V` | `Select`（選択・移動・リサイズ） |
| `R` | `Rect`（矩形） |
| `D` | `DB`（データベース / 円柱） |
| `G` | `Group`（境界枠・背面コンテナ） |
| `A` | `Arrow`（矢印接続） |
| `L` | `Line`（線接続・矢印なし） |
| `T` | `Text`（プレーンテキスト） |
| `Esc` | 編集確定 → 作成/移動/リサイズのキャンセル → `Select` 復帰 → 選択解除 |

### 選択・編集・削除

| キー | 動作 |
|---|---|
| `Enter` / `F2` | 選択中ノードのテキスト編集を開始（単一選択時） |
| `Ctrl+A` | 全ノードを選択 |
| `Ctrl+D` | 選択中ノードを複製（複数選択時は内側の接続線も複製） |
| `Delete` | 選択中のノードまたは矢印を削除（ノード削除時は接続矢印も連鎖削除） |

### テキスト編集中

| キー | 動作 |
|---|---|
| `Enter` | 改行 |
| `Esc` / `Ctrl+Enter` | 編集を確定して戻る |

> テキスト編集中は単一キーのツール切替（`V` / `R` / `A` / `T` 等）や `Delete`、`Ctrl+Z` / `Ctrl+Y` / `Ctrl+C` 等より文字入力が優先されます。

### 文字サイズ（12 / 14 / 18 / 24 px）・カラー

| キー | 動作 |
|---|---|
| `]` / `+` / `=` / `Ctrl++` | 選択中ノードの文字サイズを 1 段階大きくする |
| `[` / `-` / `Ctrl+-` | 選択中ノードの文字サイズを 1 段階小さくする |
| `1` 〜 `6` | 選択中ノードの色を切替（`1`: Default / `2`: Blue / `3`: Emerald / `4`: Amber / `5`: Purple / `6`: Rose） |

### 履歴

| キー | 動作 |
|---|---|
| `Ctrl+Z` | 元に戻す（Undo・最大 100 ステップ） |
| `Ctrl+Y` / `Ctrl+Shift+Z` | やり直す（Redo） |

### ファイル・PNG 出力

| キー | 動作 |
|---|---|
| `Ctrl+N` | 新規作成 |
| `Ctrl+O` | JSON ファイルを開く |
| `Ctrl+S` | 保存（編集中も有効） |
| `Ctrl+Shift+S` | 名前を付けて保存 |
| `Ctrl+Shift+C` | 図の範囲を余白付き PNG でクリップボードへコピー（選択枠・ハンドルは除外） |
| `Ctrl+Shift+E` | 図の範囲を余白付き PNG ファイルとして保存 |

## マウス操作の要点

- **`Rect` / `DB` / `Group`**: クリックで既定サイズ配置、ドラッグで任意サイズ配置。
- **`Text`**: クリックで配置＆そのまま入力開始。初期状態は文字幅に自動フィット（`NoWrap`）し、左右ハンドルをドラッグすると固定幅・折り返しありに切り替わります。
- **`Arrow` / `Line`**: ノード A → B へドラッグ接続、または A をクリック → B をクリックで接続。ノード移動・リサイズにリアルタイムで追従します。
- **`Select`**: クリックで単一選択、`Shift+クリック` で複数選択の追加・解除、空白ドラッグで矩形囲み選択（`Group` は完全に囲んだ場合のみ選択、`Shift+ドラッグ` で追加選択）。ドラッグで一括移動、単一選択時のハンドルでリサイズ（`Rect` / `DB` / `Group` は四隅、`Text` は左右）、ダブルクリックでテキスト編集。
- **右クリック（`CommandBarFlyout`）**:
  - **単一ノード上**: 上段アイコンバー（`Edit Text` / `Duplicate` / `Connect Arrow` / `Connect Line` / `Delete`）、インラインの色ドット・文字サイズボタン、`Convert to`（`Rect`・`DB`・`Group`、または `Text` ノード時は `Auto-fit Width`）、`Bring to Front` / `Send to Back`、`Disconnect Arrows`。
  - **複数選択上**: `Duplicate` / `Delete`、インライン色・文字サイズ、`Match Width` / `Match Height` / `Match Size`（選択中の最大値揃え）、`Distribute Horizontally` / `Distribute Vertically`（3 つ以上で等間隔配置）、`Align`（左・中央・右・上・上下中央・下揃え）、`Disconnect Arrows`（上部フローティングバーからも操作可能）。
  - **接続線上**: `Reverse Direction`（矢印時のみ） / `Delete`、インラインの `Arrow` / `Line` 切替、`Select Source` / `Select Target`。
  - **空白キャンバス上**: `Add Rect` / `Add DB` / `Add Group` / `Add Text`、および `Undo` / `Redo` / `Select All` / `Copy PNG` / `Export PNG...`（テキスト編集中は標準のコピー／貼り付けメニュー）。
- **配置・編集後のモード復帰**: 図形配置・矢印接続・テキスト編集の完了後は自動で `Select` モードに戻ります。テキスト編集中に空白をクリックすると編集確定のみ行われ、空のまま確定した新規 `Text` ノードは自動で削除されます。

## 保存データ形式（JSON）

UTF-8 / camelCase のローカル JSON で保存されます。エッジは座標を直書きせず、`fromNodeId` / `toNodeId` の接続関係のみを保持します。

```json
{
  "version": 1,
  "nodes": [
    {
      "id": "node-gateway",
      "kind": "Rect",
      "x": 338,
      "y": 274,
      "width": 142,
      "height": 78,
      "text": "API Gateway\n(HTTPS)",
      "fontSize": 14,
      "isAutoWidth": false,
      "color": "Blue"
    }
  ],
  "edges": [
    {
      "id": "e1",
      "fromNodeId": "node-client",
      "toNodeId": "node-gateway",
      "kind": "Arrow"
    }
  ]
}
```

## ディレクトリ構成・開発

```text
Models/       純粋なデータ構造（DiagramDocument, DiagramNode, DiagramEdge, ToolMode, NodeColor）
ViewModels/   MVVM 状態管理・座標計算・選択ロジック（CommunityToolkit.Mvvm）
Views/        WinUI 3 XAML および入力受け取りに限定したコードビハインド
Services/     ローカル JSON 保存/読込・PNG クリップボード/ファイル出力
```

クローン直後の環境では、`main` への直接コミット／プッシュを防ぐローカルフックを有効化してください。

```powershell
git config core.hooksPath .githooks
```

## ライセンス

[MIT](LICENSE)
