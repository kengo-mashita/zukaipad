using CommunityToolkit.Mvvm.ComponentModel;
using ZukaiPad.Models;

namespace ZukaiPad.ViewModels;

/// <summary>
/// 単一ノードの表示状態・座標・プレーンテキストを管理する ViewModel。
/// </summary>
public partial class NodeViewModel : ObservableObject
{
    public DiagramNode Model { get; }

    public string Id => Model.Id;

    [ObservableProperty]
    public partial NodeKind Kind { get; set; }

    [ObservableProperty]
    public partial double X { get; set; }

    [ObservableProperty]
    public partial double Y { get; set; }

    [ObservableProperty]
    public partial double Width { get; set; }

    [ObservableProperty]
    public partial double Height { get; set; }

    [ObservableProperty]
    public partial string Text { get; set; }

    [ObservableProperty]
    public partial double FontSize { get; set; }

    [ObservableProperty]
    public partial bool IsAutoWidth { get; set; }

    [ObservableProperty]
    public partial NodeColor Color { get; set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    public partial bool IsEditing { get; set; }

    public NodeViewModel(DiagramNode model)
    {
        Model = model;
        Kind = model.Kind;
        X = model.X;
        Y = model.Y;
        Width = model.Width;
        Height = model.Height;
        Text = model.Text;
        FontSize = model.FontSize > 0 ? model.FontSize : 14;
        IsAutoWidth = model.IsAutoWidth;
        Color = model.Color;
    }

    partial void OnKindChanged(NodeKind value) => Model.Kind = value;

    partial void OnXChanged(double value) => Model.X = value;

    partial void OnYChanged(double value) => Model.Y = value;

    partial void OnWidthChanged(double value) => Model.Width = value;

    partial void OnHeightChanged(double value) => Model.Height = value;

    partial void OnTextChanged(string value) => Model.Text = value;

    partial void OnFontSizeChanged(double value) => Model.FontSize = value;

    partial void OnIsAutoWidthChanged(bool value) => Model.IsAutoWidth = value;

    partial void OnColorChanged(NodeColor value) => Model.Color = value;
}
