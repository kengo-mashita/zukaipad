English | [日本語](README.ja.md)

# ZukaiPad

[![CI](https://github.com/kengo-mashita/zukaipad/actions/workflows/ci.yml/badge.svg)](https://github.com/kengo-mashita/zukaipad/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
![.NET 10 / WinUI 3](https://img.shields.io/badge/.NET_10-WinUI_3-512BD4)
![Windows 11](https://img.shields.io/badge/Windows-11-0078D6)

A local-first diagramming desktop app for Windows 11 built with **WinUI 3** and **.NET 10**.  
Designed for engineers to sketch architecture diagrams and place plain-text annotations rapidly with keyboard-first controls.

![ZukaiPad Dark Theme](docs/screenshot-dark.png)

<details>
<summary>Light Theme Screenshot</summary>

![ZukaiPad Light Theme](docs/screenshot-light.png)

</details>

## Highlights

- **Keyboard-first workflow**: Single-key tool switching (`V`, `R`, `D`, `G`, `A`, `L`, `T`), quick color switching (`1`–`6`), font sizing (`[` / `]`), undo/redo (`Ctrl+Z` / `Ctrl+Y`), and instant text editing (`Enter` / `F2`).
- **Safe text input**: While editing inside a `TextBox`, typing always takes priority—single-key tool shortcuts and canvas actions never hijack text input.
- **Native WinUI 3 rendering**: Pure WinUI 3 controls (`Canvas`, `Border`, `TextBlock`, `TextBox`, `Line`, `Path`) with Windows 11 Mica backdrop, Dark/Light theme toggle, and native `CommandBarFlyout` context menus.
- **Local-first JSON storage**: Saves clean UTF-8 camelCase JSON files where edges reference `fromNodeId` / `toNodeId` rather than hardcoded coordinates, so connections track node moves and resizes in real time.
- **Instant PNG export**: Copy the diagram bounds (with padding and without selection handles) directly to the clipboard (`Ctrl+Shift+C`) or export as a PNG file (`Ctrl+Shift+E`).

## Quick Start

### Prerequisites

- Windows 10 (1809+) or Windows 11 (x64 / x86 / ARM64)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Build & Run

```powershell
git clone https://github.com/kengo-mashita/zukaipad.git
cd zukaipad
dotnet build -p:Platform=x64
dotnet run -p:Platform=x64
```

## Keyboard Shortcuts

### Tool Switching

| Key | Action |
|---|---|
| `V` | `Select` (select, move, resize) |
| `R` | `Rect` (rectangle node) |
| `D` | `DB` (database / cylinder node) |
| `G` | `Group` (boundary frame / background container) |
| `A` | `Arrow` (directional arrow connector) |
| `L` | `Line` (undirected line connector) |
| `T` | `Text` (plain-text label) |
| `Esc` | Commit text edit → cancel create/move/resize → return to `Select` → clear selection |

### Selection, Editing & Deletion

| Key | Action |
|---|---|
| `Enter` / `F2` | Start editing text on the selected node (single selection) |
| `Ctrl+A` | Select all nodes |
| `Ctrl+D` | Duplicate selected nodes (also duplicates internal edges on multi-select) |
| `Delete` | Delete selected nodes or edges (deleting a node cascades to connected edges) |

### While Editing Text

| Key | Action |
|---|---|
| `Enter` | Insert newline |
| `Esc` / `Ctrl+Enter` | Commit edit and exit text mode |

> While editing text, normal typing takes priority over single-key shortcuts (`V`, `R`, `A`, `T`, etc.), `Delete`, `Ctrl+Z` / `Ctrl+Y`, and `Ctrl+C`.

### Font Size (12 / 14 / 18 / 24 px) & Colors

| Key | Action |
|---|---|
| `]` / `+` / `=` / `Ctrl++` | Increase font size of selected nodes by one step |
| `[` / `-` / `Ctrl+-` | Decrease font size of selected nodes by one step |
| `1` – `6` | Set color of selected nodes (`1`: Default, `2`: Blue, `3`: Emerald, `4`: Amber, `5`: Purple, `6`: Rose) |

### History

| Key | Action |
|---|---|
| `Ctrl+Z` | Undo (up to 100 steps) |
| `Ctrl+Y` / `Ctrl+Shift+Z` | Redo |

### File & PNG Export

| Key | Action |
|---|---|
| `Ctrl+N` | New diagram |
| `Ctrl+O` | Open JSON file |
| `Ctrl+S` | Save (also works while editing text) |
| `Ctrl+Shift+S` | Save As |
| `Ctrl+Shift+C` | Copy diagram bounds to clipboard as padded PNG (excludes selection chrome) |
| `Ctrl+Shift+E` | Export diagram bounds as padded PNG file |

## Mouse Interactions

- **`Rect` / `DB` / `Group`**: Click to place at default size, or drag to draw a custom size.
- **`Text`**: Click to place and start typing immediately. Starts in auto-fit width (`NoWrap`); dragging the left or right handle switches to fixed-width wrapping.
- **`Arrow` / `Line`**: Drag from node A to node B, or click A then click B. Edges dynamically follow node movement and resizing.
- **`Select`**: Click for single selection, `Shift+Click` to toggle multi-selection, drag on empty canvas for marquee selection (`Group` nodes are selected only when fully enclosed; `Shift+Drag` adds to selection). Drag to move selected nodes together, drag handles to resize (four corners for `Rect` / `DB` / `Group`, left/right for `Text`), and double-click to edit text.
- **Right-click (`CommandBarFlyout`)**:
  - **Single node**: Top icon bar (`Edit Text`, `Duplicate`, `Connect Arrow`, `Connect Line`, `Delete`), inline color swatches and font-size buttons, `Convert to` (`Rect` / `DB` / `Group`, or `Auto-fit Width` for `Text`), `Bring to Front` / `Send to Back`, and `Disconnect Arrows`.
  - **Multi-select**: `Duplicate`, `Delete`, inline colors and font sizes, `Match Width` / `Match Height` / `Match Size`, `Distribute Horizontally` / `Distribute Vertically` (3+ nodes), `Align` (left / center / right / top / middle / bottom), and `Disconnect Arrows` (also accessible from the floating multi-select bar).
  - **Edge**: `Reverse Direction` (arrows only), `Delete`, inline `Arrow` / `Line` switch, `Select Source`, and `Select Target`.
  - **Empty canvas**: `Add Rect`, `Add DB`, `Add Group`, `Add Text`, plus `Undo`, `Redo`, `Select All`, `Copy PNG`, and `Export PNG...`.
- **Auto-return to `Select`**: After placing a shape, drawing an edge, or finishing a text edit, the active tool automatically returns to `Select`. Clicking empty space while editing commits the text, and empty newly created `Text` nodes are automatically removed.

## Local JSON Format

Diagrams are saved as UTF-8 camelCase JSON. Edges store node ID relationships (`fromNodeId` / `toNodeId`) rather than raw coordinates:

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

## Project Structure & Development

```text
Models/       Pure data models (DiagramDocument, DiagramNode, DiagramEdge, ToolMode, NodeColor)
ViewModels/   MVVM state management and layout/selection logic (CommunityToolkit.Mvvm)
Views/        WinUI 3 XAML and thin pointer/keyboard code-behind
Services/     Local JSON serialization and PNG clipboard/file export
```

When contributing locally, enable the repository Git hooks so direct commits/pushes to `main` are guarded:

```powershell
git config core.hooksPath .githooks
```

## License

[MIT](LICENSE)
