namespace ZukaiPad.Models;

/// <summary>
/// エッジの先端種別（片矢印 / ただの線）。
/// </summary>
public enum EdgeKind
{
    Arrow,
    Line
}

/// <summary>
/// ノード同士を結ぶエッジ（矢印・線）の純粋なデータ構造（JSON シリアライズ対応）。
/// 座標は直書きせず、接続元・接続先ノードの ID で関係を保持する。
/// </summary>
public sealed class DiagramEdge
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    public string FromNodeId { get; init; } = string.Empty;

    public string ToNodeId { get; init; } = string.Empty;

    public EdgeKind Kind { get; set; } = EdgeKind.Arrow;
}
