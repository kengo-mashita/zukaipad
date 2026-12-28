namespace ZukaiPad.Models;

/// <summary>
/// ノードの種別。
/// </summary>
public enum NodeKind
{
    Rect,
    Text,
    Database,
    Group
}

/// <summary>
/// キャンバス上に配置されるノードの純粋なデータ構造（JSON シリアライズ対応）。
/// </summary>
public sealed class DiagramNode
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    public NodeKind Kind { get; set; } = NodeKind.Rect;

    public double X { get; set; }

    public double Y { get; set; }

    public double Width { get; set; }

    public double Height { get; set; }

    public string Text { get; set; } = string.Empty;

    public double FontSize { get; set; } = 14;

    public bool IsAutoWidth { get; set; }

    public NodeColor Color { get; set; } = NodeColor.Default;
}
