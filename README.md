# ZukaiPad

Windows 11 向けのローカルファーストな図解デスクトップアプリ（WinUI 3 / .NET 10）。
キーボード主導でアーキテクチャ図・構成図を素早く描き、プレーンテキストを配置できます。

## ビルド・起動

```powershell
dotnet build
dotnet run
```

---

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

> テキスト編集中は単一キーのツール切替や `Delete`、`Ctrl+Z` / `Ctrl+Y` / `Ctrl+C` 等はテキスト入力を優先します。

### 文字サイズ（12 / 14 / 18 / 24px）・カラー
| キー | 動作 |
|---|---|
| `]` / `+` / `=` / `Ctrl++` | 選択中ノードの文字サイズを 1 段階大きくする |
| `[` / `-` / `Ctrl+-` | 選択中ノードの文字サイズを 1 段階小さくする |
| `1` 〜 `6` | 選択中ノードの色を切替（1: Default / 2: Blue / 3: Emerald / 4: Amber / 5: Purple / 6: Rose） |

### 履歴
| キー | 動作 |
|---|---|
| `Ctrl+Z` | 元に戻す（Undo・最大 100 ステップ） |
| `Ctrl+Y` / `Ctrl+Shift+Z` | やり直す（Redo） |

### ファイル・出力
| キー | 動作 |
|---|---|
| `Ctrl+N` | 新規作成 |
| `Ctrl+O` | JSON ファイルを開く |
| `Ctrl+S` | 保存（編集中も有効） |
| `Ctrl+Shift+S` | 名前を付けて保存 |
| `Ctrl+Shift+C` | 図の範囲を余白付き PNG でクリップボードへコピー（選択枠・ハンドルは除外） |
| `Ctrl+Shift+E` | 図の範囲を余白付き PNG ファイルとして保存 |

---

## マウス操作の要点

- **`Rect` / `DB` / `Group`**: クリックで既定サイズ配置、ドラッグで任意サイズ配置。
- **`Text`**: クリックで配置＆そのまま入力開始。初期状態は文字幅に自動フィット（`NoWrap`）し、左右ハンドルをドラッグすると固定幅・折り返しありに切り替わります。
- **`Arrow` / `Line`**: ノード A → B へドラッグ接続、または A をクリック → B をクリックで接続。ノード移動・リサイズにリアルタイムで追従します。
- **`Select`**: クリックで単一選択、`Shift+クリック` で複数選択の追加・解除、空白ドラッグで矩形囲み選択（`Group` は完全に囲んだ場合のみ選択、`Shift+ドラッグ` で追加選択）。ドラッグで一括移動、単一選択時のハンドルでリサイズ（`Rect` / `DB` / `Group` は四隅、`Text` は左右）、ダブルクリックでテキスト編集。
- **右クリック**: Windows 11 風 `CommandBarFlyout` を表示。単一ノード上では上段アイコンバー（`Edit Text` / `Duplicate` / `Connect Arrow` / `Connect Line` / `Delete`）、インラインの色ドット・文字サイズボタン、`Convert to`（`Rect`・`DB`・`Group`、または `Text` ノード時は `Auto-fit Width`）、`Bring to Front` / `Send to Back`、`Disconnect Arrows`。複数選択上では `Duplicate` / `Delete`、インライン色・文字サイズ、`Match Width` / `Match Height` / `Match Size`（選択中の最大値揃え）、`Distribute Horizontally` / `Distribute Vertically`（3 つ以上で等間隔配置）、`Align`（左・中央・右・上・上下中央・下揃え）、`Disconnect Arrows`（上部フローティングバーからも操作可能）。接続線上では `Reverse Direction`（矢印時のみ） / `Delete`、インラインの `Arrow` / `Line` 切替、`Select Source` / `Select Target`。空白キャンバス上では上段に `Add Rect` / `Add DB` / `Add Group` / `Add Text`、下段に `Undo` / `Redo` / `Select All` / `Copy PNG` / `Export PNG...`（テキスト編集中は標準のコピー／貼り付けメニュー）。
- **配置・編集後のモード復帰**: 図形配置・矢印接続・テキスト編集の完了後は自動で `Select` モードに戻ります。テキスト編集中に空白をクリックすると編集確定のみ行われ、空のまま確定した新規 `Text` ノードは自動で削除されます。

---

## 保存データ形式（JSON）

UTF-8 / camelCase のローカル JSON で保存されます。エッジは座標を直書きせず、`fromNodeId` / `toNodeId` の接続関係のみを保持します。
