namespace ZukaiPad.Models;

/// <summary>
/// 図解ドキュメント全体のルートデータ構造（JSON シリアライズ対応）。
/// </summary>
public sealed class DiagramDocument
{
    public int Version { get; init; } = 1;

    public List<DiagramNode> Nodes { get; init; } = new();

    public List<DiagramEdge> Edges { get; init; } = new();
}
