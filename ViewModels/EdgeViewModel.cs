using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using ZukaiPad.Models;

namespace ZukaiPad.ViewModels;

/// <summary>
/// ノード間接続エッジの表示座標・選択状態を管理する ViewModel。
/// </summary>
public partial class EdgeViewModel : ObservableObject
{
    public DiagramEdge Model { get; }

    public string Id => Model.Id;

    public string FromNodeId => Model.FromNodeId;

    public string ToNodeId => Model.ToNodeId;

    public NodeViewModel FromNode { get; }

    public NodeViewModel ToNode { get; }

    [ObservableProperty]
    public partial EdgeKind Kind { get; set; }

    [ObservableProperty]
    public partial double X1 { get; set; }

    [ObservableProperty]
    public partial double Y1 { get; set; }

    [ObservableProperty]
    public partial double X2 { get; set; }

    [ObservableProperty]
    public partial double Y2 { get; set; }

    [ObservableProperty]
    public partial double HeadLeftX { get; set; }

    [ObservableProperty]
    public partial double HeadLeftY { get; set; }

    [ObservableProperty]
    public partial double HeadRightX { get; set; }

    [ObservableProperty]
    public partial double HeadRightY { get; set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    public EdgeViewModel(DiagramEdge model, NodeViewModel fromNode, NodeViewModel toNode)
    {
        Model = model;
        FromNode = fromNode;
        ToNode = toNode;
        Kind = model.Kind;

        FromNode.PropertyChanged += OnEndpointNodePropertyChanged;
        ToNode.PropertyChanged += OnEndpointNodePropertyChanged;

        RecalculateGeometry();
    }

    partial void OnKindChanged(EdgeKind value) => Model.Kind = value;

    public void Detach()
    {
        FromNode.PropertyChanged -= OnEndpointNodePropertyChanged;
        ToNode.PropertyChanged -= OnEndpointNodePropertyChanged;
    }

    public void RecalculateGeometry()
    {
        double fromCenterX = FromNode.X + (FromNode.Width / 2);
        double fromCenterY = FromNode.Y + (FromNode.Height / 2);
        double toCenterX = ToNode.X + (ToNode.Width / 2);
        double toCenterY = ToNode.Y + (ToNode.Height / 2);

        (double x1, double y1) = ComputeRectBoundaryPoint(
            FromNode.X, FromNode.Y, FromNode.Width, FromNode.Height, toCenterX, toCenterY);
        (double x2, double y2) = ComputeRectBoundaryPoint(
            ToNode.X, ToNode.Y, ToNode.Width, ToNode.Height, fromCenterX, fromCenterY);

        X1 = x1;
        Y1 = y1;
        X2 = x2;
        Y2 = y2;

        (double leftX, double leftY, double rightX, double rightY) = ComputeArrowHead(x1, y1, x2, y2);
        HeadLeftX = leftX;
        HeadLeftY = leftY;
        HeadRightX = rightX;
        HeadRightY = rightY;
    }

    private void OnEndpointNodePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(NodeViewModel.X)
            or nameof(NodeViewModel.Y)
            or nameof(NodeViewModel.Width)
            or nameof(NodeViewModel.Height))
        {
            RecalculateGeometry();
        }
    }

    public static (double X, double Y) ComputeRectBoundaryPoint(
        double x,
        double y,
        double width,
        double height,
        double targetX,
        double targetY)
    {
        double centerX = x + (width / 2);
        double centerY = y + (height / 2);
        double dx = targetX - centerX;
        double dy = targetY - centerY;

        if (Math.Abs(dx) < 1e-6 && Math.Abs(dy) < 1e-6)
        {
            return (centerX, centerY);
        }

        double halfWidth = width / 2;
        double halfHeight = height / 2;

        double scaleX = Math.Abs(dx) > 1e-6 ? halfWidth / Math.Abs(dx) : double.PositiveInfinity;
        double scaleY = Math.Abs(dy) > 1e-6 ? halfHeight / Math.Abs(dy) : double.PositiveInfinity;
        double scale = Math.Min(scaleX, scaleY);

        return (centerX + (dx * scale), centerY + (dy * scale));
    }

    public static (double LeftX, double LeftY, double RightX, double RightY) ComputeArrowHead(
        double x1,
        double y1,
        double x2,
        double y2,
        double length = 10,
        double halfWidth = 5)
    {
        double dx = x2 - x1;
        double dy = y2 - y1;
        double distance = Math.Sqrt((dx * dx) + (dy * dy));

        if (distance < 1e-6)
        {
            return (x2, y2, x2, y2);
        }

        double ux = dx / distance;
        double uy = dy / distance;
        double baseX = x2 - (ux * length);
        double baseY = y2 - (uy * length);
        double perpX = -uy * halfWidth;
        double perpY = ux * halfWidth;

        return (baseX + perpX, baseY + perpY, baseX - perpX, baseY - perpY);
    }
}
