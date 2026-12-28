using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Text;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using ZukaiPad.Models;
using ZukaiPad.Services;
using ZukaiPad.ViewModels;
using Windows.Foundation;
using Windows.Graphics;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;
using Windows.System;
using Windows.UI;
using Windows.UI.Core;
using WinRT.Interop;

namespace ZukaiPad.Views;

public sealed partial class MainWindow : Window
{
    private sealed class NodeVisual
    {
        public required NodeViewModel Node { get; init; }
        public required Border RootBorder { get; init; }
        public required TextBlock DisplayTextBlock { get; init; }
        public required TextBox EditTextBox { get; init; }
        public required PropertyChangedEventHandler PropertyChangedHandler { get; init; }
        public required TextChangedEventHandler TextChangedHandler { get; init; }
        public required RoutedEventHandler LostFocusHandler { get; init; }
        public required KeyEventHandler KeyDownHandler { get; init; }
        public SizeChangedEventHandler? SizeChangedHandler { get; init; }
        public Microsoft.UI.Xaml.Shapes.Path? DatabaseBodyPath { get; init; }
        public Ellipse? DatabaseTopEllipse { get; init; }
        public Rectangle? GroupFrameRect { get; init; }
    }

    private sealed class EdgeVisual
    {
        public required EdgeViewModel Edge { get; init; }
        public required Line HitLine { get; init; }
        public required Line ShaftLine { get; init; }
        public required Polygon ArrowHead { get; init; }
        public required PropertyChangedEventHandler PropertyChangedHandler { get; init; }
    }

    private const double ResizeHandleHalfSize = 5.0;
    private const double CompactToolbarThreshold = 1040.0;
    private const double CompactStatusThreshold = 960.0;
    private const int GroupZIndexBase = 100;
    private const int EdgeHitZIndex = 10000;
    private const int EdgeVisualZIndex = 10001;
    private const int NodeZIndexBase = 20000;
    private const string RectIconPath = "F0 M 1,2 L 13,2 L 13,12 L 1,12 Z M 2.5,3.5 L 2.5,10.5 L 11.5,10.5 L 11.5,3.5 Z";
    private const string DatabaseIconPath = "F0 M 7,1 C 3.4,1 1.5,2.2 1.5,3.6 L 1.5,10.4 C 1.5,11.8 3.4,13 7,13 C 10.6,13 12.5,11.8 12.5,10.4 L 12.5,3.6 C 12.5,2.2 10.6,1 7,1 Z M 7,2.4 C 9.7,2.4 11.1,3.1 11.1,3.6 C 11.1,4.1 9.7,4.8 7,4.8 C 4.3,4.8 2.9,4.1 2.9,3.6 C 2.9,3.1 4.3,2.4 7,2.4 Z M 2.9,5.3 C 4,5.9 5.4,6.2 7,6.2 C 8.6,6.2 10,5.9 11.1,5.3 L 11.1,10.4 C 11.1,10.9 9.7,11.6 7,11.6 C 4.3,11.6 2.9,10.9 2.9,10.4 Z";
    private const string GroupIconPath = "M 1.5,5 L 1.5,1.5 L 5,1.5 L 5,3 L 3,3 L 3,5 Z M 9,1.5 L 12.5,1.5 L 12.5,5 L 11,5 L 11,3 L 9,3 Z M 1.5,9 L 3,9 L 3,11 L 5,11 L 5,12.5 L 1.5,12.5 Z M 11,9 L 12.5,9 L 12.5,12.5 L 9,12.5 L 9,11 L 11,11 Z";
    private const string ArrowIconPath = "M 2,12 L 10.5,3.5 L 7,3.5 L 7,2 L 12.5,2 L 12.5,7.5 L 11,7.5 L 11,4.5 L 3.1,12.4 Z";
    private const string LineIconPath = "M 1.9,11.0 L 11.0,1.9 L 12.1,3.0 L 3.0,12.1 Z";
    private const string TextIconPath = "M 2,2.5 L 12,2.5 L 12,4.2 L 7.9,4.2 L 7.9,12 L 6.1,12 L 6.1,4.2 L 2,4.2 Z";
    private const string AutoFitWidthIconPath = "M 1,7 L 4.5,4 L 4.5,6.2 L 9.5,6.2 L 9.5,4 L 13,7 L 9.5,10 L 9.5,7.8 L 4.5,7.8 L 4.5,10 Z";
    private const string DisconnectArrowIconPath = "M 1.5,2.5 L 2.5,1.5 L 12.5,11.5 L 11.5,12.5 Z M 7,2 L 12.5,2 L 12.5,7.5 L 11,7.5 L 11,4.5 L 9.45,6.05 L 8.7,5.3 L 10.5,3.5 L 7,3.5 Z M 2,12 L 5.3,8.7 L 6.05,9.45 L 3.1,12.4 Z";
    private const string MatchWidthIconPath = "M 1,2 L 2.5,2 L 2.5,12 L 1,12 Z M 11.5,2 L 13,2 L 13,12 L 11.5,12 Z M 3.5,7 L 6,4.5 L 6,6.2 L 8,6.2 L 8,4.5 L 10.5,7 L 8,9.5 L 8,7.8 L 6,7.8 L 6,9.5 Z";
    private const string MatchHeightIconPath = "M 2,1 L 12,1 L 12,2.5 L 2,2.5 Z M 2,11.5 L 12,11.5 L 12,13 L 2,13 Z M 7,3.5 L 9.5,6 L 7.8,6 L 7.8,8 L 9.5,8 L 7,10.5 L 4.5,8 L 6.2,8 L 6.2,6 L 4.5,6 Z";
    private const string MatchSizeIconPath = "M 1.5,1.5 L 6,1.5 L 6,3 L 3,3 L 3,6 L 1.5,6 Z M 8,1.5 L 12.5,1.5 L 12.5,6 L 11,6 L 11,3 L 8,3 Z M 1.5,8 L 3,8 L 3,11 L 6,11 L 6,12.5 L 1.5,12.5 Z M 11,8 L 12.5,8 L 12.5,12.5 L 8,12.5 L 8,11 L 11,11 Z M 4.5,4.5 L 9.5,4.5 L 9.5,9.5 L 4.5,9.5 Z";
    private const string DistributeHorizontallyIconPath = "M 1.5,1.5 L 3,1.5 L 3,12.5 L 1.5,12.5 Z M 11,1.5 L 12.5,1.5 L 12.5,12.5 L 11,12.5 Z M 5.2,3.5 L 8.8,3.5 L 8.8,10.5 L 5.2,10.5 Z";
    private const string DistributeVerticallyIconPath = "M 1.5,1.5 L 12.5,1.5 L 12.5,3 L 1.5,3 Z M 1.5,11 L 12.5,11 L 12.5,12.5 L 1.5,12.5 Z M 3.5,5.2 L 10.5,5.2 L 10.5,8.8 L 3.5,8.8 Z";
    private const string AlignIconPath = "M 1.5,1.5 L 3,1.5 L 3,12.5 L 1.5,12.5 Z M 4.5,3 L 12.5,3 L 12.5,6 L 4.5,6 Z M 4.5,8 L 9.5,8 L 9.5,11 L 4.5,11 Z";

    private readonly Dictionary<string, NodeVisual> _nodeVisuals = new();
    private readonly Dictionary<string, EdgeVisual> _edgeVisuals = new();
    private readonly Dictionary<Border, ResizeHandle> _resizeHandles;
    private readonly Dictionary<NodeColor, Button> _colorButtons;
    private readonly ClipboardExportService _clipboardExportService = new();
    private readonly Style? _accentButtonStyle;
    private readonly Style? _defaultButtonStyle;
    private NodeViewModel? _hoveredNode;
    private EdgeViewModel? _hoveredEdge;
    private ResizeHandle? _hoveredResizeHandle;
    private CommandBarFlyout? _activeContextFlyout;
    private int _dotGridWidth;
    private int _dotGridHeight;
    private bool _dotGridIsDark;
    private bool _dotGridInitialized;
    private bool? _isCompactToolbar;
    private bool? _isCompactStatus;
    private bool _releasingCapture;
    private bool _isFileOperationInProgress;
    private bool _allowClose;

    private bool IsDarkTheme => RootGrid.ActualTheme == ElementTheme.Dark;

    public MainViewModel ViewModel { get; } = new();

    public MainWindow()
    {
        InitializeComponent();
        Title = ViewModel.WindowTitle;
        AppWindow.Resize(new SizeInt32(1280, 800));
        AppWindow.Closing += OnAppWindowClosing;

        try
        {
            SystemBackdrop = new MicaBackdrop();
        }
        catch
        {
            // Mica 非対応環境では標準背景にフォールバックする
        }

        _accentButtonStyle = Application.Current.Resources.TryGetValue("AccentButtonStyle", out object accentStyle)
            ? accentStyle as Style
            : null;
        _defaultButtonStyle = Application.Current.Resources.TryGetValue("DefaultButtonStyle", out object defaultStyle)
            ? defaultStyle as Style
            : null;

        _resizeHandles = new Dictionary<Border, ResizeHandle>
        {
            [ResizeHandleTopLeft] = ResizeHandle.TopLeft,
            [ResizeHandleTopRight] = ResizeHandle.TopRight,
            [ResizeHandleBottomLeft] = ResizeHandle.BottomLeft,
            [ResizeHandleBottomRight] = ResizeHandle.BottomRight,
            [ResizeHandleLeft] = ResizeHandle.Left,
            [ResizeHandleRight] = ResizeHandle.Right
        };

        _colorButtons = new Dictionary<NodeColor, Button>
        {
            [NodeColor.Default] = ColorDefaultButton,
            [NodeColor.Blue] = ColorBlueButton,
            [NodeColor.Emerald] = ColorEmeraldButton,
            [NodeColor.Amber] = ColorAmberButton,
            [NodeColor.Purple] = ColorPurpleButton,
            [NodeColor.Rose] = ColorRoseButton
        };

        ViewModel.Nodes.CollectionChanged += OnNodesCollectionChanged;
        ViewModel.Edges.CollectionChanged += OnEdgesCollectionChanged;
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;

        UpdateToolButtonStyles();
        ApplyThemeVisuals();
        UpdateCanvasCursor();
    }

    private void OnRootGridLoaded(object sender, RoutedEventArgs e)
    {
        UpdateResponsiveLayout(RootGrid.ActualWidth);
        // 起動直後から単一キーのショートカットが受け取れるよう、非テキスト領域にフォーカスを置く
        CanvasFocusHost.Focus(FocusState.Programmatic);
    }

    private void OnRootGridSizeChanged(object sender, SizeChangedEventArgs e) =>
        UpdateResponsiveLayout(e.NewSize.Width);

    private void UpdateResponsiveLayout(double width)
    {
        if (width <= 0)
        {
            return;
        }

        bool compactToolbar = width < CompactToolbarThreshold;
        if (_isCompactToolbar != compactToolbar)
        {
            _isCompactToolbar = compactToolbar;
            Visibility labelVisibility = compactToolbar ? Visibility.Collapsed : Visibility.Visible;

            FileLabelText.Visibility = labelVisibility;
            SelectLabelText.Visibility = labelVisibility;
            RectLabelText.Visibility = labelVisibility;
            DatabaseLabelText.Visibility = labelVisibility;
            GroupLabelText.Visibility = labelVisibility;
            ArrowLabelText.Visibility = labelVisibility;
            LineLabelText.Visibility = labelVisibility;
            TextLabelText.Visibility = labelVisibility;
            CopyImageLabelText.Visibility = labelVisibility;

            if (compactToolbar)
            {
                ToolbarLeftColumn.Width = GridLength.Auto;
                ToolbarCenterColumn.Width = new GridLength(1, GridUnitType.Star);
                ToolbarRightColumn.Width = GridLength.Auto;
            }
            else
            {
                ToolbarLeftColumn.Width = new GridLength(1, GridUnitType.Star);
                ToolbarCenterColumn.Width = GridLength.Auto;
                ToolbarRightColumn.Width = new GridLength(1, GridUnitType.Star);
            }
        }

        bool compactStatus = width < CompactStatusThreshold;
        if (_isCompactStatus != compactStatus)
        {
            _isCompactStatus = compactStatus;
            StatusRightTextBlock.Visibility = compactStatus ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    private void OnSelectButtonClick(object sender, RoutedEventArgs e) =>
        ViewModel.SetModeCommand.Execute(ToolMode.Select);

    private void OnRectButtonClick(object sender, RoutedEventArgs e) =>
        ViewModel.SetModeCommand.Execute(ToolMode.Rect);

    private void OnDatabaseButtonClick(object sender, RoutedEventArgs e) =>
        ViewModel.SetModeCommand.Execute(ToolMode.Database);

    private void OnGroupButtonClick(object sender, RoutedEventArgs e) =>
        ViewModel.SetModeCommand.Execute(ToolMode.Group);

    private void OnArrowButtonClick(object sender, RoutedEventArgs e) =>
        ViewModel.SetModeCommand.Execute(ToolMode.Arrow);

    private void OnLineButtonClick(object sender, RoutedEventArgs e) =>
        ViewModel.SetModeCommand.Execute(ToolMode.Line);

    private void OnTextButtonClick(object sender, RoutedEventArgs e) =>
        ViewModel.SetModeCommand.Execute(ToolMode.Text);

    private void OnNewButtonClick(object sender, RoutedEventArgs e) =>
        _ = NewFileAsync();

    private void OnOpenButtonClick(object sender, RoutedEventArgs e) =>
        _ = OpenFileAsync();

    private void OnSaveButtonClick(object sender, RoutedEventArgs e) =>
        _ = SaveFileAsync(forceSaveAs: false);

    private void OnSaveAsButtonClick(object sender, RoutedEventArgs e) =>
        _ = SaveFileAsync(forceSaveAs: true);

    private readonly record struct CapturedRegion(
        IBuffer PixelBuffer,
        int FullWidth,
        int FullHeight,
        int CropX,
        int CropY,
        int CropWidth,
        int CropHeight,
        double DpiScale);

    private void OnCopyImageButtonClick(object sender, RoutedEventArgs e) =>
        _ = CopyImageToClipboardAsync();

    private void OnExportPngButtonClick(object sender, RoutedEventArgs e) =>
        _ = ExportPngAsync();

    private void OnUndoButtonClick(object sender, RoutedEventArgs e)
    {
        ViewModel.UndoCommand.Execute(null);
        CanvasFocusHost.Focus(FocusState.Programmatic);
    }

    private void OnRedoButtonClick(object sender, RoutedEventArgs e)
    {
        ViewModel.RedoCommand.Execute(null);
        CanvasFocusHost.Focus(FocusState.Programmatic);
    }

    private void OnDecreaseFontSizeClick(object sender, RoutedEventArgs e)
    {
        ViewModel.DecreaseFontSizeCommand.Execute(null);
        CanvasFocusHost.Focus(FocusState.Programmatic);
    }

    private void OnIncreaseFontSizeClick(object sender, RoutedEventArgs e)
    {
        ViewModel.IncreaseFontSizeCommand.Execute(null);
        CanvasFocusHost.Focus(FocusState.Programmatic);
    }

    private void OnMatchWidthClick(object sender, RoutedEventArgs e)
    {
        ViewModel.MatchSelectedWidthsCommand.Execute(null);
        CanvasFocusHost.Focus(FocusState.Programmatic);
    }

    private void OnMatchHeightClick(object sender, RoutedEventArgs e)
    {
        ViewModel.MatchSelectedHeightsCommand.Execute(null);
        CanvasFocusHost.Focus(FocusState.Programmatic);
    }

    private void OnDistributeHorizontallyClick(object sender, RoutedEventArgs e)
    {
        ViewModel.DistributeSelectedHorizontallyCommand.Execute(null);
        CanvasFocusHost.Focus(FocusState.Programmatic);
    }

    private void OnDistributeVerticallyClick(object sender, RoutedEventArgs e)
    {
        ViewModel.DistributeSelectedVerticallyCommand.Execute(null);
        CanvasFocusHost.Focus(FocusState.Programmatic);
    }

    private void OnAlignLeftClick(object sender, RoutedEventArgs e) => AlignAndRefocus(NodeAlignment.Left);

    private void OnAlignCenterClick(object sender, RoutedEventArgs e) => AlignAndRefocus(NodeAlignment.Center);

    private void OnAlignRightClick(object sender, RoutedEventArgs e) => AlignAndRefocus(NodeAlignment.Right);

    private void OnAlignTopClick(object sender, RoutedEventArgs e) => AlignAndRefocus(NodeAlignment.Top);

    private void OnAlignMiddleClick(object sender, RoutedEventArgs e) => AlignAndRefocus(NodeAlignment.Middle);

    private void OnAlignBottomClick(object sender, RoutedEventArgs e) => AlignAndRefocus(NodeAlignment.Bottom);

    private void AlignAndRefocus(NodeAlignment alignment)
    {
        ViewModel.AlignSelectedCommand.Execute(alignment);
        CanvasFocusHost.Focus(FocusState.Programmatic);
    }

    private void OnColorButtonClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button button)
        {
            foreach ((NodeColor color, Button swatch) in _colorButtons)
            {
                if (swatch == button)
                {
                    ViewModel.SetSelectedNodeColorCommand.Execute(color);
                    break;
                }
            }
        }

        CanvasFocusHost.Focus(FocusState.Programmatic);
    }

    private void OnThemeToggleClick(object sender, RoutedEventArgs e)
    {
        RootGrid.RequestedTheme = IsDarkTheme ? ElementTheme.Light : ElementTheme.Dark;
        CanvasFocusHost.Focus(FocusState.Programmatic);
    }

    private void OnRootGridActualThemeChanged(FrameworkElement sender, object args) =>
        ApplyThemeVisuals();

    private void OnDrawingCanvasSizeChanged(object sender, SizeChangedEventArgs e) =>
        UpdateDotGrid(forceRedraw: false);

    private void ApplyThemeVisuals()
    {
        bool isDark = IsDarkTheme;
        ThemeToggleIcon.Glyph = isDark ? "\uE706" : "\uE708";
        DrawingCanvas.Background = new SolidColorBrush(
            isDark ? Color.FromArgb(255, 13, 17, 23) : Color.FromArgb(255, 248, 250, 252));

        Brush accentBrush = new SolidColorBrush(GetAccentColor(isDark));
        Brush draftFillBrush = new SolidColorBrush(
            isDark ? Color.FromArgb(32, 88, 166, 255) : Color.FromArgb(26, 9, 105, 218));
        DraftRect.Stroke = accentBrush;
        DraftRect.Fill = draftFillBrush;
        MarqueeRect.Stroke = accentBrush;
        MarqueeRect.Fill = draftFillBrush;
        DraftArrowLine.Stroke = accentBrush;
        DraftArrowHead.Fill = accentBrush;

        UpdateDotGrid(forceRedraw: true);

        foreach (NodeVisual visual in _nodeVisuals.Values)
        {
            ApplyNodeVisual(visual, visual.Node);
        }

        foreach (EdgeVisual visual in _edgeVisuals.Values)
        {
            ApplyEdgeVisual(visual, visual.Edge);
        }

        UpdateResizeHandles();
        UpdateColorButtonVisuals();
    }

    private void UpdateDotGrid(bool forceRedraw)
    {
        int width = Math.Clamp((int)Math.Ceiling(DrawingCanvas.ActualWidth), 0, 4096);
        int height = Math.Clamp((int)Math.Ceiling(DrawingCanvas.ActualHeight), 0, 4096);
        if (width <= 0 || height <= 0)
        {
            return;
        }

        bool isDark = IsDarkTheme;
        if (!forceRedraw &&
            _dotGridInitialized &&
            _dotGridWidth == width &&
            _dotGridHeight == height &&
            _dotGridIsDark == isDark)
        {
            return;
        }

        _dotGridInitialized = true;
        _dotGridWidth = width;
        _dotGridHeight = height;
        _dotGridIsDark = isDark;

        // BGRA8 プリマルチプライ済みドット色
        byte alpha = isDark ? (byte)38 : (byte)46;
        byte r = isDark ? (byte)148 : (byte)100;
        byte g = isDark ? (byte)163 : (byte)116;
        byte b = isDark ? (byte)184 : (byte)139;

        byte pr = (byte)((r * alpha) / 255);
        byte pg = (byte)((g * alpha) / 255);
        byte pb = (byte)((b * alpha) / 255);

        byte[] pixels = new byte[width * height * 4];
        const int spacing = 24;

        for (int y = spacing / 2; y < height; y += spacing)
        {
            for (int x = spacing / 2; x < width; x += spacing)
            {
                for (int dy = 0; dy < 2 && (y + dy) < height; dy++)
                {
                    int rowOffset = (y + dy) * width * 4;
                    for (int dx = 0; dx < 2 && (x + dx) < width; dx++)
                    {
                        int offset = rowOffset + ((x + dx) * 4);
                        pixels[offset] = pb;
                        pixels[offset + 1] = pg;
                        pixels[offset + 2] = pr;
                        pixels[offset + 3] = alpha;
                    }
                }
            }
        }

        var bitmap = new WriteableBitmap(width, height);
        using (Stream stream = bitmap.PixelBuffer.AsStream())
        {
            stream.Write(pixels, 0, pixels.Length);
        }

        DotGridImage.Source = bitmap;
        DotGridImage.Width = width;
        DotGridImage.Height = height;
    }

    private void UpdateColorButtonVisuals()
    {
        NodeColor? activeColor = ViewModel.UniformSelectedNodeColor;
        bool isDark = IsDarkTheme;
        Brush activeBorder = new SolidColorBrush(GetAccentColor(isDark));
        Brush inactiveBorder = new SolidColorBrush(Colors.Transparent);

        foreach ((NodeColor color, Button button) in _colorButtons)
        {
            button.BorderBrush = (activeColor is NodeColor selectedColor && color == selectedColor)
                ? activeBorder
                : inactiveBorder;
        }
    }

    private static Color GetAccentColor(bool isDark) =>
        isDark ? Color.FromArgb(255, 88, 166, 255) : Color.FromArgb(255, 9, 105, 218);

    private static (Color Fill, Color Stroke, Color GroupFill, Color TextForeground) GetNodePalette(NodeColor color, bool isDark) =>
        isDark
            ? color switch
            {
                NodeColor.Blue => (Color.FromArgb(255, 17, 34, 64), Color.FromArgb(255, 88, 166, 255), Color.FromArgb(26, 56, 139, 253), Color.FromArgb(255, 121, 192, 255)),
                NodeColor.Emerald => (Color.FromArgb(255, 15, 41, 34), Color.FromArgb(255, 63, 185, 80), Color.FromArgb(26, 46, 160, 67), Color.FromArgb(255, 86, 211, 100)),
                NodeColor.Amber => (Color.FromArgb(255, 45, 34, 11), Color.FromArgb(255, 210, 153, 34), Color.FromArgb(26, 187, 128, 9), Color.FromArgb(255, 227, 179, 65)),
                NodeColor.Purple => (Color.FromArgb(255, 33, 23, 56), Color.FromArgb(255, 163, 113, 247), Color.FromArgb(26, 137, 87, 229), Color.FromArgb(255, 188, 140, 255)),
                NodeColor.Rose => (Color.FromArgb(255, 47, 20, 26), Color.FromArgb(255, 248, 81, 73), Color.FromArgb(26, 248, 81, 73), Color.FromArgb(255, 255, 123, 114)),
                _ => (Color.FromArgb(255, 22, 27, 34), Color.FromArgb(255, 72, 79, 88), Color.FromArgb(20, 139, 148, 158), Color.FromArgb(255, 230, 237, 243))
            }
            : color switch
            {
                NodeColor.Blue => (Color.FromArgb(255, 239, 246, 255), Color.FromArgb(255, 37, 99, 235), Color.FromArgb(20, 59, 130, 246), Color.FromArgb(255, 29, 78, 216)),
                NodeColor.Emerald => (Color.FromArgb(255, 236, 253, 245), Color.FromArgb(255, 5, 150, 105), Color.FromArgb(20, 16, 185, 129), Color.FromArgb(255, 4, 120, 87)),
                NodeColor.Amber => (Color.FromArgb(255, 255, 251, 235), Color.FromArgb(255, 217, 119, 6), Color.FromArgb(20, 245, 158, 11), Color.FromArgb(255, 180, 83, 9)),
                NodeColor.Purple => (Color.FromArgb(255, 245, 243, 255), Color.FromArgb(255, 124, 58, 237), Color.FromArgb(20, 139, 92, 246), Color.FromArgb(255, 109, 40, 217)),
                NodeColor.Rose => (Color.FromArgb(255, 255, 241, 242), Color.FromArgb(255, 225, 29, 72), Color.FromArgb(20, 244, 63, 94), Color.FromArgb(255, 190, 18, 60)),
                _ => (Color.FromArgb(255, 255, 255, 255), Color.FromArgb(255, 100, 116, 139), Color.FromArgb(14, 100, 116, 139), Color.FromArgb(255, 30, 41, 59))
            };

    private async Task<CapturedRegion?> CaptureDiagramRegionAsync()
    {
        ViewModel.EndEdit();
        ViewModel.CancelActiveInteraction();

        if (ViewModel.GetContentBounds(padding: 24) is not { } bounds)
        {
            return null;
        }

        if (DrawingCanvas.ActualWidth <= 0 || DrawingCanvas.ActualHeight <= 0)
        {
            ViewModel.SetStatusNotification("Canvas is not ready");
            return null;
        }

        List<NodeViewModel> previousNodes = ViewModel.SelectedNodes.ToList();
        EdgeViewModel? previousEdge = ViewModel.SelectedEdge;
        var renderTarget = new RenderTargetBitmap();

        try
        {
            DotGridImage.Visibility = Visibility.Collapsed;
            ViewModel.ClearSelection();
            DrawingCanvas.UpdateLayout();
            await renderTarget.RenderAsync(DrawingCanvas);
        }
        finally
        {
            DotGridImage.Visibility = Visibility.Visible;
            ViewModel.RestoreSelection(previousNodes, previousEdge);
        }

        if (renderTarget.PixelWidth <= 0 || renderTarget.PixelHeight <= 0)
        {
            return null;
        }

        IBuffer pixelBuffer = await renderTarget.GetPixelsAsync();

        double scaleX = renderTarget.PixelWidth / DrawingCanvas.ActualWidth;
        double scaleY = renderTarget.PixelHeight / DrawingCanvas.ActualHeight;
        double dpiScale = DrawingCanvas.XamlRoot?.RasterizationScale ?? scaleX;

        int cropX = Math.Clamp((int)Math.Floor(bounds.X * scaleX), 0, Math.Max(0, renderTarget.PixelWidth - 1));
        int cropY = Math.Clamp((int)Math.Floor(bounds.Y * scaleY), 0, Math.Max(0, renderTarget.PixelHeight - 1));
        int cropRight = Math.Clamp((int)Math.Ceiling((bounds.X + bounds.Width) * scaleX), cropX + 1, renderTarget.PixelWidth);
        int cropBottom = Math.Clamp((int)Math.Ceiling((bounds.Y + bounds.Height) * scaleY), cropY + 1, renderTarget.PixelHeight);

        return new CapturedRegion(
            pixelBuffer,
            renderTarget.PixelWidth,
            renderTarget.PixelHeight,
            cropX,
            cropY,
            cropRight - cropX,
            cropBottom - cropY,
            dpiScale);
    }

    private async Task CopyImageToClipboardAsync()
    {
        if (_isFileOperationInProgress)
        {
            return;
        }

        _isFileOperationInProgress = true;
        try
        {
            if (await CaptureDiagramRegionAsync() is not { } region)
            {
                if (ViewModel.Nodes.Count == 0)
                {
                    ViewModel.SetStatusNotification("Nothing to copy");
                }
                return;
            }

            await _clipboardExportService.CopyBgra8RegionAsPngAsync(
                region.PixelBuffer,
                region.FullWidth,
                region.FullHeight,
                region.CropX,
                region.CropY,
                region.CropWidth,
                region.CropHeight,
                region.DpiScale);

            ViewModel.SetStatusNotification("Copied PNG to clipboard");
            CanvasFocusHost.Focus(FocusState.Programmatic);
        }
        catch (Exception ex)
        {
            ViewModel.SetStatusNotification("Copy failed");
            await ShowErrorDialogAsync("Failed to copy image", ex.Message);
        }
        finally
        {
            _isFileOperationInProgress = false;
        }
    }

    private async Task ExportPngAsync()
    {
        if (_isFileOperationInProgress)
        {
            return;
        }

        _isFileOperationInProgress = true;
        try
        {
            ViewModel.EndEdit();
            ViewModel.CancelActiveInteraction();

            if (ViewModel.Nodes.Count == 0)
            {
                ViewModel.SetStatusNotification("Nothing to export");
                return;
            }

            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.PicturesLibrary,
                SuggestedFileName = ViewModel.SuggestedFileName
            };
            picker.FileTypeChoices.Add("PNG Image", new List<string> { ".png" });
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));

            StorageFile? file = await picker.PickSaveFileAsync();
            if (file is null)
            {
                return;
            }

            if (await CaptureDiagramRegionAsync() is not { } region)
            {
                ViewModel.SetStatusNotification("Nothing to export");
                return;
            }

            await _clipboardExportService.SaveBgra8RegionAsPngAsync(
                file.Path,
                region.PixelBuffer,
                region.FullWidth,
                region.FullHeight,
                region.CropX,
                region.CropY,
                region.CropWidth,
                region.CropHeight,
                region.DpiScale);

            ViewModel.SetStatusNotification($"Exported: {System.IO.Path.GetFileName(file.Path)}");
            CanvasFocusHost.Focus(FocusState.Programmatic);
        }
        catch (Exception ex)
        {
            ViewModel.SetStatusNotification("Export failed");
            await ShowErrorDialogAsync("Failed to export PNG", ex.Message);
        }
        finally
        {
            _isFileOperationInProgress = false;
        }
    }

    private async Task NewFileAsync()
    {
        if (_isFileOperationInProgress)
        {
            return;
        }

        _isFileOperationInProgress = true;
        try
        {
            if (!await ConfirmDiscardUnsavedChangesAsync())
            {
                return;
            }

            ViewModel.NewDocument();
            CanvasFocusHost.Focus(FocusState.Programmatic);
        }
        finally
        {
            _isFileOperationInProgress = false;
        }
    }

    private async Task OpenFileAsync()
    {
        if (_isFileOperationInProgress)
        {
            return;
        }

        _isFileOperationInProgress = true;
        try
        {
            if (!await ConfirmDiscardUnsavedChangesAsync())
            {
                return;
            }

            var picker = new FileOpenPicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary
            };
            picker.FileTypeFilter.Add(".json");
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));

            StorageFile? file = await picker.PickSingleFileAsync();
            if (file is null)
            {
                return;
            }

            try
            {
                await ViewModel.LoadFromFileAsync(file.Path);
            }
            catch (Exception ex)
            {
                ViewModel.SetStatusNotification("Load failed");
                await ShowErrorDialogAsync("Failed to open file", ex.Message);
            }

            CanvasFocusHost.Focus(FocusState.Programmatic);
        }
        finally
        {
            _isFileOperationInProgress = false;
        }
    }

    private async Task SaveFileAsync(bool forceSaveAs)
    {
        if (_isFileOperationInProgress)
        {
            return;
        }

        _isFileOperationInProgress = true;
        try
        {
            await SaveFileCoreAsync(forceSaveAs);
            CanvasFocusHost.Focus(FocusState.Programmatic);
        }
        finally
        {
            _isFileOperationInProgress = false;
        }
    }

    private async Task<bool> SaveFileCoreAsync(bool forceSaveAs)
    {
        string? targetPath = !forceSaveAs && !string.IsNullOrEmpty(ViewModel.CurrentFilePath)
            ? ViewModel.CurrentFilePath
            : null;

        if (targetPath is null)
        {
            var picker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
                SuggestedFileName = ViewModel.SuggestedFileName
            };
            picker.FileTypeChoices.Add("Diagram JSON", new List<string> { ".json" });
            InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));

            StorageFile? file = await picker.PickSaveFileAsync();
            if (file is null)
            {
                return false;
            }

            targetPath = file.Path;
        }

        try
        {
            await ViewModel.SaveToFileAsync(targetPath);
            return true;
        }
        catch (Exception ex)
        {
            ViewModel.SetStatusNotification("Save failed");
            await ShowErrorDialogAsync("Failed to save file", ex.Message);
            return false;
        }
    }

    private void OnAppWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        ViewModel.EndEdit();

        if (_allowClose || !ViewModel.HasUnsavedChanges)
        {
            return;
        }

        args.Cancel = true;
        _ = HandleCloseWithUnsavedChangesAsync();
    }

    private async Task HandleCloseWithUnsavedChangesAsync()
    {
        if (_isFileOperationInProgress)
        {
            return;
        }

        _isFileOperationInProgress = true;
        try
        {
            bool shouldClose = await ConfirmDiscardUnsavedChangesAsync("Save changes before closing?");
            if (shouldClose)
            {
                _allowClose = true;
                Close();
            }
            else
            {
                CanvasFocusHost.Focus(FocusState.Programmatic);
            }
        }
        finally
        {
            _isFileOperationInProgress = false;
        }
    }

    private async Task<bool> ConfirmDiscardUnsavedChangesAsync(string prompt = "Save changes before continuing?")
    {
        if (!ViewModel.HasUnsavedChanges)
        {
            return true;
        }

        var dialog = new ContentDialog
        {
            XamlRoot = RootGrid.XamlRoot,
            Title = "Unsaved changes",
            Content = prompt,
            PrimaryButtonText = "Save",
            SecondaryButtonText = "Don't Save",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary
        };

        ContentDialogResult result = await dialog.ShowAsync();
        return result switch
        {
            ContentDialogResult.Primary => await SaveFileCoreAsync(forceSaveAs: false),
            ContentDialogResult.Secondary => true,
            _ => false
        };
    }

    private async Task ShowErrorDialogAsync(string title, string message)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = RootGrid.XamlRoot,
            Title = title,
            Content = message,
            CloseButtonText = "OK"
        };

        await dialog.ShowAsync();
    }

    private void OnDrawingCanvasPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        PointerPoint pointerPoint = e.GetCurrentPoint(DrawingCanvas);
        if (!pointerPoint.Properties.IsLeftButtonPressed)
        {
            return;
        }

        Point point = pointerPoint.Position;
        ViewModel.HandleCanvasPointerPressed(point.X, point.Y, IsModifierDown(VirtualKey.Shift));

        if (ViewModel.EditingNode is null)
        {
            CanvasFocusHost.Focus(FocusState.Pointer);
            DrawingCanvas.CapturePointer(e.Pointer);
        }

        e.Handled = true;
    }

    private void OnNodeBorderPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Border { Tag: NodeViewModel node })
        {
            return;
        }

        if (node.IsEditing)
        {
            return;
        }

        PointerPoint pointerPoint = e.GetCurrentPoint(DrawingCanvas);
        if (!pointerPoint.Properties.IsLeftButtonPressed)
        {
            return;
        }

        Point point = pointerPoint.Position;
        ViewModel.HandleNodePointerPressed(node, point.X, point.Y, IsModifierDown(VirtualKey.Shift));

        if (ViewModel.EditingNode is null)
        {
            CanvasFocusHost.Focus(FocusState.Pointer);
            DrawingCanvas.CapturePointer(e.Pointer);
        }

        UpdateCanvasCursor();
        e.Handled = true;
    }

    private void OnNodeBorderPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Border { Tag: NodeViewModel node })
        {
            return;
        }

        NodeViewModel? previous = _hoveredNode;
        _hoveredNode = node;

        if (previous is not null && previous != node && _nodeVisuals.TryGetValue(previous.Id, out NodeVisual? prevVisual))
        {
            ApplyNodeVisual(prevVisual, previous);
        }

        if (_nodeVisuals.TryGetValue(node.Id, out NodeVisual? currentVisual))
        {
            ApplyNodeVisual(currentVisual, node);
        }

        UpdateCanvasCursor();
    }

    private void OnNodeBorderPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Border { Tag: NodeViewModel node })
        {
            return;
        }

        if (_hoveredNode == node)
        {
            _hoveredNode = null;
        }

        if (_nodeVisuals.TryGetValue(node.Id, out NodeVisual? visual))
        {
            ApplyNodeVisual(visual, node);
        }

        UpdateCanvasCursor();
    }

    private void OnResizeHandlePointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Border handleBorder ||
            !_resizeHandles.TryGetValue(handleBorder, out ResizeHandle handle))
        {
            return;
        }

        _hoveredResizeHandle = handle;
        UpdateResizeHandles();
        UpdateCanvasCursor();
    }

    private void OnResizeHandlePointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Border handleBorder ||
            !_resizeHandles.TryGetValue(handleBorder, out ResizeHandle handle))
        {
            return;
        }

        if (_hoveredResizeHandle == handle)
        {
            _hoveredResizeHandle = null;
        }

        UpdateResizeHandles();
        UpdateCanvasCursor();
    }

    private void OnResizeHandlePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Border handleBorder ||
            !_resizeHandles.TryGetValue(handleBorder, out ResizeHandle handle))
        {
            return;
        }

        PointerPoint pointerPoint = e.GetCurrentPoint(DrawingCanvas);
        if (!pointerPoint.Properties.IsLeftButtonPressed)
        {
            return;
        }

        Point point = pointerPoint.Position;
        ViewModel.HandleResizeHandlePointerPressed(handle, point.X, point.Y);
        CanvasFocusHost.Focus(FocusState.Pointer);
        DrawingCanvas.CapturePointer(e.Pointer);
        UpdateResizeHandles();
        UpdateCanvasCursor();
        e.Handled = true;
    }

    private void OnEdgePointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Line { Tag: EdgeViewModel edge })
        {
            return;
        }

        EdgeViewModel? previous = _hoveredEdge;
        _hoveredEdge = edge;

        if (previous is not null && previous != edge && _edgeVisuals.TryGetValue(previous.Id, out EdgeVisual? prevVisual))
        {
            ApplyEdgeVisual(prevVisual, previous);
        }

        if (_edgeVisuals.TryGetValue(edge.Id, out EdgeVisual? currentVisual))
        {
            ApplyEdgeVisual(currentVisual, edge);
        }

        UpdateCanvasCursor();
    }

    private void OnEdgePointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Line { Tag: EdgeViewModel edge })
        {
            return;
        }

        if (_hoveredEdge == edge)
        {
            _hoveredEdge = null;
        }

        if (_edgeVisuals.TryGetValue(edge.Id, out EdgeVisual? visual))
        {
            ApplyEdgeVisual(visual, edge);
        }

        UpdateCanvasCursor();
    }

    private void OnEdgePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not Line { Tag: EdgeViewModel edge })
        {
            return;
        }

        PointerPoint pointerPoint = e.GetCurrentPoint(DrawingCanvas);
        if (!pointerPoint.Properties.IsLeftButtonPressed)
        {
            return;
        }

        ViewModel.HandleEdgePointerPressed(edge);
        CanvasFocusHost.Focus(FocusState.Pointer);
        e.Handled = true;
    }

    private void OnNodeBorderDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if (sender is not Border { Tag: NodeViewModel node })
        {
            return;
        }

        ViewModel.HandleNodeDoubleTapped(node);
        e.Handled = true;
    }

    private void OnNodeBorderRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is not Border { Tag: NodeViewModel node } || node.IsEditing)
        {
            return;
        }

        ShowNodeContextMenu(node, e.GetPosition(DrawingCanvas));
        e.Handled = true;
    }

    private void ShowNodeContextMenu(NodeViewModel node, Point position)
    {
        ViewModel.SelectNodeForContextMenu(node);

        if (ViewModel.HasMultipleSelectedNodes)
        {
            ShowMultiNodeContextMenu(position);
            return;
        }

        var flyout = new CommandBarFlyout();

        flyout.PrimaryCommands.Add(CreatePrimaryAppBarButton(
            flyout,
            "Edit Text",
            CreateFontIcon("\uE70F"),
            "Edit Text (F2)",
            () => ViewModel.BeginEdit(node)));
        flyout.PrimaryCommands.Add(CreatePrimaryAppBarButton(
            flyout,
            "Duplicate",
            CreateFontIcon("\uE8C8"),
            "Duplicate (Ctrl+D)",
            () => ViewModel.DuplicateSelectedCommand.Execute(null)));
        flyout.PrimaryCommands.Add(CreatePrimaryAppBarButton(
            flyout,
            "Connect Arrow",
            CreatePathIcon(ArrowIconPath),
            "Connect Arrow",
            () => ViewModel.StartConnectionFromNode(node, position.X, position.Y, EdgeKind.Arrow)));
        flyout.PrimaryCommands.Add(CreatePrimaryAppBarButton(
            flyout,
            "Connect Line",
            CreatePathIcon(LineIconPath),
            "Connect Line",
            () => ViewModel.StartConnectionFromNode(node, position.X, position.Y, EdgeKind.Line)));
        flyout.PrimaryCommands.Add(new AppBarSeparator());
        flyout.PrimaryCommands.Add(CreatePrimaryAppBarButton(
            flyout,
            "Delete",
            CreateFontIcon("\uE74D"),
            "Delete (Del)",
            () => ViewModel.DeleteSelectedCommand.Execute(null),
            foreground: GetDangerBrush()));

        flyout.SecondaryCommands.Add(CreateInlineColorRow(flyout, node.Color));
        flyout.SecondaryCommands.Add(CreateInlineFontSizeRow(flyout, node.FontSize));
        flyout.SecondaryCommands.Add(new AppBarSeparator());

        if (node.Kind != NodeKind.Text)
        {
            var convertMenu = new MenuFlyout();
            (string Label, NodeKind Kind)[] targetKinds =
            [
                ("Rect", NodeKind.Rect),
                ("DB", NodeKind.Database),
                ("Group", NodeKind.Group)
            ];

            foreach ((string label, NodeKind targetKind) in targetKinds)
            {
                bool isCurrent = node.Kind == targetKind;
                var item = new ToggleMenuFlyoutItem
                {
                    Text = label,
                    IsChecked = isCurrent,
                    IsEnabled = !isCurrent
                };
                item.Click += (_, _) =>
                {
                    flyout.Hide();
                    ViewModel.ConvertNodeKind(node, targetKind);
                };
                convertMenu.Items.Add(item);
            }

            flyout.SecondaryCommands.Add(new AppBarButton
            {
                Label = "Convert to",
                Icon = CreateFontIcon("\uE8AB"),
                Flyout = convertMenu
            });
        }
        else
        {
            flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
                flyout,
                "Auto-fit Width",
                CreatePathIcon(AutoFitWidthIconPath),
                () => ViewModel.ResetTextAutoWidth(node),
                isEnabled: !node.IsAutoWidth));
        }

        flyout.SecondaryCommands.Add(new AppBarSeparator());
        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            "Bring to Front",
            CreateFontIcon("\uE74A"),
            () => ViewModel.BringNodeToFront(node),
            isEnabled: ViewModel.CanBringToFront(node)));
        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            "Send to Back",
            CreateFontIcon("\uE74B"),
            () => ViewModel.SendNodeToBack(node),
            isEnabled: ViewModel.CanSendToBack(node)));

        int connectedCount = ViewModel.GetConnectedEdgeCount(node);
        if (connectedCount > 0)
        {
            flyout.SecondaryCommands.Add(new AppBarSeparator());
            flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
                flyout,
                $"Disconnect Arrows ({connectedCount})",
                CreatePathIcon(DisconnectArrowIconPath),
                () => ViewModel.DisconnectNodeEdges(node),
                foreground: GetDangerBrush()));
        }

        ShowCanvasCommandBarFlyout(flyout, position);
    }

    private void ShowMultiNodeContextMenu(Point position)
    {
        int count = ViewModel.SelectedNodeCount;
        var flyout = new CommandBarFlyout();

        flyout.PrimaryCommands.Add(CreatePrimaryAppBarButton(
            flyout,
            "Duplicate",
            CreateFontIcon("\uE8C8"),
            $"Duplicate {count} items (Ctrl+D)",
            () => ViewModel.DuplicateSelectedCommand.Execute(null)));
        flyout.PrimaryCommands.Add(new AppBarSeparator());
        flyout.PrimaryCommands.Add(CreatePrimaryAppBarButton(
            flyout,
            "Delete",
            CreateFontIcon("\uE74D"),
            $"Delete {count} items (Del)",
            () => ViewModel.DeleteSelectedCommand.Execute(null),
            foreground: GetDangerBrush()));

        flyout.SecondaryCommands.Add(CreateInlineColorRow(flyout, ViewModel.UniformSelectedNodeColor));
        flyout.SecondaryCommands.Add(CreateInlineFontSizeRow(flyout, ViewModel.UniformSelectedFontSize));
        flyout.SecondaryCommands.Add(new AppBarSeparator());
        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            "Match Width",
            CreatePathIcon(MatchWidthIconPath),
            () => ViewModel.MatchSelectedWidthsCommand.Execute(null),
            isEnabled: ViewModel.CanMatchSelectedWidths));
        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            "Match Height",
            CreatePathIcon(MatchHeightIconPath),
            () => ViewModel.MatchSelectedHeightsCommand.Execute(null),
            isEnabled: ViewModel.CanMatchSelectedHeights));
        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            "Match Size",
            CreatePathIcon(MatchSizeIconPath),
            () => ViewModel.MatchSelectedSizeCommand.Execute(null),
            isEnabled: ViewModel.CanMatchSelectedSize));
        flyout.SecondaryCommands.Add(new AppBarSeparator());
        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            "Distribute Horizontally",
            CreatePathIcon(DistributeHorizontallyIconPath),
            () => ViewModel.DistributeSelectedHorizontallyCommand.Execute(null),
            isEnabled: ViewModel.CanDistributeSelected));
        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            "Distribute Vertically",
            CreatePathIcon(DistributeVerticallyIconPath),
            () => ViewModel.DistributeSelectedVerticallyCommand.Execute(null),
            isEnabled: ViewModel.CanDistributeSelected));

        var alignMenu = new MenuFlyout();
        (string Label, NodeAlignment Alignment)[] horizontalAligns =
        [
            ("Align Left", NodeAlignment.Left),
            ("Align Center", NodeAlignment.Center),
            ("Align Right", NodeAlignment.Right)
        ];
        foreach ((string label, NodeAlignment alignment) in horizontalAligns)
        {
            var item = new MenuFlyoutItem { Text = label };
            item.Click += (_, _) =>
            {
                flyout.Hide();
                ViewModel.AlignSelectedCommand.Execute(alignment);
            };
            alignMenu.Items.Add(item);
        }

        alignMenu.Items.Add(new MenuFlyoutSeparator());

        (string Label, NodeAlignment Alignment)[] verticalAligns =
        [
            ("Align Top", NodeAlignment.Top),
            ("Align Middle", NodeAlignment.Middle),
            ("Align Bottom", NodeAlignment.Bottom)
        ];
        foreach ((string label, NodeAlignment alignment) in verticalAligns)
        {
            var item = new MenuFlyoutItem { Text = label };
            item.Click += (_, _) =>
            {
                flyout.Hide();
                ViewModel.AlignSelectedCommand.Execute(alignment);
            };
            alignMenu.Items.Add(item);
        }

        flyout.SecondaryCommands.Add(new AppBarButton
        {
            Label = "Align",
            Icon = CreatePathIcon(AlignIconPath),
            IsEnabled = ViewModel.CanAlignSelected,
            Flyout = alignMenu
        });

        int connectedCount = ViewModel.GetConnectedEdgeCount(ViewModel.SelectedNodes);
        if (connectedCount > 0)
        {
            flyout.SecondaryCommands.Add(new AppBarSeparator());
            flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
                flyout,
                $"Disconnect Arrows ({connectedCount})",
                CreatePathIcon(DisconnectArrowIconPath),
                () => ViewModel.DisconnectNodesEdges(ViewModel.SelectedNodes),
                foreground: GetDangerBrush()));
        }

        ShowCanvasCommandBarFlyout(flyout, position);
    }

    private void OnEdgeRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is not Line { Tag: EdgeViewModel edge })
        {
            return;
        }

        ViewModel.SelectEdgeForContextMenu(edge);

        var flyout = new CommandBarFlyout();

        flyout.PrimaryCommands.Add(CreatePrimaryAppBarButton(
            flyout,
            "Reverse Direction",
            CreateFontIcon("\uE8AB"),
            "Reverse Direction",
            () => ViewModel.ReverseEdge(edge),
            isEnabled: ViewModel.CanReverseEdge(edge)));
        flyout.PrimaryCommands.Add(new AppBarSeparator());
        flyout.PrimaryCommands.Add(CreatePrimaryAppBarButton(
            flyout,
            "Delete",
            CreateFontIcon("\uE74D"),
            "Delete (Del)",
            () => ViewModel.DeleteSelectedCommand.Execute(null),
            foreground: GetDangerBrush()));

        flyout.SecondaryCommands.Add(CreateInlineEdgeKindRow(flyout, edge));
        flyout.SecondaryCommands.Add(new AppBarSeparator());
        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            FormatNodePreviewLabel("Select Source", edge.FromNode),
            CreateFontIcon("\uE72B"),
            () => ViewModel.SelectNode(edge.FromNode)));
        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            FormatNodePreviewLabel("Select Target", edge.ToNode),
            CreateFontIcon("\uE72A"),
            () => ViewModel.SelectNode(edge.ToNode)));

        ShowCanvasCommandBarFlyout(flyout, e.GetPosition(DrawingCanvas));
        e.Handled = true;
    }

    private void OnDrawingCanvasRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (IsDescendantOfTextInputControl(e.OriginalSource as DependencyObject))
        {
            return;
        }

        if (e.OriginalSource is Border border && _resizeHandles.ContainsKey(border))
        {
            if (ViewModel.SelectedNode is NodeViewModel selectedNode && !selectedNode.IsEditing)
            {
                ShowNodeContextMenu(selectedNode, e.GetPosition(DrawingCanvas));
                e.Handled = true;
            }

            return;
        }

        ViewModel.PrepareCanvasContextMenu();
        Point position = e.GetPosition(DrawingCanvas);

        var flyout = new CommandBarFlyout();

        flyout.PrimaryCommands.Add(CreatePrimaryAppBarButton(
            flyout,
            "Add Rect",
            CreatePathIcon(RectIconPath),
            "Add Rect (R)",
            () => ViewModel.AddNodeAt(NodeKind.Rect, position.X, position.Y)));
        flyout.PrimaryCommands.Add(CreatePrimaryAppBarButton(
            flyout,
            "Add DB",
            CreatePathIcon(DatabaseIconPath),
            "Add DB (D)",
            () => ViewModel.AddNodeAt(NodeKind.Database, position.X, position.Y)));
        flyout.PrimaryCommands.Add(CreatePrimaryAppBarButton(
            flyout,
            "Add Group",
            CreatePathIcon(GroupIconPath),
            "Add Group (G)",
            () => ViewModel.AddNodeAt(NodeKind.Group, position.X, position.Y)));
        flyout.PrimaryCommands.Add(CreatePrimaryAppBarButton(
            flyout,
            "Add Text",
            CreatePathIcon(TextIconPath),
            "Add Text (T)",
            () => ViewModel.AddNodeAt(NodeKind.Text, position.X, position.Y)));

        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            "Undo",
            CreateFontIcon("\uE7A7"),
            () => ViewModel.UndoCommand.Execute(null),
            accelerator: "Ctrl+Z",
            isEnabled: ViewModel.CanUndo));
        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            "Redo",
            CreateFontIcon("\uE7A6"),
            () => ViewModel.RedoCommand.Execute(null),
            accelerator: "Ctrl+Y",
            isEnabled: ViewModel.CanRedo));
        flyout.SecondaryCommands.Add(new AppBarSeparator());

        bool hasNodes = ViewModel.Nodes.Count > 0;
        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            "Select All",
            CreateFontIcon("\uE8B3"),
            () => ViewModel.SelectAllCommand.Execute(null),
            accelerator: "Ctrl+A",
            isEnabled: hasNodes));
        flyout.SecondaryCommands.Add(new AppBarSeparator());
        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            "Copy PNG",
            CreateFontIcon("\uE8C8"),
            () => _ = CopyImageToClipboardAsync(),
            accelerator: "Ctrl+Shift+C",
            isEnabled: hasNodes));
        flyout.SecondaryCommands.Add(CreateSecondaryAppBarButton(
            flyout,
            "Export PNG...",
            CreateFontIcon("\uE8B9"),
            () => _ = ExportPngAsync(),
            accelerator: "Ctrl+Shift+E",
            isEnabled: hasNodes));

        ShowCanvasCommandBarFlyout(flyout, position);
        e.Handled = true;
    }

    private static FontIcon CreateFontIcon(string glyph) => new() { Glyph = glyph };

    private static PathIcon CreatePathIcon(string pathData) =>
        (PathIcon)XamlReader.Load(
            $"<PathIcon xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Width=\"14\" Height=\"14\" Data=\"{pathData}\" />");

    private Brush GetDangerBrush() =>
        new SolidColorBrush(
            IsDarkTheme ? Color.FromArgb(255, 255, 123, 114) : Color.FromArgb(255, 190, 18, 60));

    private static AppBarButton CreatePrimaryAppBarButton(
        CommandBarFlyout flyout,
        string label,
        IconElement icon,
        string tooltip,
        Action onClick,
        bool isEnabled = true,
        Brush? foreground = null)
    {
        if (foreground is not null)
        {
            icon.Foreground = foreground;
        }

        var button = new AppBarButton
        {
            Label = label,
            Icon = icon,
            IsEnabled = isEnabled
        };

        if (foreground is not null)
        {
            button.Foreground = foreground;
        }

        ToolTipService.SetToolTip(button, tooltip);
        button.Click += (_, _) =>
        {
            flyout.Hide();
            onClick();
        };
        return button;
    }

    private static AppBarButton CreateSecondaryAppBarButton(
        CommandBarFlyout flyout,
        string label,
        IconElement icon,
        Action onClick,
        string? accelerator = null,
        bool isEnabled = true,
        Brush? foreground = null)
    {
        if (foreground is not null)
        {
            icon.Foreground = foreground;
        }

        var button = new AppBarButton
        {
            Label = label,
            Icon = icon,
            IsEnabled = isEnabled
        };

        if (foreground is not null)
        {
            button.Foreground = foreground;
        }

        if (accelerator is not null)
        {
            button.KeyboardAcceleratorTextOverride = accelerator;
        }

        button.Click += (_, _) =>
        {
            flyout.Hide();
            onClick();
        };
        return button;
    }

    private static void ApplyInlineButtonResources(FrameworkElement host)
    {
        host.Resources["ButtonBackground"] = new SolidColorBrush(Colors.Transparent);
        host.Resources["ButtonBorderBrush"] = new SolidColorBrush(Colors.Transparent);
        host.Resources["ButtonBackgroundPointerOver"] = new SolidColorBrush(Color.FromArgb(31, 128, 128, 128));
        host.Resources["ButtonBorderBrushPointerOver"] = new SolidColorBrush(Color.FromArgb(102, 128, 128, 128));
        host.Resources["ButtonBackgroundPressed"] = new SolidColorBrush(Color.FromArgb(51, 128, 128, 128));
        host.Resources["ButtonBorderBrushPressed"] = new SolidColorBrush(Color.FromArgb(136, 128, 128, 128));
    }

    private AppBarElementContainer CreateInlineColorRow(CommandBarFlyout flyout, NodeColor? activeColor)
    {
        var grid = new Grid
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(10, 6, 10, 2)
        };
        ApplyInlineButtonResources(grid);

        Brush activeBorder = new SolidColorBrush(GetAccentColor(IsDarkTheme));
        Brush transparent = new SolidColorBrush(Colors.Transparent);

        (string Label, NodeColor Color, string Shortcut, Color Swatch)[] colorOptions =
        [
            ("Default", NodeColor.Default, "1", Color.FromArgb(255, 100, 116, 139)),
            ("Blue", NodeColor.Blue, "2", Color.FromArgb(255, 59, 130, 246)),
            ("Emerald", NodeColor.Emerald, "3", Color.FromArgb(255, 16, 185, 129)),
            ("Amber", NodeColor.Amber, "4", Color.FromArgb(255, 245, 158, 11)),
            ("Purple", NodeColor.Purple, "5", Color.FromArgb(255, 139, 92, 246)),
            ("Rose", NodeColor.Rose, "6", Color.FromArgb(255, 244, 63, 94))
        ];

        for (int i = 0; i < colorOptions.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            (string label, NodeColor color, string shortcut, Color swatch) = colorOptions[i];
            var swatchButton = new CursorButton
            {
                Width = 28,
                Height = 28,
                HorizontalAlignment = HorizontalAlignment.Center,
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(14),
                BorderThickness = new Thickness(1.5),
                BorderBrush = (activeColor is NodeColor selectedColor && selectedColor == color) ? activeBorder : transparent,
                Content = new Ellipse
                {
                    Width = 14,
                    Height = 14,
                    Fill = new SolidColorBrush(swatch)
                }
            };

            ToolTipService.SetToolTip(swatchButton, $"{label} ({shortcut})");
            swatchButton.Click += (_, _) =>
            {
                flyout.Hide();
                ViewModel.SetSelectedNodeColorCommand.Execute(color);
            };
            Grid.SetColumn(swatchButton, i);
            grid.Children.Add(swatchButton);
        }

        return new AppBarElementContainer
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Content = grid
        };
    }

    private AppBarElementContainer CreateInlineFontSizeRow(CommandBarFlyout flyout, double? activeFontSize)
    {
        var grid = new Grid
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ColumnSpacing = 4,
            Margin = new Thickness(10, 2, 10, 6)
        };
        ApplyInlineButtonResources(grid);

        Color accent = GetAccentColor(IsDarkTheme);
        Brush activeBorder = new SolidColorBrush(accent);
        Brush activeBackground = new SolidColorBrush(Color.FromArgb(32, accent.R, accent.G, accent.B));
        Brush inactiveBorder = new SolidColorBrush(Color.FromArgb(56, 128, 128, 128));
        Brush transparent = new SolidColorBrush(Colors.Transparent);
        var monoFont = new FontFamily("Cascadia Mono, Consolas");

        for (int i = 0; i < MainViewModel.AvailableFontSizes.Count; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            double fontSize = MainViewModel.AvailableFontSizes[i];
            bool isActive = activeFontSize is double selectedSize && Math.Abs(selectedSize - fontSize) < 0.1;
            var sizeButton = new CursorButton
            {
                Content = $"{fontSize:0}",
                HorizontalAlignment = HorizontalAlignment.Stretch,
                MinWidth = 0,
                Height = 26,
                Padding = new Thickness(6, 0, 6, 0),
                CornerRadius = new CornerRadius(6),
                FontFamily = monoFont,
                FontSize = 11.5,
                BorderThickness = new Thickness(1),
                Background = isActive ? activeBackground : transparent,
                BorderBrush = isActive ? activeBorder : inactiveBorder
            };

            ToolTipService.SetToolTip(sizeButton, $"Font Size {fontSize:0}px");
            sizeButton.Click += (_, _) =>
            {
                flyout.Hide();
                ViewModel.SetSelectedNodeFontSizeCommand.Execute(fontSize);
            };
            Grid.SetColumn(sizeButton, i);
            grid.Children.Add(sizeButton);
        }

        return new AppBarElementContainer
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Content = grid
        };
    }

    private AppBarElementContainer CreateInlineEdgeKindRow(CommandBarFlyout flyout, EdgeViewModel edge)
    {
        var grid = new Grid
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ColumnSpacing = 4,
            Margin = new Thickness(10, 6, 10, 4)
        };
        ApplyInlineButtonResources(grid);

        Color accent = GetAccentColor(IsDarkTheme);
        Brush activeBorder = new SolidColorBrush(accent);
        Brush activeBackground = new SolidColorBrush(Color.FromArgb(32, accent.R, accent.G, accent.B));
        Brush inactiveBorder = new SolidColorBrush(Color.FromArgb(56, 128, 128, 128));
        Brush transparent = new SolidColorBrush(Colors.Transparent);

        (string Label, EdgeKind Kind, string IconPath)[] options =
        [
            ("Arrow", EdgeKind.Arrow, ArrowIconPath),
            ("Line", EdgeKind.Line, LineIconPath)
        ];

        for (int i = 0; i < options.Length; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            (string label, EdgeKind kind, string iconPath) = options[i];
            bool isActive = edge.Kind == kind;
            var content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Spacing = 6
            };
            content.Children.Add(CreatePathIcon(iconPath));
            content.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            });

            var button = new CursorButton
            {
                Content = content,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                MinWidth = 0,
                Height = 28,
                Padding = new Thickness(10, 0, 10, 0),
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1),
                Background = isActive ? activeBackground : transparent,
                BorderBrush = isActive ? activeBorder : inactiveBorder
            };

            ToolTipService.SetToolTip(button, $"Switch to {label}");
            button.Click += (_, _) =>
            {
                flyout.Hide();
                ViewModel.SetEdgeKind(edge, kind);
            };
            Grid.SetColumn(button, i);
            grid.Children.Add(button);
        }

        return new AppBarElementContainer
        {
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Content = grid
        };
    }

    private static string FormatNodePreviewLabel(string prefix, NodeViewModel node)
    {
        string? firstLine = node.Text
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .FirstOrDefault(line => line.Length > 0);

        if (string.IsNullOrEmpty(firstLine))
        {
            return prefix;
        }

        string preview = firstLine.Length > 16 ? $"{firstLine[..16]}…" : firstLine;
        return $"{prefix}: {preview}";
    }

    private void ShowCanvasCommandBarFlyout(CommandBarFlyout flyout, Point position)
    {
        flyout.AlwaysExpanded = true;
        _activeContextFlyout = flyout;
        ViewModel.IsContextMenuOpen = true;

        flyout.Closed += (_, _) =>
        {
            if (_activeContextFlyout == flyout)
            {
                _activeContextFlyout = null;
                ViewModel.IsContextMenuOpen = false;
                if (ViewModel.EditingNode is null)
                {
                    CanvasFocusHost.Focus(FocusState.Programmatic);
                }
            }
        };

        flyout.ShowAt(DrawingCanvas, new FlyoutShowOptions
        {
            Position = position,
            ShowMode = FlyoutShowMode.Standard
        });
    }

    private void OnDrawingCanvasPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (ViewModel.IsDraggingNode || ViewModel.ActiveResizeHandle is not null)
        {
            return;
        }

        NodeViewModel? prevNode = _hoveredNode;
        EdgeViewModel? prevEdge = _hoveredEdge;
        _hoveredNode = null;
        _hoveredEdge = null;
        _hoveredResizeHandle = null;

        if (prevNode is not null && _nodeVisuals.TryGetValue(prevNode.Id, out NodeVisual? nodeVisual))
        {
            ApplyNodeVisual(nodeVisual, prevNode);
        }

        if (prevEdge is not null && _edgeVisuals.TryGetValue(prevEdge.Id, out EdgeVisual? edgeVisual))
        {
            ApplyEdgeVisual(edgeVisual, prevEdge);
        }

        UpdateResizeHandles();
        UpdateCanvasCursor();
    }

    private void OnDrawingCanvasPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        Point point = e.GetCurrentPoint(DrawingCanvas).Position;
        ViewModel.HandlePointerMoved(point.X, point.Y);
    }

    private void OnDrawingCanvasPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        Point point = e.GetCurrentPoint(DrawingCanvas).Position;
        ViewModel.HandlePointerReleased(point.X, point.Y);

        _releasingCapture = true;
        try
        {
            DrawingCanvas.ReleasePointerCapture(e.Pointer);
        }
        finally
        {
            _releasingCapture = false;
        }

        UpdateResizeHandles();
        UpdateCanvasCursor();
        e.Handled = true;
    }

    private void OnDrawingCanvasPointerCanceled(object sender, PointerRoutedEventArgs e)
    {
        ViewModel.CancelActiveInteraction();

        _releasingCapture = true;
        try
        {
            DrawingCanvas.ReleasePointerCapture(e.Pointer);
        }
        finally
        {
            _releasingCapture = false;
        }

        UpdateResizeHandles();
        UpdateCanvasCursor();
    }

    private void OnDrawingCanvasPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        if (!_releasingCapture)
        {
            ViewModel.CancelActiveInteraction();
            UpdateResizeHandles();
            UpdateCanvasCursor();
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.WindowTitle):
                Title = ViewModel.WindowTitle;
                break;
            case nameof(MainViewModel.CurrentMode):
                UpdateToolButtonStyles();
                if (_hoveredNode is not null && _nodeVisuals.TryGetValue(_hoveredNode.Id, out NodeVisual? hoveredNodeVisual))
                {
                    ApplyNodeVisual(hoveredNodeVisual, _hoveredNode);
                }
                if (_hoveredEdge is not null && _edgeVisuals.TryGetValue(_hoveredEdge.Id, out EdgeVisual? hoveredEdgeVisual))
                {
                    ApplyEdgeVisual(hoveredEdgeVisual, _hoveredEdge);
                }
                UpdateCanvasCursor();
                break;
            case nameof(MainViewModel.EditingNode):
                UpdateCanvasCursor();
                break;
            case nameof(MainViewModel.ShowResizeHandles):
                if (!ViewModel.ShowResizeHandles)
                {
                    _hoveredResizeHandle = null;
                }
                UpdateResizeHandles();
                UpdateCanvasCursor();
                break;
            case nameof(MainViewModel.SelectedNode):
            case nameof(MainViewModel.SelectedNodeCount):
                UpdateResizeHandles();
                UpdateColorButtonVisuals();
                break;
            case nameof(MainViewModel.UniformSelectedNodeColor):
            case nameof(MainViewModel.SelectedNodeColor):
                UpdateColorButtonVisuals();
                break;
            case nameof(MainViewModel.IsMarqueeSelecting):
                MarqueeRect.Visibility = ViewModel.IsMarqueeSelecting ? Visibility.Visible : Visibility.Collapsed;
                break;
            case nameof(MainViewModel.MarqueeX):
                Canvas.SetLeft(MarqueeRect, ViewModel.MarqueeX);
                break;
            case nameof(MainViewModel.MarqueeY):
                Canvas.SetTop(MarqueeRect, ViewModel.MarqueeY);
                break;
            case nameof(MainViewModel.MarqueeWidth):
                MarqueeRect.Width = ViewModel.MarqueeWidth;
                break;
            case nameof(MainViewModel.MarqueeHeight):
                MarqueeRect.Height = ViewModel.MarqueeHeight;
                break;
            case nameof(MainViewModel.IsCreatingShape):
                DraftRect.Visibility = ViewModel.IsCreatingShape ? Visibility.Visible : Visibility.Collapsed;
                break;
            case nameof(MainViewModel.DraftX):
                Canvas.SetLeft(DraftRect, ViewModel.DraftX);
                break;
            case nameof(MainViewModel.DraftY):
                Canvas.SetTop(DraftRect, ViewModel.DraftY);
                break;
            case nameof(MainViewModel.DraftWidth):
                DraftRect.Width = ViewModel.DraftWidth;
                break;
            case nameof(MainViewModel.DraftHeight):
                DraftRect.Height = ViewModel.DraftHeight;
                break;
            case nameof(MainViewModel.IsCreatingArrow):
                DraftArrowLine.Visibility = ViewModel.IsCreatingArrow ? Visibility.Visible : Visibility.Collapsed;
                DraftArrowHead.Visibility =
                    (ViewModel.IsCreatingArrow && ViewModel.CurrentMode == ToolMode.Arrow)
                        ? Visibility.Visible
                        : Visibility.Collapsed;
                if (ViewModel.IsCreatingArrow)
                {
                    UpdateDraftArrowVisual();
                }
                break;
            case nameof(MainViewModel.DraftArrowX1):
            case nameof(MainViewModel.DraftArrowY1):
            case nameof(MainViewModel.DraftArrowX2):
            case nameof(MainViewModel.DraftArrowY2):
                UpdateDraftArrowVisual();
                break;
        }
    }

    private void UpdateResizeHandles()
    {
        if (!ViewModel.ShowResizeHandles || ViewModel.SelectedNode is null)
        {
            ResizeHandleTopLeft.Visibility = Visibility.Collapsed;
            ResizeHandleTopRight.Visibility = Visibility.Collapsed;
            ResizeHandleBottomLeft.Visibility = Visibility.Collapsed;
            ResizeHandleBottomRight.Visibility = Visibility.Collapsed;
            ResizeHandleLeft.Visibility = Visibility.Collapsed;
            ResizeHandleRight.Visibility = Visibility.Collapsed;
            return;
        }

        NodeViewModel node = ViewModel.SelectedNode;
        if (node.Kind != NodeKind.Text)
        {
            SetResizeHandlePosition(ResizeHandleTopLeft, ResizeHandle.TopLeft, node.X, node.Y, visible: true);
            SetResizeHandlePosition(ResizeHandleTopRight, ResizeHandle.TopRight, node.X + node.Width, node.Y, visible: true);
            SetResizeHandlePosition(ResizeHandleBottomLeft, ResizeHandle.BottomLeft, node.X, node.Y + node.Height, visible: true);
            SetResizeHandlePosition(ResizeHandleBottomRight, ResizeHandle.BottomRight, node.X + node.Width, node.Y + node.Height, visible: true);
            ResizeHandleLeft.Visibility = Visibility.Collapsed;
            ResizeHandleRight.Visibility = Visibility.Collapsed;
        }
        else
        {
            double midY = node.Y + (node.Height / 2);
            ResizeHandleTopLeft.Visibility = Visibility.Collapsed;
            ResizeHandleTopRight.Visibility = Visibility.Collapsed;
            ResizeHandleBottomLeft.Visibility = Visibility.Collapsed;
            ResizeHandleBottomRight.Visibility = Visibility.Collapsed;
            SetResizeHandlePosition(ResizeHandleLeft, ResizeHandle.Left, node.X, midY, visible: true);
            SetResizeHandlePosition(ResizeHandleRight, ResizeHandle.Right, node.X + node.Width, midY, visible: true);
        }
    }

    private void SetResizeHandlePosition(Border handle, ResizeHandle handleKind, double centerX, double centerY, bool visible)
    {
        Canvas.SetLeft(handle, centerX - ResizeHandleHalfSize);
        Canvas.SetTop(handle, centerY - ResizeHandleHalfSize);
        handle.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

        bool isHighlighted =
            _hoveredResizeHandle == handleKind ||
            ViewModel.ActiveResizeHandle == handleKind;

        bool isDark = IsDarkTheme;
        Color accent = GetAccentColor(isDark);
        handle.BorderBrush = new SolidColorBrush(accent);
        handle.Background = isHighlighted
            ? new SolidColorBrush(accent)
            : new SolidColorBrush(isDark ? Color.FromArgb(255, 22, 27, 34) : Color.FromArgb(255, 255, 255, 255));
    }

    private void UpdateToolButtonStyles()
    {
        SelectToolButton.Style = ViewModel.IsSelectMode ? _accentButtonStyle : _defaultButtonStyle;
        RectToolButton.Style = ViewModel.IsRectMode ? _accentButtonStyle : _defaultButtonStyle;
        DatabaseToolButton.Style = ViewModel.IsDatabaseMode ? _accentButtonStyle : _defaultButtonStyle;
        GroupToolButton.Style = ViewModel.IsGroupMode ? _accentButtonStyle : _defaultButtonStyle;
        ArrowToolButton.Style = ViewModel.IsArrowMode ? _accentButtonStyle : _defaultButtonStyle;
        LineToolButton.Style = ViewModel.IsLineMode ? _accentButtonStyle : _defaultButtonStyle;
        TextToolButton.Style = ViewModel.IsTextMode ? _accentButtonStyle : _defaultButtonStyle;
    }

    private void UpdateCanvasCursor()
    {
        if (ViewModel.EditingNode is not null)
        {
            DrawingCanvas.SetCursor(null);
            return;
        }

        if (ViewModel.ActiveResizeHandle is ResizeHandle activeResize)
        {
            DrawingCanvas.SetCursor(GetResizeCursor(activeResize));
            return;
        }

        if (ViewModel.IsDraggingNode)
        {
            DrawingCanvas.SetCursor(InputSystemCursorShape.SizeAll);
            return;
        }

        if (ViewModel.ShowResizeHandles && _hoveredResizeHandle is ResizeHandle hoveredResize)
        {
            DrawingCanvas.SetCursor(GetResizeCursor(hoveredResize));
            return;
        }

        InputSystemCursorShape? shape = ViewModel.CurrentMode switch
        {
            ToolMode.Select when _hoveredNode is not null => InputSystemCursorShape.SizeAll,
            ToolMode.Select when _hoveredEdge is not null => InputSystemCursorShape.Hand,
            ToolMode.Rect or ToolMode.Database or ToolMode.Group => InputSystemCursorShape.Cross,
            ToolMode.Arrow or ToolMode.Line when _hoveredNode is not null => InputSystemCursorShape.Hand,
            ToolMode.Arrow or ToolMode.Line => InputSystemCursorShape.Cross,
            ToolMode.Text => InputSystemCursorShape.IBeam,
            _ => null
        };

        DrawingCanvas.SetCursor(shape);
    }

    private static InputSystemCursorShape GetResizeCursor(ResizeHandle handle) =>
        handle switch
        {
            ResizeHandle.TopLeft or ResizeHandle.BottomRight => InputSystemCursorShape.SizeNorthwestSoutheast,
            ResizeHandle.TopRight or ResizeHandle.BottomLeft => InputSystemCursorShape.SizeNortheastSouthwest,
            ResizeHandle.Left or ResizeHandle.Right => InputSystemCursorShape.SizeWestEast,
            _ => InputSystemCursorShape.Arrow
        };

    private void UpdateDraftArrowVisual()
    {
        double x1 = ViewModel.DraftArrowX1;
        double y1 = ViewModel.DraftArrowY1;
        double x2 = ViewModel.DraftArrowX2;
        double y2 = ViewModel.DraftArrowY2;

        DraftArrowLine.X1 = x1;
        DraftArrowLine.Y1 = y1;
        DraftArrowLine.X2 = x2;
        DraftArrowLine.Y2 = y2;

        (double leftX, double leftY, double rightX, double rightY) = EdgeViewModel.ComputeArrowHead(x1, y1, x2, y2);
        DraftArrowHead.Points = new PointCollection
        {
            new Point(x2, y2),
            new Point(leftX, leftY),
            new Point(rightX, rightY)
        };
    }

    private void OnNodesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Move)
        {
            SyncNodeZIndices();
            return;
        }

        if (e.OldItems is not null)
        {
            foreach (NodeViewModel node in e.OldItems)
            {
                RemoveNodeElement(node);
            }
        }

        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            foreach (NodeVisual visual in _nodeVisuals.Values)
            {
                visual.Node.PropertyChanged -= visual.PropertyChangedHandler;
                DetachNodeVisual(visual);
                DrawingCanvas.Children.Remove(visual.RootBorder);
            }

            _nodeVisuals.Clear();
            _hoveredNode = null;
            UpdateCanvasCursor();
        }

        if (e.NewItems is not null)
        {
            foreach (NodeViewModel node in e.NewItems)
            {
                AddNodeElement(node);
            }
        }

        SyncNodeZIndices();
    }

    private void SyncNodeZIndices()
    {
        for (int i = 0; i < ViewModel.Nodes.Count; i++)
        {
            NodeViewModel node = ViewModel.Nodes[i];
            if (_nodeVisuals.TryGetValue(node.Id, out NodeVisual? visual))
            {
                int zIndex = node.Kind == NodeKind.Group ? GroupZIndexBase + i : NodeZIndexBase + i;
                Canvas.SetZIndex(visual.RootBorder, zIndex);
            }
        }
    }

    private void OnEdgesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems is not null)
        {
            foreach (EdgeViewModel edge in e.OldItems)
            {
                RemoveEdgeElement(edge);
            }
        }

        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            foreach (EdgeVisual visual in _edgeVisuals.Values)
            {
                visual.Edge.PropertyChanged -= visual.PropertyChangedHandler;
                visual.HitLine.PointerPressed -= OnEdgePointerPressed;
                visual.HitLine.PointerEntered -= OnEdgePointerEntered;
                visual.HitLine.PointerExited -= OnEdgePointerExited;
                visual.HitLine.RightTapped -= OnEdgeRightTapped;
                DrawingCanvas.Children.Remove(visual.HitLine);
                DrawingCanvas.Children.Remove(visual.ShaftLine);
                DrawingCanvas.Children.Remove(visual.ArrowHead);
            }

            _edgeVisuals.Clear();
            _hoveredEdge = null;
            UpdateCanvasCursor();
        }

        if (e.NewItems is not null)
        {
            foreach (EdgeViewModel edge in e.NewItems)
            {
                AddEdgeElement(edge);
            }
        }
    }

    private void AddNodeElement(NodeViewModel node)
    {
        bool isTextNode = node.Kind == NodeKind.Text;
        bool isDatabaseNode = node.Kind == NodeKind.Database;
        bool isGroupNode = node.Kind == NodeKind.Group;
        bool isLeftTopText = isTextNode || isGroupNode;

        var displayTextBlock = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            IsHitTestVisible = false,
            Padding = isGroupNode
                ? new Thickness(10, 6, 10, 6)
                : isTextNode
                    ? new Thickness(6, 4, 6, 4)
                    : new Thickness(8, 4, 8, 4),
            HorizontalAlignment = isLeftTopText ? HorizontalAlignment.Stretch : HorizontalAlignment.Center,
            VerticalAlignment = isLeftTopText ? VerticalAlignment.Top : VerticalAlignment.Center,
            TextAlignment = isLeftTopText ? TextAlignment.Left : TextAlignment.Center,
            FontWeight = isGroupNode ? FontWeights.SemiBold : FontWeights.Normal
        };

        var editTextBox = new TextBox
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            BorderThickness = new Thickness(0),
            Background = new SolidColorBrush(Colors.Transparent),
            MinWidth = 0,
            MinHeight = 0,
            Padding = isGroupNode
                ? new Thickness(10, 6, 10, 6)
                : isTextNode
                    ? new Thickness(6, 4, 6, 4)
                    : new Thickness(8, 4, 8, 4),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = isLeftTopText ? VerticalAlignment.Top : VerticalAlignment.Stretch,
            VerticalContentAlignment = isLeftTopText ? VerticalAlignment.Top : VerticalAlignment.Center,
            TextAlignment = isLeftTopText ? TextAlignment.Left : TextAlignment.Center,
            FontWeight = isGroupNode ? FontWeights.SemiBold : FontWeights.Normal,
            PlaceholderText = node.Kind switch
            {
                NodeKind.Text => "Text",
                NodeKind.Group => "Group",
                NodeKind.Database => "DB",
                _ => "Label"
            },
            Visibility = Visibility.Collapsed
        };

        var contentGrid = new Grid();
        Microsoft.UI.Xaml.Shapes.Path? databaseBodyPath = null;
        Ellipse? databaseTopEllipse = null;
        Rectangle? groupFrameRect = null;

        if (isDatabaseNode)
        {
            databaseBodyPath = new Microsoft.UI.Xaml.Shapes.Path
            {
                IsHitTestVisible = false
            };
            databaseTopEllipse = new Ellipse
            {
                IsHitTestVisible = false,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top
            };
            contentGrid.Children.Add(databaseBodyPath);
            contentGrid.Children.Add(databaseTopEllipse);
        }
        else if (isGroupNode)
        {
            groupFrameRect = new Rectangle
            {
                IsHitTestVisible = false,
                RadiusX = 6,
                RadiusY = 6,
                StrokeDashArray = new DoubleCollection { 6, 3 },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };
            contentGrid.Children.Add(groupFrameRect);
        }

        contentGrid.Children.Add(displayTextBlock);
        contentGrid.Children.Add(editTextBox);

        var border = new Border
        {
            Tag = node,
            CornerRadius = new CornerRadius(isGroupNode ? 6 : 4),
            Child = contentGrid
        };

        if (isTextNode)
        {
            border.MinHeight = 36;
            border.Height = double.NaN;
        }

        Canvas.SetZIndex(border, isGroupNode ? 5 : 20);

        border.PointerPressed += OnNodeBorderPointerPressed;
        border.PointerEntered += OnNodeBorderPointerEntered;
        border.PointerExited += OnNodeBorderPointerExited;
        border.DoubleTapped += OnNodeBorderDoubleTapped;
        border.RightTapped += OnNodeBorderRightTapped;

        TextChangedEventHandler textChangedHandler = (_, _) =>
        {
            if (node.Text != editTextBox.Text)
            {
                node.Text = editTextBox.Text;
            }
        };

        RoutedEventHandler lostFocusHandler = (_, _) =>
        {
            if (node.IsEditing)
            {
                ViewModel.EndEdit();
            }
        };

        KeyEventHandler keyDownHandler = (_, args) =>
        {
            if (args.Key == VirtualKey.Escape ||
                (args.Key == VirtualKey.Enter && IsModifierDown(VirtualKey.Control)))
            {
                ViewModel.EndEdit();
                CanvasFocusHost.Focus(FocusState.Programmatic);
                args.Handled = true;
            }
        };

        SizeChangedEventHandler? sizeChangedHandler = null;
        if (isTextNode)
        {
            sizeChangedHandler = (_, args) =>
            {
                if (args.NewSize.Height > 0 && Math.Abs(node.Height - args.NewSize.Height) > 0.5)
                {
                    node.Height = args.NewSize.Height;
                }
            };
            border.SizeChanged += sizeChangedHandler;
        }

        editTextBox.TextChanged += textChangedHandler;
        editTextBox.LostFocus += lostFocusHandler;
        editTextBox.KeyDown += keyDownHandler;

        NodeVisual visual = null!;
        PropertyChangedEventHandler propertyChangedHandler = (_, args) =>
        {
            if (args.PropertyName == nameof(NodeViewModel.Kind))
            {
                RemoveNodeElement(node);
                AddNodeElement(node);
                SyncNodeZIndices();
                if (node.Kind is NodeKind.Rect or NodeKind.Database &&
                    !ViewModel.IsRestoringDocument &&
                    _nodeVisuals.TryGetValue(node.Id, out NodeVisual? rebuiltVisual))
                {
                    EnsureNodeFitsTextHeight(rebuiltVisual, node);
                }

                if (node == ViewModel.SelectedNode)
                {
                    UpdateResizeHandles();
                }

                return;
            }

            if (args.PropertyName is nameof(NodeViewModel.X)
                or nameof(NodeViewModel.Y)
                or nameof(NodeViewModel.Width)
                or nameof(NodeViewModel.Height)
                or nameof(NodeViewModel.Text)
                or nameof(NodeViewModel.FontSize)
                or nameof(NodeViewModel.IsAutoWidth)
                or nameof(NodeViewModel.Color)
                or nameof(NodeViewModel.IsSelected)
                or nameof(NodeViewModel.IsEditing))
            {
                ApplyNodeVisual(visual, node);

                if (args.PropertyName is nameof(NodeViewModel.Text) or nameof(NodeViewModel.FontSize) &&
                    node.Kind is NodeKind.Rect or NodeKind.Database &&
                    !ViewModel.IsRestoringDocument)
                {
                    EnsureNodeFitsTextHeight(visual, node);
                }

                if (node == ViewModel.SelectedNode &&
                    args.PropertyName is nameof(NodeViewModel.X)
                        or nameof(NodeViewModel.Y)
                        or nameof(NodeViewModel.Width)
                        or nameof(NodeViewModel.Height))
                {
                    UpdateResizeHandles();
                }

                if (args.PropertyName == nameof(NodeViewModel.IsEditing) && node.IsEditing)
                {
                    if (editTextBox.Text != node.Text)
                    {
                        editTextBox.Text = node.Text;
                    }

                    FocusEditTextBox(editTextBox);
                }
            }
        };

        visual = new NodeVisual
        {
            Node = node,
            RootBorder = border,
            DisplayTextBlock = displayTextBlock,
            EditTextBox = editTextBox,
            PropertyChangedHandler = propertyChangedHandler,
            TextChangedHandler = textChangedHandler,
            LostFocusHandler = lostFocusHandler,
            KeyDownHandler = keyDownHandler,
            SizeChangedHandler = sizeChangedHandler,
            DatabaseBodyPath = databaseBodyPath,
            DatabaseTopEllipse = databaseTopEllipse,
            GroupFrameRect = groupFrameRect
        };

        node.PropertyChanged += propertyChangedHandler;
        _nodeVisuals[node.Id] = visual;

        ApplyNodeVisual(visual, node);
        DrawingCanvas.Children.Add(border);

        if (node.IsEditing)
        {
            FocusEditTextBox(editTextBox);
        }
    }

    private void RemoveNodeElement(NodeViewModel node)
    {
        if (!_nodeVisuals.Remove(node.Id, out NodeVisual? visual))
        {
            return;
        }

        if (_hoveredNode == node)
        {
            _hoveredNode = null;
            UpdateCanvasCursor();
        }

        node.PropertyChanged -= visual.PropertyChangedHandler;
        DetachNodeVisual(visual);
        DrawingCanvas.Children.Remove(visual.RootBorder);
    }

    private void DetachNodeVisual(NodeVisual visual)
    {
        visual.RootBorder.PointerPressed -= OnNodeBorderPointerPressed;
        visual.RootBorder.PointerEntered -= OnNodeBorderPointerEntered;
        visual.RootBorder.PointerExited -= OnNodeBorderPointerExited;
        visual.RootBorder.DoubleTapped -= OnNodeBorderDoubleTapped;
        visual.RootBorder.RightTapped -= OnNodeBorderRightTapped;
        visual.EditTextBox.TextChanged -= visual.TextChangedHandler;
        visual.EditTextBox.LostFocus -= visual.LostFocusHandler;
        visual.EditTextBox.KeyDown -= visual.KeyDownHandler;

        if (visual.SizeChangedHandler is not null)
        {
            visual.RootBorder.SizeChanged -= visual.SizeChangedHandler;
        }
    }

    private void AddEdgeElement(EdgeViewModel edge)
    {
        var hitLine = new Line
        {
            Tag = edge,
            Stroke = new SolidColorBrush(Colors.Transparent),
            StrokeThickness = 14
        };
        Canvas.SetZIndex(hitLine, EdgeHitZIndex);
        hitLine.PointerPressed += OnEdgePointerPressed;
        hitLine.PointerEntered += OnEdgePointerEntered;
        hitLine.PointerExited += OnEdgePointerExited;
        hitLine.RightTapped += OnEdgeRightTapped;

        var shaftLine = new Line
        {
            IsHitTestVisible = false
        };
        Canvas.SetZIndex(shaftLine, EdgeVisualZIndex);

        var arrowHead = new Polygon
        {
            IsHitTestVisible = false
        };
        Canvas.SetZIndex(arrowHead, EdgeVisualZIndex);

        EdgeVisual visual = null!;
        PropertyChangedEventHandler propertyChangedHandler = (_, args) =>
        {
            if (args.PropertyName is nameof(EdgeViewModel.X1)
                or nameof(EdgeViewModel.Y1)
                or nameof(EdgeViewModel.X2)
                or nameof(EdgeViewModel.Y2)
                or nameof(EdgeViewModel.HeadLeftX)
                or nameof(EdgeViewModel.HeadLeftY)
                or nameof(EdgeViewModel.HeadRightX)
                or nameof(EdgeViewModel.HeadRightY)
                or nameof(EdgeViewModel.IsSelected)
                or nameof(EdgeViewModel.Kind))
            {
                ApplyEdgeVisual(visual, edge);
            }
        };

        visual = new EdgeVisual
        {
            Edge = edge,
            HitLine = hitLine,
            ShaftLine = shaftLine,
            ArrowHead = arrowHead,
            PropertyChangedHandler = propertyChangedHandler
        };

        edge.PropertyChanged += propertyChangedHandler;
        _edgeVisuals[edge.Id] = visual;

        ApplyEdgeVisual(visual, edge);
        DrawingCanvas.Children.Add(hitLine);
        DrawingCanvas.Children.Add(shaftLine);
        DrawingCanvas.Children.Add(arrowHead);
    }

    private void RemoveEdgeElement(EdgeViewModel edge)
    {
        if (!_edgeVisuals.Remove(edge.Id, out EdgeVisual? visual))
        {
            return;
        }

        if (_hoveredEdge == edge)
        {
            _hoveredEdge = null;
            UpdateCanvasCursor();
        }

        edge.PropertyChanged -= visual.PropertyChangedHandler;
        visual.HitLine.PointerPressed -= OnEdgePointerPressed;
        visual.HitLine.PointerEntered -= OnEdgePointerEntered;
        visual.HitLine.PointerExited -= OnEdgePointerExited;
        visual.HitLine.RightTapped -= OnEdgeRightTapped;
        DrawingCanvas.Children.Remove(visual.HitLine);
        DrawingCanvas.Children.Remove(visual.ShaftLine);
        DrawingCanvas.Children.Remove(visual.ArrowHead);
    }

    private void ApplyEdgeVisual(EdgeVisual visual, EdgeViewModel edge)
    {
        visual.HitLine.X1 = edge.X1;
        visual.HitLine.Y1 = edge.Y1;
        visual.HitLine.X2 = edge.X2;
        visual.HitLine.Y2 = edge.Y2;

        visual.ShaftLine.X1 = edge.X1;
        visual.ShaftLine.Y1 = edge.Y1;
        visual.ShaftLine.X2 = edge.X2;
        visual.ShaftLine.Y2 = edge.Y2;

        bool isHovered = _hoveredEdge == edge && ViewModel.CurrentMode == ToolMode.Select;
        bool isDark = IsDarkTheme;
        Color accent = GetAccentColor(isDark);
        Brush strokeBrush;
        double thickness;

        if (edge.IsSelected)
        {
            strokeBrush = new SolidColorBrush(accent);
            thickness = 3;
        }
        else if (isHovered)
        {
            strokeBrush = new SolidColorBrush(Color.FromArgb(200, accent.R, accent.G, accent.B));
            thickness = 2.5;
        }
        else
        {
            strokeBrush = new SolidColorBrush(
                isDark ? Color.FromArgb(255, 139, 148, 158) : Color.FromArgb(255, 51, 65, 85));
            thickness = 2;
        }

        visual.ShaftLine.Stroke = strokeBrush;
        visual.ShaftLine.StrokeThickness = thickness;
        visual.ArrowHead.Visibility = edge.Kind == EdgeKind.Arrow ? Visibility.Visible : Visibility.Collapsed;
        visual.ArrowHead.Fill = strokeBrush;
        visual.ArrowHead.Points = new PointCollection
        {
            new Point(edge.X2, edge.Y2),
            new Point(edge.HeadLeftX, edge.HeadLeftY),
            new Point(edge.HeadRightX, edge.HeadRightY)
        };
    }

    private void FocusEditTextBox(TextBox editTextBox)
    {
        DispatcherQueue.TryEnqueue(Microsoft.UI.Dispatching.DispatcherQueuePriority.Low, () =>
        {
            if (editTextBox.Visibility == Visibility.Visible)
            {
                editTextBox.Focus(FocusState.Programmatic);
                editTextBox.SelectAll();
            }
        });
    }

    private static void EnsureNodeFitsTextHeight(NodeVisual visual, NodeViewModel node)
    {
        if (string.IsNullOrEmpty(node.Text))
        {
            return;
        }

        double availableWidth = Math.Max(20, node.Width - 16);
        var measureBlock = new TextBlock
        {
            Text = node.Text,
            FontSize = node.FontSize,
            TextWrapping = TextWrapping.Wrap,
            Padding = visual.DisplayTextBlock.Padding
        };
        measureBlock.Measure(new Size(availableWidth, double.PositiveInfinity));

        double extraTop = node.Kind == NodeKind.Database
            ? Math.Clamp(node.Height * 0.24, 14, 28)
            : 0;
        double requiredHeight = Math.Ceiling(measureBlock.DesiredSize.Height + extraTop + 12);
        if (requiredHeight > node.Height + 1)
        {
            node.Height = requiredHeight;
        }
    }

    private static double MeasureAutoTextWidth(NodeVisual visual, NodeViewModel node)
    {
        string textToMeasure = string.IsNullOrEmpty(node.Text) ? "Text" : node.Text;
        var measureBlock = new TextBlock
        {
            Text = textToMeasure,
            FontSize = node.FontSize,
            TextWrapping = TextWrapping.NoWrap,
            Padding = visual.DisplayTextBlock.Padding
        };
        measureBlock.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        double minWidth = node.IsEditing ? 80 : 48;
        double extraBuffer = node.IsEditing ? 28 : 4;
        return Math.Max(minWidth, Math.Ceiling(measureBlock.DesiredSize.Width + 3 + extraBuffer));
    }

    private void ApplyNodeVisual(NodeVisual visual, NodeViewModel node)
    {
        Border border = visual.RootBorder;
        TextBlock displayTextBlock = visual.DisplayTextBlock;
        TextBox editTextBox = visual.EditTextBox;

        displayTextBlock.FontSize = node.FontSize;
        editTextBox.FontSize = node.FontSize;

        Canvas.SetLeft(border, node.X);
        Canvas.SetTop(border, node.Y);

        if (node.Kind == NodeKind.Text)
        {
            border.Height = double.NaN;
            displayTextBlock.TextWrapping = TextWrapping.Wrap;
            editTextBox.TextWrapping = TextWrapping.Wrap;
            if (node.IsAutoWidth)
            {
                double autoWidth = MeasureAutoTextWidth(visual, node);
                border.MinWidth = node.IsEditing ? 80 : 48;
                border.Width = autoWidth;

                if (Math.Abs(node.Width - autoWidth) > 0.5)
                {
                    node.Width = autoWidth;
                }
            }
            else
            {
                border.Width = node.Width;
                border.MinWidth = 60;
            }
        }
        else
        {
            border.MinWidth = 0;
            border.MinHeight = 0;
            border.Width = node.Width;
            border.Height = node.Height;
        }

        bool isHovered =
            _hoveredNode == node &&
            !node.IsEditing &&
            (node.Kind == NodeKind.Group
                ? ViewModel.CurrentMode is ToolMode.Select or ToolMode.Arrow or ToolMode.Line
                : ViewModel.CurrentMode is ToolMode.Select or ToolMode.Arrow or ToolMode.Line or ToolMode.Text);

        bool isDark = IsDarkTheme;
        Color accent = GetAccentColor(isDark);
        (Color fillColor, Color strokeColor, Color groupFillColor, Color textColor) =
            GetNodePalette(node.Color, isDark);

        Color hoverStroke = node.Color == NodeColor.Default
            ? Color.FromArgb(190, accent.R, accent.G, accent.B)
            : strokeColor;

        if (node.Kind == NodeKind.Text)
        {
            if (node.IsEditing)
            {
                border.Background = new SolidColorBrush(
                    isDark ? Color.FromArgb(255, 22, 27, 34) : Color.FromArgb(255, 255, 255, 255));
                border.BorderBrush = new SolidColorBrush(accent);
                border.BorderThickness = new Thickness(1.5);
            }
            else if (node.IsSelected)
            {
                border.Background = isHovered
                    ? new SolidColorBrush(Color.FromArgb(22, accent.R, accent.G, accent.B))
                    : new SolidColorBrush(Colors.Transparent);
                border.BorderBrush = new SolidColorBrush(accent);
                border.BorderThickness = new Thickness(1.5);
            }
            else if (isHovered)
            {
                border.Background = new SolidColorBrush(Color.FromArgb(22, accent.R, accent.G, accent.B));
                border.BorderBrush = new SolidColorBrush(Color.FromArgb(170, accent.R, accent.G, accent.B));
                border.BorderThickness = new Thickness(1.5);
            }
            else
            {
                border.Background = new SolidColorBrush(Colors.Transparent);
                border.BorderBrush = new SolidColorBrush(Colors.Transparent);
                border.BorderThickness = new Thickness(1.5);
            }
        }
        else if (node.Kind == NodeKind.Database)
        {
            border.Background = new SolidColorBrush(Colors.Transparent);
            border.BorderBrush = new SolidColorBrush(Colors.Transparent);
            border.BorderThickness = new Thickness(0);

            Brush fillBrush = new SolidColorBrush(fillColor);
            Brush strokeBrush;
            double thickness;

            if (node.IsSelected || node.IsEditing)
            {
                strokeBrush = new SolidColorBrush(accent);
                thickness = 2.5;
            }
            else if (isHovered)
            {
                strokeBrush = new SolidColorBrush(hoverStroke);
                thickness = 2.0;
            }
            else
            {
                strokeBrush = new SolidColorBrush(strokeColor);
                thickness = 1.5;
            }

            double inset = thickness / 2;
            double x0 = inset;
            double x1 = Math.Max(x0 + 2, node.Width - inset);
            double drawW = x1 - x0;
            double rx = drawW / 2;
            double capH = Math.Clamp(node.Height * 0.24, 14, 28);
            double ry = Math.Max(4, (capH - thickness) / 2);
            double yTopCenter = inset + ry;
            double yBottomCenter = Math.Max(yTopCenter + 2, node.Height - inset - ry);

            if (visual.DatabaseBodyPath is not null)
            {
                var figure = new PathFigure
                {
                    StartPoint = new Point(x0, yTopCenter),
                    IsClosed = true,
                    IsFilled = true
                };
                figure.Segments.Add(new LineSegment { Point = new Point(x0, yBottomCenter) });
                figure.Segments.Add(new ArcSegment
                {
                    Point = new Point(x1, yBottomCenter),
                    Size = new Size(rx, ry),
                    SweepDirection = SweepDirection.Counterclockwise
                });
                figure.Segments.Add(new LineSegment { Point = new Point(x1, yTopCenter) });
                figure.Segments.Add(new ArcSegment
                {
                    Point = new Point(x0, yTopCenter),
                    Size = new Size(rx, ry),
                    SweepDirection = SweepDirection.Counterclockwise
                });

                var geometry = new PathGeometry();
                geometry.Figures.Add(figure);

                visual.DatabaseBodyPath.Data = geometry;
                visual.DatabaseBodyPath.Fill = fillBrush;
                visual.DatabaseBodyPath.Stroke = strokeBrush;
                visual.DatabaseBodyPath.StrokeThickness = thickness;
            }

            if (visual.DatabaseTopEllipse is not null)
            {
                visual.DatabaseTopEllipse.Width = drawW;
                visual.DatabaseTopEllipse.Height = ry * 2;
                visual.DatabaseTopEllipse.Margin = new Thickness(x0, inset, 0, 0);
                visual.DatabaseTopEllipse.Fill = fillBrush;
                visual.DatabaseTopEllipse.Stroke = strokeBrush;
                visual.DatabaseTopEllipse.StrokeThickness = thickness;
            }

            displayTextBlock.Margin = new Thickness(0, capH, 0, 0);
            editTextBox.Margin = new Thickness(0, capH, 0, 0);
        }
        else if (node.Kind == NodeKind.Group)
        {
            border.Background = new SolidColorBrush(Colors.Transparent);
            border.BorderBrush = new SolidColorBrush(Colors.Transparent);
            border.BorderThickness = new Thickness(0);

            if (visual.GroupFrameRect is not null)
            {
                if (node.IsSelected || node.IsEditing)
                {
                    visual.GroupFrameRect.Fill = new SolidColorBrush(groupFillColor);
                    visual.GroupFrameRect.Stroke = new SolidColorBrush(accent);
                    visual.GroupFrameRect.StrokeThickness = 2.5;
                }
                else if (isHovered)
                {
                    visual.GroupFrameRect.Fill = new SolidColorBrush(groupFillColor);
                    visual.GroupFrameRect.Stroke = new SolidColorBrush(hoverStroke);
                    visual.GroupFrameRect.StrokeThickness = 2.0;
                }
                else
                {
                    visual.GroupFrameRect.Fill = new SolidColorBrush(groupFillColor);
                    visual.GroupFrameRect.Stroke = new SolidColorBrush(strokeColor);
                    visual.GroupFrameRect.StrokeThickness = 1.5;
                }
            }
        }
        else
        {
            border.Background = new SolidColorBrush(fillColor);

            if (node.IsSelected || node.IsEditing)
            {
                border.BorderBrush = new SolidColorBrush(accent);
                border.BorderThickness = new Thickness(2.5);
            }
            else if (isHovered)
            {
                border.BorderBrush = new SolidColorBrush(hoverStroke);
                border.BorderThickness = new Thickness(2.0);
            }
            else
            {
                border.BorderBrush = new SolidColorBrush(strokeColor);
                border.BorderThickness = new Thickness(1.5);
            }
        }

        bool isPlaceholder = node.Kind is NodeKind.Text or NodeKind.Group && string.IsNullOrEmpty(node.Text);
        displayTextBlock.Text = isPlaceholder
            ? (node.Kind == NodeKind.Group ? "Group" : "Text")
            : node.Text;

        Color placeholderColor = isDark
            ? Color.FromArgb(255, 110, 118, 129)
            : Color.FromArgb(255, 148, 163, 184);
        displayTextBlock.Foreground = new SolidColorBrush(isPlaceholder ? placeholderColor : textColor);
        editTextBox.Foreground = new SolidColorBrush(textColor);

        if (!node.IsEditing && editTextBox.Text != node.Text)
        {
            editTextBox.Text = node.Text;
        }

        displayTextBlock.Visibility = node.IsEditing ? Visibility.Collapsed : Visibility.Visible;
        editTextBox.Visibility = node.IsEditing ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnRootGridKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        bool ctrlDown = IsModifierDown(VirtualKey.Control);
        bool altDown = IsModifierDown(VirtualKey.Menu);
        bool winDown = IsModifierDown(VirtualKey.LeftWindows) || IsModifierDown(VirtualKey.RightWindows);

        // ファイル操作ショートカット（編集中でも Ctrl+S 等を有効にする）
        if (ctrlDown && !altDown && !winDown)
        {
            bool shiftDown = IsModifierDown(VirtualKey.Shift);
            switch (e.Key)
            {
                case VirtualKey.S:
                    _ = SaveFileAsync(forceSaveAs: shiftDown);
                    e.Handled = true;
                    return;
                case VirtualKey.O:
                    _ = OpenFileAsync();
                    e.Handled = true;
                    return;
                case VirtualKey.N:
                    _ = NewFileAsync();
                    e.Handled = true;
                    return;
                case VirtualKey.C when shiftDown:
                    _ = CopyImageToClipboardAsync();
                    e.Handled = true;
                    return;
                case VirtualKey.E when shiftDown:
                    _ = ExportPngAsync();
                    e.Handled = true;
                    return;
                case VirtualKey.A when !shiftDown && !IsTextInputFocused(e.OriginalSource):
                    ViewModel.SelectAllCommand.Execute(null);
                    e.Handled = true;
                    return;
                case VirtualKey.D when !shiftDown && !IsTextInputFocused(e.OriginalSource):
                    ViewModel.DuplicateSelectedCommand.Execute(null);
                    e.Handled = true;
                    return;
                case VirtualKey.Z when !IsTextInputFocused(e.OriginalSource):
                    if (shiftDown)
                    {
                        ViewModel.RedoCommand.Execute(null);
                    }
                    else
                    {
                        ViewModel.UndoCommand.Execute(null);
                    }
                    e.Handled = true;
                    return;
                case VirtualKey.Y when !shiftDown && !IsTextInputFocused(e.OriginalSource):
                    ViewModel.RedoCommand.Execute(null);
                    e.Handled = true;
                    return;
                case (VirtualKey)187 or VirtualKey.Add when !IsTextInputFocused(e.OriginalSource):
                    ViewModel.IncreaseFontSizeCommand.Execute(null);
                    e.Handled = true;
                    return;
                case (VirtualKey)189 or VirtualKey.Subtract when !IsTextInputFocused(e.OriginalSource):
                    ViewModel.DecreaseFontSizeCommand.Execute(null);
                    e.Handled = true;
                    return;
            }

            return;
        }

        if (altDown || winDown || IsTextInputFocused(e.OriginalSource))
        {
            return;
        }

        switch (e.Key)
        {
            case VirtualKey.V:
                ViewModel.SetModeCommand.Execute(ToolMode.Select);
                e.Handled = true;
                break;
            case VirtualKey.R:
                ViewModel.SetModeCommand.Execute(ToolMode.Rect);
                e.Handled = true;
                break;
            case VirtualKey.D:
                ViewModel.SetModeCommand.Execute(ToolMode.Database);
                e.Handled = true;
                break;
            case VirtualKey.G:
                ViewModel.SetModeCommand.Execute(ToolMode.Group);
                e.Handled = true;
                break;
            case VirtualKey.A:
                ViewModel.SetModeCommand.Execute(ToolMode.Arrow);
                e.Handled = true;
                break;
            case VirtualKey.L:
                ViewModel.SetModeCommand.Execute(ToolMode.Line);
                e.Handled = true;
                break;
            case VirtualKey.T:
                ViewModel.SetModeCommand.Execute(ToolMode.Text);
                e.Handled = true;
                break;
            case VirtualKey.Enter:
            case VirtualKey.F2:
                if (ViewModel.SelectedNodeCount == 1)
                {
                    ViewModel.BeginEditSelectedNode();
                    e.Handled = true;
                }
                break;
            case VirtualKey.Escape:
                ViewModel.HandleEscape();
                e.Handled = true;
                break;
            case VirtualKey.Delete:
                ViewModel.DeleteSelectedCommand.Execute(null);
                e.Handled = true;
                break;
            case (VirtualKey)221 or (VirtualKey)187 or VirtualKey.Add:
                if (ViewModel.SelectedNode is not null)
                {
                    ViewModel.IncreaseFontSizeCommand.Execute(null);
                    e.Handled = true;
                }
                break;
            case (VirtualKey)219 or (VirtualKey)189 or VirtualKey.Subtract:
                if (ViewModel.SelectedNode is not null)
                {
                    ViewModel.DecreaseFontSizeCommand.Execute(null);
                    e.Handled = true;
                }
                break;
            case VirtualKey.Number1 or VirtualKey.NumberPad1:
                if (ViewModel.SelectedNode is not null)
                {
                    ViewModel.SetSelectedNodeColorCommand.Execute(NodeColor.Default);
                    e.Handled = true;
                }
                break;
            case VirtualKey.Number2 or VirtualKey.NumberPad2:
                if (ViewModel.SelectedNode is not null)
                {
                    ViewModel.SetSelectedNodeColorCommand.Execute(NodeColor.Blue);
                    e.Handled = true;
                }
                break;
            case VirtualKey.Number3 or VirtualKey.NumberPad3:
                if (ViewModel.SelectedNode is not null)
                {
                    ViewModel.SetSelectedNodeColorCommand.Execute(NodeColor.Emerald);
                    e.Handled = true;
                }
                break;
            case VirtualKey.Number4 or VirtualKey.NumberPad4:
                if (ViewModel.SelectedNode is not null)
                {
                    ViewModel.SetSelectedNodeColorCommand.Execute(NodeColor.Amber);
                    e.Handled = true;
                }
                break;
            case VirtualKey.Number5 or VirtualKey.NumberPad5:
                if (ViewModel.SelectedNode is not null)
                {
                    ViewModel.SetSelectedNodeColorCommand.Execute(NodeColor.Purple);
                    e.Handled = true;
                }
                break;
            case VirtualKey.Number6 or VirtualKey.NumberPad6:
                if (ViewModel.SelectedNode is not null)
                {
                    ViewModel.SetSelectedNodeColorCommand.Execute(NodeColor.Rose);
                    e.Handled = true;
                }
                break;
        }
    }

    private bool IsTextInputFocused(object? originalSource)
    {
        if (IsTextInputControl(originalSource))
        {
            return true;
        }

        if (Content?.XamlRoot is XamlRoot xamlRoot &&
            IsTextInputControl(FocusManager.GetFocusedElement(xamlRoot)))
        {
            return true;
        }

        return false;
    }

    private static bool IsDescendantOfTextInputControl(DependencyObject? element)
    {
        DependencyObject? current = element;
        while (current is not null)
        {
            if (IsTextInputControl(current))
            {
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }

    private static bool IsTextInputControl(object? element) =>
        element is TextBox
            or PasswordBox
            or RichEditBox
            or AutoSuggestBox
            or NumberBox
            or ComboBox { IsEditable: true };

    private static bool IsModifierDown(VirtualKey key) =>
        (InputKeyboardSource.GetKeyStateForCurrentThread(key) & CoreVirtualKeyStates.Down) == CoreVirtualKeyStates.Down;

    public Visibility GetSelectedNodeVisibility(bool hasSelectedNode) =>
        hasSelectedNode ? Visibility.Visible : Visibility.Collapsed;

    private static Brush GetThemeBrush(string key, Color fallbackColor)
    {
        if (Application.Current.Resources.TryGetValue(key, out object value) && value is Brush brush)
        {
            return brush;
        }

        return new SolidColorBrush(fallbackColor);
    }
}
