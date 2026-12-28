using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ZukaiPad.Models;
using ZukaiPad.Services;

namespace ZukaiPad.ViewModels;

/// <summary>
/// メイン画面の状態（ツールモード、ノード・エッジ一覧、選択・ドラッグ・テキスト編集・保存/読込）を管理する ViewModel。
/// </summary>
public partial class MainViewModel : ObservableObject
{
    private const double DefaultRectWidth = 140;
    private const double DefaultRectHeight = 80;
    private const double DefaultDatabaseWidth = 120;
    private const double DefaultDatabaseHeight = 90;
    private const double DefaultGroupWidth = 320;
    private const double DefaultGroupHeight = 220;
    private const double DefaultTextWidth = 180;
    private const double DefaultTextHeight = 36;
    private const double MinDragThreshold = 8;
    private const double MinRectWidth = 40;
    private const double MinRectHeight = 28;
    private const double MinDatabaseWidth = 60;
    private const double MinDatabaseHeight = 56;
    private const double MinGroupWidth = 120;
    private const double MinGroupHeight = 80;
    public const double DefaultFontSize = 14;
    private static readonly double[] FontSizePresets = [12, 14, 18, 24];

    private const double MinTextWidth = 60;
    private const double DuplicateOffset = 24;
    private const int MaxHistorySize = 100;

    private readonly DiagramJsonService _jsonService = new();
    private readonly Dictionary<string, PropertyChangedEventHandler> _nodeDirtyHandlers = new();
    private readonly List<DiagramDocument> _undoStack = new();
    private readonly List<DiagramDocument> _redoStack = new();
    private int? _savedUndoDepth = 0;
    private bool _suppressDirtyTracking;

    private readonly List<NodeViewModel> _selectedNodes = new();
    private bool _updatingSelection;
    private double _createStartX;
    private double _createStartY;
    private NodeKind _creatingShapeKind = NodeKind.Rect;
    private List<(NodeViewModel Node, double StartX, double StartY)>? _draggingNodes;
    private double _dragStartPointerX;
    private double _dragStartPointerY;
    private double _dragMinStartX;
    private double _dragMinStartY;
    private NodeViewModel? _pendingSingleSelectOnClick;
    private DiagramDocument? _dragBeforeSnapshot;
    private double _marqueeStartX;
    private double _marqueeStartY;
    private bool _marqueeAdditive;
    private List<NodeViewModel> _marqueeInitialSelection = new();
    private NodeViewModel? _arrowSourceNode;
    private bool _arrowDraggedAway;
    private bool _returnToSelectOnArrowCancel;
    private NodeViewModel? _resizingNode;
    private ResizeHandle _activeResizeHandle;
    private double _resizeStartPointerX;
    private double _resizeStartPointerY;
    private double _resizeStartX;
    private double _resizeStartY;
    private double _resizeStartWidth;
    private double _resizeStartHeight;
    private bool _resizeStartIsAutoWidth;
    private DiagramDocument? _resizeBeforeSnapshot;
    private DiagramDocument? _editBeforeSnapshot;
    private string? _editInitialText;
    private bool _editIsNewNode;

    public ObservableCollection<NodeViewModel> Nodes { get; } = new();

    public ObservableCollection<EdgeViewModel> Edges { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSelectMode))]
    [NotifyPropertyChangedFor(nameof(IsRectMode))]
    [NotifyPropertyChangedFor(nameof(IsDatabaseMode))]
    [NotifyPropertyChangedFor(nameof(IsGroupMode))]
    [NotifyPropertyChangedFor(nameof(IsArrowMode))]
    [NotifyPropertyChangedFor(nameof(IsLineMode))]
    [NotifyPropertyChangedFor(nameof(IsTextMode))]
    [NotifyPropertyChangedFor(nameof(CurrentModeName))]
    [NotifyPropertyChangedFor(nameof(ShowResizeHandles))]
    [NotifyPropertyChangedFor(nameof(StatusLeftText))]
    public partial ToolMode CurrentMode { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowResizeHandles))]
    [NotifyPropertyChangedFor(nameof(HasSelectedNode))]
    [NotifyPropertyChangedFor(nameof(ShowSelectionFloatingBar))]
    [NotifyPropertyChangedFor(nameof(SelectedFontSizeLabel))]
    [NotifyPropertyChangedFor(nameof(SelectedNodeColor))]
    [NotifyPropertyChangedFor(nameof(StatusLeftText))]
    public partial NodeViewModel? SelectedNode { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSelectionFloatingBar))]
    public partial bool IsContextMenuOpen { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLeftText))]
    public partial EdgeViewModel? SelectedEdge { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowResizeHandles))]
    [NotifyPropertyChangedFor(nameof(StatusLeftText))]
    public partial NodeViewModel? EditingNode { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WindowTitle))]
    public partial string? CurrentFilePath { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WindowTitle))]
    public partial bool HasUnsavedChanges { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLeftText))]
    public partial string? StatusNotification { get; set; }

    [ObservableProperty]
    public partial bool IsCreatingShape { get; set; }

    [ObservableProperty]
    public partial double DraftX { get; set; }

    [ObservableProperty]
    public partial double DraftY { get; set; }

    [ObservableProperty]
    public partial double DraftWidth { get; set; }

    [ObservableProperty]
    public partial double DraftHeight { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLeftText))]
    public partial bool IsCreatingArrow { get; set; }

    [ObservableProperty]
    public partial double DraftArrowX1 { get; set; }

    [ObservableProperty]
    public partial double DraftArrowY1 { get; set; }

    [ObservableProperty]
    public partial double DraftArrowX2 { get; set; }

    [ObservableProperty]
    public partial double DraftArrowY2 { get; set; }

    [ObservableProperty]
    public partial bool IsMarqueeSelecting { get; set; }

    [ObservableProperty]
    public partial double MarqueeX { get; set; }

    [ObservableProperty]
    public partial double MarqueeY { get; set; }

    [ObservableProperty]
    public partial double MarqueeWidth { get; set; }

    [ObservableProperty]
    public partial double MarqueeHeight { get; set; }

    public bool IsSelectMode => CurrentMode == ToolMode.Select;

    public bool IsRectMode => CurrentMode == ToolMode.Rect;

    public bool IsDatabaseMode => CurrentMode == ToolMode.Database;

    public bool IsGroupMode => CurrentMode == ToolMode.Group;

    public bool IsArrowMode => CurrentMode == ToolMode.Arrow;

    public bool IsLineMode => CurrentMode == ToolMode.Line;

    public bool IsTextMode => CurrentMode == ToolMode.Text;

    public bool ShowResizeHandles =>
        CurrentMode == ToolMode.Select && _selectedNodes.Count == 1 && SelectedNode is not null && EditingNode is null;

    public bool IsDraggingNode => _draggingNodes is { Count: > 0 };

    public ResizeHandle? ActiveResizeHandle => _resizingNode is not null ? _activeResizeHandle : null;

    public IReadOnlyList<NodeViewModel> SelectedNodes => _selectedNodes;

    public int SelectedNodeCount => _selectedNodes.Count;

    public bool HasSelectedNode => _selectedNodes.Count > 0;

    public bool HasMultipleSelectedNodes => _selectedNodes.Count > 1;

    public bool CanMatchSelectedWidths => _selectedNodes.Count >= 2;

    public bool CanMatchSelectedHeights => _selectedNodes.Count(node => node.Kind != NodeKind.Text) >= 2;

    public bool CanMatchSelectedSize => _selectedNodes.Count >= 2;

    public bool CanDistributeSelected => _selectedNodes.Count >= 3;

    public bool CanAlignSelected => _selectedNodes.Count >= 2;

    public string SelectedCountBadgeText => $"{_selectedNodes.Count} selected";

    public bool ShowSelectionFloatingBar => HasSelectedNode && !IsContextMenuOpen;

    public NodeColor? UniformSelectedNodeColor
    {
        get
        {
            if (_selectedNodes.Count == 0)
            {
                return null;
            }

            NodeColor first = _selectedNodes[0].Color;
            for (int i = 1; i < _selectedNodes.Count; i++)
            {
                if (_selectedNodes[i].Color != first)
                {
                    return null;
                }
            }

            return first;
        }
    }

    public double? UniformSelectedFontSize
    {
        get
        {
            if (_selectedNodes.Count == 0)
            {
                return null;
            }

            double first = _selectedNodes[0].FontSize;
            for (int i = 1; i < _selectedNodes.Count; i++)
            {
                if (Math.Abs(_selectedNodes[i].FontSize - first) >= 0.1)
                {
                    return null;
                }
            }

            return first;
        }
    }

    public string SelectedFontSizeLabel
    {
        get
        {
            if (_selectedNodes.Count == 0)
            {
                return $"{DefaultFontSize:0}px";
            }

            return UniformSelectedFontSize is double size ? $"{size:0}px" : "--";
        }
    }

    public NodeColor SelectedNodeColor => UniformSelectedNodeColor ?? NodeColor.Default;

    public static IReadOnlyList<double> AvailableFontSizes => FontSizePresets;

    public bool IsRestoringDocument => _suppressDirtyTracking;

    public bool CanUndo => _undoStack.Count > 0;

    public bool CanRedo => _redoStack.Count > 0;

    public string CurrentModeName => CurrentMode.ToString();

    public string WindowTitle
    {
        get
        {
            string fileName = string.IsNullOrEmpty(CurrentFilePath)
                ? "Untitled"
                : Path.GetFileName(CurrentFilePath);
            return HasUnsavedChanges ? $"*{fileName} - ZukaiPad" : $"{fileName} - ZukaiPad";
        }
    }

    public string SuggestedFileName =>
        string.IsNullOrEmpty(CurrentFilePath)
            ? "diagram"
            : Path.GetFileNameWithoutExtension(CurrentFilePath);

    public string StatusLeftText
    {
        get
        {
            if (EditingNode is not null)
            {
                return $"EDITING {EditingNode.Kind.ToString().ToUpperInvariant()}  •  [Esc] / [Ctrl+Enter] Done";
            }

            if (IsCreatingArrow)
            {
                string label = CurrentMode == ToolMode.Line ? "LINE" : "ARROW";
                return $"{label}  •  Drag or click target node  •  [Esc] Cancel";
            }

            string baseText = SelectedNodeCount > 1
                ? $"{CurrentModeName.ToUpperInvariant()}  •  {SelectedNodeCount} selected  •  Nodes: {Nodes.Count}  Edges: {Edges.Count}"
                : $"{CurrentModeName.ToUpperInvariant()}  •  Nodes: {Nodes.Count}  Edges: {Edges.Count}";
            return string.IsNullOrWhiteSpace(StatusNotification)
                ? baseText
                : $"{StatusNotification}  •  {baseText}";
        }
    }

    public string StatusRightText =>
        "[V] Select  [R] Rect  [D] DB  [G] Group  [A] Arrow  [L] Line  [T] Text  [-/+] Font  [1-6] Color  [Del] Del";

    public MainViewModel()
    {
        CurrentMode = ToolMode.Select;
        Nodes.CollectionChanged += OnNodesCollectionChanged;
        Edges.CollectionChanged += OnEdgesCollectionChanged;
    }

    private void OnNodesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Move)
        {
            if (!_suppressDirtyTracking)
            {
                HasUnsavedChanges = true;
                StatusNotification = null;
            }

            OnPropertyChanged(nameof(StatusLeftText));
            return;
        }

        if (e.OldItems is not null)
        {
            foreach (NodeViewModel node in e.OldItems)
            {
                DetachNodeDirtyTracking(node);
            }
        }

        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            foreach (NodeViewModel node in Nodes)
            {
                DetachNodeDirtyTracking(node);
            }

            _nodeDirtyHandlers.Clear();
        }

        if (e.NewItems is not null)
        {
            foreach (NodeViewModel node in e.NewItems)
            {
                AttachNodeDirtyTracking(node);
            }
        }

        if (!_suppressDirtyTracking)
        {
            HasUnsavedChanges = true;
            StatusNotification = null;
        }

        OnPropertyChanged(nameof(StatusLeftText));
    }

    private void OnEdgesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!_suppressDirtyTracking)
        {
            HasUnsavedChanges = true;
            StatusNotification = null;
        }

        OnPropertyChanged(nameof(StatusLeftText));
    }

    private void AttachNodeDirtyTracking(NodeViewModel node)
    {
        if (_nodeDirtyHandlers.ContainsKey(node.Id))
        {
            return;
        }

        PropertyChangedEventHandler handler = (_, args) =>
        {
            if (args.PropertyName == nameof(NodeViewModel.FontSize) && _selectedNodes.Contains(node))
            {
                OnPropertyChanged(nameof(SelectedFontSizeLabel));
                OnPropertyChanged(nameof(UniformSelectedFontSize));
            }
            else if (args.PropertyName == nameof(NodeViewModel.Color) && _selectedNodes.Contains(node))
            {
                OnPropertyChanged(nameof(SelectedNodeColor));
                OnPropertyChanged(nameof(UniformSelectedNodeColor));
            }

            if (_suppressDirtyTracking)
            {
                return;
            }

            bool isContentChange =
                args.PropertyName is nameof(NodeViewModel.Kind)
                    or nameof(NodeViewModel.X)
                    or nameof(NodeViewModel.Y)
                    or nameof(NodeViewModel.Text)
                    or nameof(NodeViewModel.FontSize)
                    or nameof(NodeViewModel.IsAutoWidth)
                    or nameof(NodeViewModel.Color) ||
                (args.PropertyName == nameof(NodeViewModel.Width) && !(node.Kind == NodeKind.Text && node.IsAutoWidth)) ||
                (args.PropertyName == nameof(NodeViewModel.Height) && node.Kind != NodeKind.Text);

            if (isContentChange)
            {
                HasUnsavedChanges = true;
                StatusNotification = null;
            }
        };

        node.PropertyChanged += handler;
        _nodeDirtyHandlers[node.Id] = handler;
    }

    private void DetachNodeDirtyTracking(NodeViewModel node)
    {
        if (_nodeDirtyHandlers.Remove(node.Id, out PropertyChangedEventHandler? handler))
        {
            node.PropertyChanged -= handler;
        }
    }

    partial void OnCurrentModeChanged(ToolMode value)
    {
        EndEdit(returnToSelect: false);
        CancelActiveInteraction();
        StatusNotification = null;
    }

    partial void OnSelectedNodeChanged(NodeViewModel? oldValue, NodeViewModel? newValue)
    {
        if (_updatingSelection)
        {
            return;
        }

        ApplySelectedNodes(newValue is not null ? [newValue] : [], newValue);
    }

    partial void OnSelectedEdgeChanged(EdgeViewModel? oldValue, EdgeViewModel? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.IsSelected = false;
        }

        if (newValue is not null)
        {
            newValue.IsSelected = true;
            if (!_updatingSelection)
            {
                ApplySelectedNodes([]);
            }
        }
    }

    private void ApplySelectedNodes(IReadOnlyList<NodeViewModel> nextNodes, NodeViewModel? primary = null)
    {
        var nextList = new List<NodeViewModel>(nextNodes.Count);
        var nextSet = new HashSet<NodeViewModel>();
        foreach (NodeViewModel node in nextNodes)
        {
            if (nextSet.Add(node))
            {
                nextList.Add(node);
            }
        }

        foreach (NodeViewModel oldNode in _selectedNodes)
        {
            if (!nextSet.Contains(oldNode))
            {
                oldNode.IsSelected = false;
            }
        }

        foreach (NodeViewModel newNode in nextList)
        {
            newNode.IsSelected = true;
        }

        _selectedNodes.Clear();
        _selectedNodes.AddRange(nextList);

        NodeViewModel? nextPrimary = (primary is not null && nextSet.Contains(primary))
            ? primary
            : (_selectedNodes.Count > 0 ? _selectedNodes[^1] : null);

        _updatingSelection = true;
        try
        {
            if (_selectedNodes.Count > 0 && SelectedEdge is not null)
            {
                SelectedEdge = null;
            }

            SelectedNode = nextPrimary;
        }
        finally
        {
            _updatingSelection = false;
        }

        NotifySelectionChanged();
    }

    private void NotifySelectionChanged()
    {
        OnPropertyChanged(nameof(SelectedNodeCount));
        OnPropertyChanged(nameof(HasSelectedNode));
        OnPropertyChanged(nameof(HasMultipleSelectedNodes));
        OnPropertyChanged(nameof(CanMatchSelectedWidths));
        OnPropertyChanged(nameof(CanMatchSelectedHeights));
        OnPropertyChanged(nameof(CanMatchSelectedSize));
        OnPropertyChanged(nameof(CanDistributeSelected));
        OnPropertyChanged(nameof(CanAlignSelected));
        OnPropertyChanged(nameof(SelectedCountBadgeText));
        OnPropertyChanged(nameof(ShowResizeHandles));
        OnPropertyChanged(nameof(ShowSelectionFloatingBar));
        OnPropertyChanged(nameof(SelectedFontSizeLabel));
        OnPropertyChanged(nameof(UniformSelectedNodeColor));
        OnPropertyChanged(nameof(UniformSelectedFontSize));
        OnPropertyChanged(nameof(SelectedNodeColor));
        OnPropertyChanged(nameof(StatusLeftText));

        IncreaseFontSizeCommand.NotifyCanExecuteChanged();
        DecreaseFontSizeCommand.NotifyCanExecuteChanged();
        SetSelectedNodeFontSizeCommand.NotifyCanExecuteChanged();
        SetSelectedNodeColorCommand.NotifyCanExecuteChanged();
        DuplicateSelectedCommand.NotifyCanExecuteChanged();
        MatchSelectedWidthsCommand.NotifyCanExecuteChanged();
        MatchSelectedHeightsCommand.NotifyCanExecuteChanged();
        MatchSelectedSizeCommand.NotifyCanExecuteChanged();
        DistributeSelectedHorizontallyCommand.NotifyCanExecuteChanged();
        DistributeSelectedVerticallyCommand.NotifyCanExecuteChanged();
        AlignSelectedCommand.NotifyCanExecuteChanged();
    }

    public void ClearSelection()
    {
        ApplySelectedNodes([]);
        SelectedEdge = null;
    }

    public void RestoreSelection(IReadOnlyList<NodeViewModel> nodes, EdgeViewModel? edge)
    {
        if (nodes.Count > 0)
        {
            ApplySelectedNodes(nodes);
        }
        else if (edge is not null)
        {
            SelectedEdge = edge;
        }
        else
        {
            ClearSelection();
        }
    }

    [RelayCommand]
    private void SelectAll()
    {
        if (EditingNode is not null || Nodes.Count == 0)
        {
            return;
        }

        CancelActiveInteraction();
        CurrentMode = ToolMode.Select;
        ApplySelectedNodes(Nodes.ToList());
    }

    private void ToggleNodeSelection(NodeViewModel node)
    {
        List<NodeViewModel> list = _selectedNodes.ToList();
        bool added;
        if (list.Remove(node))
        {
            added = false;
        }
        else
        {
            list.Add(node);
            added = true;
        }

        ApplySelectedNodes(list, added ? node : null);
    }

    partial void OnEditingNodeChanged(NodeViewModel? oldValue, NodeViewModel? newValue)
    {
        if (oldValue is not null)
        {
            oldValue.IsEditing = false;
        }

        if (newValue is not null)
        {
            newValue.IsEditing = true;
        }
    }

    public DiagramDocument CreateDocument()
    {
        EndEdit(returnToSelect: false);
        return CaptureSnapshot();
    }

    private DiagramDocument CaptureSnapshot() =>
        new()
        {
            Version = 1,
            Nodes = Nodes.Select(node => new DiagramNode
            {
                Id = node.Model.Id,
                Kind = node.Model.Kind,
                X = node.Model.X,
                Y = node.Model.Y,
                Width = node.Model.Width,
                Height = node.Model.Height,
                Text = node.Model.Text,
                FontSize = node.Model.FontSize,
                IsAutoWidth = node.Model.IsAutoWidth,
                Color = node.Model.Color
            }).ToList(),
            Edges = Edges.Select(edge => new DiagramEdge
            {
                Id = edge.Model.Id,
                FromNodeId = edge.Model.FromNodeId,
                ToNodeId = edge.Model.ToNodeId,
                Kind = edge.Model.Kind
            }).ToList()
        };

    private void PushUndoSnapshot(DiagramDocument beforeSnapshot)
    {
        if (_savedUndoDepth.HasValue && _savedUndoDepth.Value > _undoStack.Count)
        {
            _savedUndoDepth = null;
        }

        _undoStack.Add(beforeSnapshot);
        if (_undoStack.Count > MaxHistorySize)
        {
            _undoStack.RemoveAt(0);
            if (_savedUndoDepth.HasValue)
            {
                _savedUndoDepth = _savedUndoDepth.Value - 1;
                if (_savedUndoDepth.Value < 0)
                {
                    _savedUndoDepth = null;
                }
            }
        }

        _redoStack.Clear();
        NotifyHistoryChanged();
    }

    private void ClearHistory()
    {
        _undoStack.Clear();
        _redoStack.Clear();
        _savedUndoDepth = 0;
        NotifyHistoryChanged();
    }

    private void NotifyHistoryChanged()
    {
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(CanRedo));
        UndoCommand.NotifyCanExecuteChanged();
        RedoCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo()
    {
        EndEdit(returnToSelect: false);
        CancelActiveInteraction();

        if (_undoStack.Count == 0)
        {
            return;
        }

        _redoStack.Add(CaptureSnapshot());
        DiagramDocument previous = _undoStack[^1];
        _undoStack.RemoveAt(_undoStack.Count - 1);

        RestoreDocumentContent(previous);
        HasUnsavedChanges = _savedUndoDepth != _undoStack.Count;
        StatusNotification = "Undid";
        NotifyHistoryChanged();
    }

    [RelayCommand(CanExecute = nameof(CanRedo))]
    private void Redo()
    {
        EndEdit(returnToSelect: false);
        CancelActiveInteraction();

        if (_redoStack.Count == 0)
        {
            return;
        }

        _undoStack.Add(CaptureSnapshot());
        DiagramDocument next = _redoStack[^1];
        _redoStack.RemoveAt(_redoStack.Count - 1);

        RestoreDocumentContent(next);
        HasUnsavedChanges = _savedUndoDepth != _undoStack.Count;
        StatusNotification = "Redid";
        NotifyHistoryChanged();
    }

    public void LoadDocument(DiagramDocument document, string? filePath)
    {
        RestoreDocumentContent(document);
        CurrentFilePath = filePath;
        HasUnsavedChanges = false;
        ClearHistory();
    }

    private void RestoreDocumentContent(DiagramDocument document)
    {
        _suppressDirtyTracking = true;
        try
        {
            EndEdit(returnToSelect: false);
            CancelActiveInteraction();
            SelectedNode = null;
            SelectedEdge = null;

            foreach (EdgeViewModel edge in Edges)
            {
                edge.Detach();
            }

            Edges.Clear();

            foreach (NodeViewModel node in Nodes)
            {
                DetachNodeDirtyTracking(node);
            }

            _nodeDirtyHandlers.Clear();
            Nodes.Clear();

            var nodesById = new Dictionary<string, NodeViewModel>(StringComparer.Ordinal);
            if (document.Nodes is not null)
            {
                foreach (DiagramNode? rawNode in document.Nodes)
                {
                    if (rawNode is null)
                    {
                        continue;
                    }

                    string nodeId = string.IsNullOrWhiteSpace(rawNode.Id)
                        ? Guid.NewGuid().ToString("N")
                        : rawNode.Id;

                    if (nodesById.ContainsKey(nodeId))
                    {
                        continue;
                    }

                    (double defaultWidth, double defaultHeight) = GetDefaultNodeSize(rawNode.Kind);
                    var nodeModel = new DiagramNode
                    {
                        Id = nodeId,
                        Kind = rawNode.Kind,
                        X = Math.Max(0, rawNode.X),
                        Y = Math.Max(0, rawNode.Y),
                        Width = rawNode.Width > 0 ? rawNode.Width : defaultWidth,
                        Height = rawNode.Height > 0 ? rawNode.Height : defaultHeight,
                        Text = rawNode.Text ?? string.Empty,
                        FontSize = rawNode.FontSize > 0 ? rawNode.FontSize : DefaultFontSize,
                        IsAutoWidth = rawNode.Kind == NodeKind.Text && rawNode.IsAutoWidth,
                        Color = Enum.IsDefined(rawNode.Color) ? rawNode.Color : NodeColor.Default
                    };

                    var nodeVm = new NodeViewModel(nodeModel);
                    nodesById[nodeVm.Id] = nodeVm;
                    Nodes.Add(nodeVm);
                }
            }

            var seenEdges = new HashSet<(string FromId, string ToId)>();
            if (document.Edges is not null)
            {
                foreach (DiagramEdge? rawEdge in document.Edges)
                {
                    if (rawEdge is null ||
                        string.IsNullOrWhiteSpace(rawEdge.FromNodeId) ||
                        string.IsNullOrWhiteSpace(rawEdge.ToNodeId) ||
                        rawEdge.FromNodeId == rawEdge.ToNodeId)
                    {
                        continue;
                    }

                    if (!nodesById.TryGetValue(rawEdge.FromNodeId, out NodeViewModel? fromNode) ||
                        !nodesById.TryGetValue(rawEdge.ToNodeId, out NodeViewModel? toNode))
                    {
                        continue;
                    }

                    if (!seenEdges.Add((fromNode.Id, toNode.Id)))
                    {
                        continue;
                    }

                    var edgeModel = new DiagramEdge
                    {
                        Id = string.IsNullOrWhiteSpace(rawEdge.Id)
                            ? Guid.NewGuid().ToString("N")
                            : rawEdge.Id,
                        FromNodeId = fromNode.Id,
                        ToNodeId = toNode.Id,
                        Kind = Enum.IsDefined(rawEdge.Kind) ? rawEdge.Kind : EdgeKind.Arrow
                    };

                    Edges.Add(new EdgeViewModel(edgeModel, fromNode, toNode));
                }
            }
        }
        finally
        {
            _suppressDirtyTracking = false;
        }
    }

    public void NewDocument()
    {
        LoadDocument(new DiagramDocument(), null);
        StatusNotification = "New diagram";
    }

    public async Task SaveToFileAsync(string filePath)
    {
        DiagramDocument document = CreateDocument();
        await _jsonService.SaveAsync(filePath, document);

        CurrentFilePath = filePath;
        _savedUndoDepth = _undoStack.Count;
        HasUnsavedChanges = false;
        StatusNotification = $"Saved: {Path.GetFileName(filePath)}";
    }

    public async Task LoadFromFileAsync(string filePath)
    {
        DiagramDocument document = await _jsonService.LoadAsync(filePath);
        LoadDocument(document, filePath);
        StatusNotification = $"Loaded: {Path.GetFileName(filePath)}";
    }

    public void SetStatusNotification(string message) => StatusNotification = message;

    public (double X, double Y, double Width, double Height)? GetContentBounds(double padding = 24)
    {
        if (Nodes.Count == 0)
        {
            return null;
        }

        double minX = Nodes.Min(node => node.X);
        double minY = Nodes.Min(node => node.Y);
        double maxX = Nodes.Max(node => node.X + node.Width);
        double maxY = Nodes.Max(node => node.Y + node.Height);

        double x = Math.Max(0, minX - padding);
        double y = Math.Max(0, minY - padding);
        double width = (maxX + padding) - x;
        double height = (maxY + padding) - y;

        return (x, y, width, height);
    }

    [RelayCommand]
    private void SetMode(ToolMode mode)
    {
        CurrentMode = mode;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedNode))]
    private void IncreaseFontSize()
    {
        if (_selectedNodes.Count == 0)
        {
            return;
        }

        var updates = new List<(NodeViewModel Node, double NextSize)>();
        foreach (NodeViewModel node in _selectedNodes)
        {
            double? next = FontSizePresets.Cast<double?>().FirstOrDefault(size => size > node.FontSize + 0.1);
            if (next is not null)
            {
                updates.Add((node, next.Value));
            }
        }

        if (updates.Count == 0)
        {
            return;
        }

        PushUndoSnapshot(CaptureSnapshot());
        foreach ((NodeViewModel node, double nextSize) in updates)
        {
            node.FontSize = nextSize;
        }

        OnPropertyChanged(nameof(SelectedFontSizeLabel));
        OnPropertyChanged(nameof(UniformSelectedFontSize));
    }

    [RelayCommand(CanExecute = nameof(HasSelectedNode))]
    private void DecreaseFontSize()
    {
        if (_selectedNodes.Count == 0)
        {
            return;
        }

        var updates = new List<(NodeViewModel Node, double PrevSize)>();
        foreach (NodeViewModel node in _selectedNodes)
        {
            double? prev = FontSizePresets.Cast<double?>().LastOrDefault(size => size < node.FontSize - 0.1);
            if (prev is not null)
            {
                updates.Add((node, prev.Value));
            }
        }

        if (updates.Count == 0)
        {
            return;
        }

        PushUndoSnapshot(CaptureSnapshot());
        foreach ((NodeViewModel node, double prevSize) in updates)
        {
            node.FontSize = prevSize;
        }

        OnPropertyChanged(nameof(SelectedFontSizeLabel));
        OnPropertyChanged(nameof(UniformSelectedFontSize));
    }

    [RelayCommand(CanExecute = nameof(HasSelectedNode))]
    private void SetSelectedNodeFontSize(double fontSize)
    {
        if (_selectedNodes.Count == 0 || fontSize <= 0)
        {
            return;
        }

        if (!_selectedNodes.Any(node => Math.Abs(node.FontSize - fontSize) >= 0.1))
        {
            return;
        }

        PushUndoSnapshot(CaptureSnapshot());
        foreach (NodeViewModel node in _selectedNodes)
        {
            node.FontSize = fontSize;
        }

        OnPropertyChanged(nameof(SelectedFontSizeLabel));
        OnPropertyChanged(nameof(UniformSelectedFontSize));
    }

    [RelayCommand(CanExecute = nameof(HasSelectedNode))]
    private void SetSelectedNodeColor(NodeColor color)
    {
        if (_selectedNodes.Count == 0 || _selectedNodes.All(node => node.Color == color))
        {
            return;
        }

        PushUndoSnapshot(CaptureSnapshot());
        foreach (NodeViewModel node in _selectedNodes)
        {
            node.Color = color;
        }

        OnPropertyChanged(nameof(SelectedNodeColor));
        OnPropertyChanged(nameof(UniformSelectedNodeColor));
    }

    [RelayCommand(CanExecute = nameof(HasSelectedNode))]
    private void DuplicateSelected()
    {
        if (EditingNode is not null || _selectedNodes.Count == 0)
        {
            return;
        }

        PushUndoSnapshot(CaptureSnapshot());

        var copies = new List<NodeViewModel>(_selectedNodes.Count);
        var oldIdToCopy = new Dictionary<string, NodeViewModel>(StringComparer.Ordinal);

        foreach (NodeViewModel source in _selectedNodes)
        {
            var model = new DiagramNode
            {
                Kind = source.Kind,
                X = source.X + DuplicateOffset,
                Y = source.Y + DuplicateOffset,
                Width = source.Width,
                Height = source.Height,
                Text = source.Text,
                FontSize = source.FontSize,
                IsAutoWidth = source.IsAutoWidth,
                Color = source.Color
            };

            var copy = new NodeViewModel(model);
            Nodes.Add(copy);
            copies.Add(copy);
            oldIdToCopy[source.Id] = copy;
        }

        foreach (EdgeViewModel edge in Edges.ToList())
        {
            if (oldIdToCopy.TryGetValue(edge.FromNodeId, out NodeViewModel? newFrom) &&
                oldIdToCopy.TryGetValue(edge.ToNodeId, out NodeViewModel? newTo))
            {
                var edgeModel = new DiagramEdge
                {
                    FromNodeId = newFrom.Id,
                    ToNodeId = newTo.Id,
                    Kind = edge.Kind
                };
                Edges.Add(new EdgeViewModel(edgeModel, newFrom, newTo));
            }
        }

        CurrentMode = ToolMode.Select;
        ApplySelectedNodes(copies);
    }

    [RelayCommand(CanExecute = nameof(CanMatchSelectedWidths))]
    private void MatchSelectedWidths()
    {
        if (EditingNode is not null || _selectedNodes.Count < 2)
        {
            return;
        }

        double targetWidth = _selectedNodes.Max(node => node.Width);
        var updates = new List<(NodeViewModel Node, double Width)>();
        foreach (NodeViewModel node in _selectedNodes)
        {
            double newWidth = Math.Max(targetWidth, GetMinNodeSize(node.Kind).MinWidth);
            if (Math.Abs(newWidth - node.Width) > 0.1)
            {
                updates.Add((node, newWidth));
            }
        }

        if (updates.Count == 0)
        {
            return;
        }

        CancelActiveInteraction();
        PushUndoSnapshot(CaptureSnapshot());
        foreach ((NodeViewModel node, double newWidth) in updates)
        {
            if (node.Kind == NodeKind.Text)
            {
                node.IsAutoWidth = false;
            }

            node.Width = newWidth;
        }
    }

    [RelayCommand(CanExecute = nameof(CanMatchSelectedHeights))]
    private void MatchSelectedHeights()
    {
        if (EditingNode is not null)
        {
            return;
        }

        List<NodeViewModel> boxNodes = _selectedNodes.Where(node => node.Kind != NodeKind.Text).ToList();
        if (boxNodes.Count < 2)
        {
            return;
        }

        double targetHeight = boxNodes.Max(node => node.Height);
        var updates = new List<(NodeViewModel Node, double Height)>();
        foreach (NodeViewModel node in boxNodes)
        {
            double newHeight = Math.Max(targetHeight, GetMinNodeSize(node.Kind).MinHeight);
            if (Math.Abs(newHeight - node.Height) > 0.1)
            {
                updates.Add((node, newHeight));
            }
        }

        if (updates.Count == 0)
        {
            return;
        }

        CancelActiveInteraction();
        PushUndoSnapshot(CaptureSnapshot());
        foreach ((NodeViewModel node, double newHeight) in updates)
        {
            node.Height = newHeight;
        }
    }

    [RelayCommand(CanExecute = nameof(CanMatchSelectedSize))]
    private void MatchSelectedSize()
    {
        if (EditingNode is not null || _selectedNodes.Count < 2)
        {
            return;
        }

        double targetWidth = _selectedNodes.Max(node => node.Width);
        var widthUpdates = new List<(NodeViewModel Node, double Width)>();
        foreach (NodeViewModel node in _selectedNodes)
        {
            double newWidth = Math.Max(targetWidth, GetMinNodeSize(node.Kind).MinWidth);
            if (Math.Abs(newWidth - node.Width) > 0.1)
            {
                widthUpdates.Add((node, newWidth));
            }
        }

        List<NodeViewModel> boxNodes = _selectedNodes.Where(node => node.Kind != NodeKind.Text).ToList();
        var heightUpdates = new List<(NodeViewModel Node, double Height)>();
        if (boxNodes.Count >= 2)
        {
            double targetHeight = boxNodes.Max(node => node.Height);
            foreach (NodeViewModel node in boxNodes)
            {
                double newHeight = Math.Max(targetHeight, GetMinNodeSize(node.Kind).MinHeight);
                if (Math.Abs(newHeight - node.Height) > 0.1)
                {
                    heightUpdates.Add((node, newHeight));
                }
            }
        }

        if (widthUpdates.Count == 0 && heightUpdates.Count == 0)
        {
            return;
        }

        CancelActiveInteraction();
        PushUndoSnapshot(CaptureSnapshot());
        foreach ((NodeViewModel node, double newWidth) in widthUpdates)
        {
            if (node.Kind == NodeKind.Text)
            {
                node.IsAutoWidth = false;
            }

            node.Width = newWidth;
        }

        foreach ((NodeViewModel node, double newHeight) in heightUpdates)
        {
            node.Height = newHeight;
        }
    }

    [RelayCommand(CanExecute = nameof(CanDistributeSelected))]
    private void DistributeSelectedHorizontally()
    {
        if (EditingNode is not null || _selectedNodes.Count < 3)
        {
            return;
        }

        List<NodeViewModel> sorted = _selectedNodes
            .OrderBy(node => node.X)
            .ThenBy(node => node.Y)
            .ToList();

        double leftEdge = sorted[0].X;
        double rightEdge = sorted[^1].X + sorted[^1].Width;
        double totalWidth = sorted.Sum(node => node.Width);
        double gap = ((rightEdge - leftEdge) - totalWidth) / (sorted.Count - 1);

        double cursor = sorted[0].X + sorted[0].Width + gap;
        var updates = new List<(NodeViewModel Node, double TargetX)>();
        for (int i = 1; i < sorted.Count - 1; i++)
        {
            NodeViewModel node = sorted[i];
            double targetX = Math.Max(0, Math.Round(cursor));
            if (Math.Abs(targetX - node.X) > 0.1)
            {
                updates.Add((node, targetX));
            }

            cursor += node.Width + gap;
        }

        if (updates.Count == 0)
        {
            return;
        }

        CancelActiveInteraction();
        PushUndoSnapshot(CaptureSnapshot());
        foreach ((NodeViewModel node, double targetX) in updates)
        {
            node.X = targetX;
        }
    }

    [RelayCommand(CanExecute = nameof(CanDistributeSelected))]
    private void DistributeSelectedVertically()
    {
        if (EditingNode is not null || _selectedNodes.Count < 3)
        {
            return;
        }

        List<NodeViewModel> sorted = _selectedNodes
            .OrderBy(node => node.Y)
            .ThenBy(node => node.X)
            .ToList();

        double topEdge = sorted[0].Y;
        double bottomEdge = sorted[^1].Y + sorted[^1].Height;
        double totalHeight = sorted.Sum(node => node.Height);
        double gap = ((bottomEdge - topEdge) - totalHeight) / (sorted.Count - 1);

        double cursor = sorted[0].Y + sorted[0].Height + gap;
        var updates = new List<(NodeViewModel Node, double TargetY)>();
        for (int i = 1; i < sorted.Count - 1; i++)
        {
            NodeViewModel node = sorted[i];
            double targetY = Math.Max(0, Math.Round(cursor));
            if (Math.Abs(targetY - node.Y) > 0.1)
            {
                updates.Add((node, targetY));
            }

            cursor += node.Height + gap;
        }

        if (updates.Count == 0)
        {
            return;
        }

        CancelActiveInteraction();
        PushUndoSnapshot(CaptureSnapshot());
        foreach ((NodeViewModel node, double targetY) in updates)
        {
            node.Y = targetY;
        }
    }

    [RelayCommand(CanExecute = nameof(CanAlignSelected))]
    private void AlignSelected(NodeAlignment alignment)
    {
        if (EditingNode is not null || _selectedNodes.Count < 2)
        {
            return;
        }

        var updates = new List<(NodeViewModel Node, double Value, bool IsX)>();
        switch (alignment)
        {
            case NodeAlignment.Left:
                double minX = _selectedNodes.Min(node => node.X);
                foreach (NodeViewModel node in _selectedNodes)
                {
                    if (Math.Abs(minX - node.X) > 0.1)
                    {
                        updates.Add((node, minX, true));
                    }
                }
                break;
            case NodeAlignment.Center:
                double centerX = (_selectedNodes.Min(node => node.X) + _selectedNodes.Max(node => node.X + node.Width)) / 2;
                foreach (NodeViewModel node in _selectedNodes)
                {
                    double targetX = Math.Max(0, Math.Round(centerX - (node.Width / 2)));
                    if (Math.Abs(targetX - node.X) > 0.1)
                    {
                        updates.Add((node, targetX, true));
                    }
                }
                break;
            case NodeAlignment.Right:
                double maxRight = _selectedNodes.Max(node => node.X + node.Width);
                foreach (NodeViewModel node in _selectedNodes)
                {
                    double targetX = Math.Max(0, maxRight - node.Width);
                    if (Math.Abs(targetX - node.X) > 0.1)
                    {
                        updates.Add((node, targetX, true));
                    }
                }
                break;
            case NodeAlignment.Top:
                double minY = _selectedNodes.Min(node => node.Y);
                foreach (NodeViewModel node in _selectedNodes)
                {
                    if (Math.Abs(minY - node.Y) > 0.1)
                    {
                        updates.Add((node, minY, false));
                    }
                }
                break;
            case NodeAlignment.Middle:
                double centerY = (_selectedNodes.Min(node => node.Y) + _selectedNodes.Max(node => node.Y + node.Height)) / 2;
                foreach (NodeViewModel node in _selectedNodes)
                {
                    double targetY = Math.Max(0, Math.Round(centerY - (node.Height / 2)));
                    if (Math.Abs(targetY - node.Y) > 0.1)
                    {
                        updates.Add((node, targetY, false));
                    }
                }
                break;
            case NodeAlignment.Bottom:
                double maxBottom = _selectedNodes.Max(node => node.Y + node.Height);
                foreach (NodeViewModel node in _selectedNodes)
                {
                    double targetY = Math.Max(0, maxBottom - node.Height);
                    if (Math.Abs(targetY - node.Y) > 0.1)
                    {
                        updates.Add((node, targetY, false));
                    }
                }
                break;
        }

        if (updates.Count == 0)
        {
            return;
        }

        CancelActiveInteraction();
        PushUndoSnapshot(CaptureSnapshot());
        foreach ((NodeViewModel node, double value, bool isX) in updates)
        {
            if (isX)
            {
                node.X = value;
            }
            else
            {
                node.Y = value;
            }
        }
    }

    public void StartConnectionFromNode(NodeViewModel node, double pointerX, double pointerY, EdgeKind kind = EdgeKind.Arrow)
    {
        EndEdit(returnToSelect: false);
        CurrentMode = kind == EdgeKind.Line ? ToolMode.Line : ToolMode.Arrow;
        _returnToSelectOnArrowCancel = true;
        _arrowSourceNode = node;
        _arrowDraggedAway = true;
        SelectedNode = node;
        IsCreatingArrow = true;
        UpdateDraftArrow(pointerX, pointerY);
    }

    public void ConvertNodeKind(NodeViewModel node, NodeKind targetKind)
    {
        if (node.Kind == targetKind || node.Kind == NodeKind.Text || targetKind == NodeKind.Text)
        {
            return;
        }

        EndEdit(returnToSelect: false);
        CancelActiveInteraction();
        PushUndoSnapshot(CaptureSnapshot());

        (double minWidth, double minHeight) = GetMinNodeSize(targetKind);
        node.IsAutoWidth = false;
        node.Width = Math.Max(node.Width, minWidth);
        node.Height = Math.Max(node.Height, minHeight);
        node.Kind = targetKind;
        SelectedNode = node;
    }

    public void ResetTextAutoWidth(NodeViewModel node)
    {
        if (node.Kind != NodeKind.Text || node.IsAutoWidth)
        {
            return;
        }

        EndEdit(returnToSelect: false);
        CancelActiveInteraction();
        PushUndoSnapshot(CaptureSnapshot());
        node.IsAutoWidth = true;
        SelectedNode = node;
    }

    public void SetEdgeKind(EdgeViewModel edge, EdgeKind kind)
    {
        if (edge.Kind == kind)
        {
            return;
        }

        EndEdit(returnToSelect: false);
        CancelActiveInteraction();
        PushUndoSnapshot(CaptureSnapshot());
        edge.Kind = kind;
        HasUnsavedChanges = true;
        StatusNotification = null;
        SelectedEdge = edge;
    }

    public bool CanReverseEdge(EdgeViewModel edge) =>
        edge.Kind == EdgeKind.Arrow &&
        !Edges.Any(other => other != edge && other.FromNodeId == edge.ToNodeId && other.ToNodeId == edge.FromNodeId);

    public void ReverseEdge(EdgeViewModel edge)
    {
        if (!CanReverseEdge(edge))
        {
            return;
        }

        EndEdit(returnToSelect: false);
        CancelActiveInteraction();

        int index = Edges.IndexOf(edge);
        if (index < 0)
        {
            return;
        }

        PushUndoSnapshot(CaptureSnapshot());

        var model = new DiagramEdge
        {
            Id = edge.Id,
            FromNodeId = edge.ToNodeId,
            ToNodeId = edge.FromNodeId,
            Kind = edge.Kind
        };

        var reversed = new EdgeViewModel(model, edge.ToNode, edge.FromNode);
        if (SelectedEdge == edge)
        {
            SelectedEdge = null;
        }

        edge.Detach();
        Edges.RemoveAt(index);
        Edges.Insert(index, reversed);
        SelectedEdge = reversed;
    }

    public void SelectNode(NodeViewModel node)
    {
        EndEdit(returnToSelect: false);
        CancelActiveInteraction();
        SelectedNode = node;
    }

    public bool CanBringToFront(NodeViewModel node)
    {
        int index = Nodes.IndexOf(node);
        if (index < 0)
        {
            return false;
        }

        bool isGroup = node.Kind == NodeKind.Group;
        for (int i = index + 1; i < Nodes.Count; i++)
        {
            if ((Nodes[i].Kind == NodeKind.Group) == isGroup)
            {
                return true;
            }
        }

        return false;
    }

    public bool CanSendToBack(NodeViewModel node)
    {
        int index = Nodes.IndexOf(node);
        if (index <= 0)
        {
            return false;
        }

        bool isGroup = node.Kind == NodeKind.Group;
        for (int i = 0; i < index; i++)
        {
            if ((Nodes[i].Kind == NodeKind.Group) == isGroup)
            {
                return true;
            }
        }

        return false;
    }

    public void BringNodeToFront(NodeViewModel node)
    {
        if (!CanBringToFront(node))
        {
            return;
        }

        EndEdit(returnToSelect: false);
        CancelActiveInteraction();

        int index = Nodes.IndexOf(node);
        PushUndoSnapshot(CaptureSnapshot());
        Nodes.Move(index, Nodes.Count - 1);
        SelectedNode = node;
    }

    public void SendNodeToBack(NodeViewModel node)
    {
        if (!CanSendToBack(node))
        {
            return;
        }

        EndEdit(returnToSelect: false);
        CancelActiveInteraction();

        int index = Nodes.IndexOf(node);
        PushUndoSnapshot(CaptureSnapshot());
        Nodes.Move(index, 0);
        SelectedNode = node;
    }

    public int GetConnectedEdgeCount(NodeViewModel node) =>
        Edges.Count(edge => edge.FromNode == node || edge.ToNode == node);

    public int GetConnectedEdgeCount(IReadOnlyList<NodeViewModel> nodes)
    {
        HashSet<NodeViewModel> set = [.. nodes];
        return Edges.Count(edge => set.Contains(edge.FromNode) || set.Contains(edge.ToNode));
    }

    public void DisconnectNodeEdges(NodeViewModel node) =>
        DisconnectNodesEdges([node]);

    public void DisconnectNodesEdges(IReadOnlyList<NodeViewModel> nodes)
    {
        HashSet<NodeViewModel> set = [.. nodes];
        List<EdgeViewModel> connected = Edges
            .Where(edge => set.Contains(edge.FromNode) || set.Contains(edge.ToNode))
            .ToList();

        if (connected.Count == 0)
        {
            return;
        }

        EndEdit(returnToSelect: false);
        CancelActiveInteraction();
        PushUndoSnapshot(CaptureSnapshot());

        foreach (EdgeViewModel edge in connected)
        {
            if (SelectedEdge == edge)
            {
                SelectedEdge = null;
            }

            edge.Detach();
            Edges.Remove(edge);
        }

        ApplySelectedNodes(nodes);
    }

    public void PrepareCanvasContextMenu()
    {
        EndEdit();
        CancelActiveInteraction();
    }

    public void AddNodeAt(NodeKind kind, double canvasX, double canvasY)
    {
        EndEdit(returnToSelect: false);
        CancelActiveInteraction();
        StatusNotification = null;

        if (kind == NodeKind.Text)
        {
            DiagramDocument beforeCreate = CaptureSnapshot();
            var model = new DiagramNode
            {
                Kind = NodeKind.Text,
                X = Math.Max(0, canvasX),
                Y = Math.Max(0, canvasY - (DefaultTextHeight / 2)),
                Width = 60,
                Height = DefaultTextHeight,
                Text = string.Empty,
                FontSize = DefaultFontSize,
                IsAutoWidth = true
            };

            var nodeVm = new NodeViewModel(model);
            Nodes.Add(nodeVm);
            BeginEdit(nodeVm, beforeSnapshot: beforeCreate, isNewNode: true);
            return;
        }

        (double width, double height) = GetDefaultNodeSize(kind);
        double x = Math.Max(0, canvasX - (width / 2));
        double y = Math.Max(0, canvasY - (height / 2));

        PushUndoSnapshot(CaptureSnapshot());
        var shapeModel = new DiagramNode
        {
            Kind = kind,
            X = x,
            Y = y,
            Width = width,
            Height = height,
            Text = string.Empty
        };

        var shapeVm = new NodeViewModel(shapeModel);
        Nodes.Add(shapeVm);
        SelectedNode = shapeVm;
        CurrentMode = ToolMode.Select;
    }

    [RelayCommand]
    private void DeleteSelected()
    {
        if (EditingNode is not null)
        {
            return;
        }

        if (SelectedEdge is not null)
        {
            PushUndoSnapshot(CaptureSnapshot());
            EdgeViewModel edgeToRemove = SelectedEdge;
            SelectedEdge = null;
            edgeToRemove.Detach();
            Edges.Remove(edgeToRemove);
            return;
        }

        if (_selectedNodes.Count > 0)
        {
            PushUndoSnapshot(CaptureSnapshot());
            HashSet<NodeViewModel> targets = [.. _selectedNodes];
            List<EdgeViewModel> connectedEdges = Edges
                .Where(edge => targets.Contains(edge.FromNode) || targets.Contains(edge.ToNode))
                .ToList();

            foreach (EdgeViewModel edge in connectedEdges)
            {
                if (SelectedEdge == edge)
                {
                    SelectedEdge = null;
                }

                edge.Detach();
                Edges.Remove(edge);
            }

            ApplySelectedNodes([]);
            foreach (NodeViewModel target in targets)
            {
                Nodes.Remove(target);
            }
        }
    }

    public void BeginEdit(NodeViewModel node, DiagramDocument? beforeSnapshot = null, bool isNewNode = false)
    {
        _draggingNodes = null;
        _dragBeforeSnapshot = null;
        _pendingSingleSelectOnClick = null;
        ApplySelectedNodes([node], node);
        _editBeforeSnapshot = beforeSnapshot ?? CaptureSnapshot();
        _editInitialText = node.Text;
        _editIsNewNode = isNewNode;
        EditingNode = node;
        StatusNotification = null;
    }

    public void BeginEditSelectedNode()
    {
        if (EditingNode is null && _selectedNodes.Count == 1 && SelectedNode is not null)
        {
            BeginEdit(SelectedNode);
        }
    }

    public void EndEdit(bool returnToSelect = true)
    {
        if (EditingNode is null)
        {
            return;
        }

        NodeViewModel editing = EditingNode;
        DiagramDocument? beforeSnapshot = _editBeforeSnapshot;
        string? initialText = _editInitialText;
        bool isNewNode = _editIsNewNode;

        _editBeforeSnapshot = null;
        _editInitialText = null;
        _editIsNewNode = false;
        EditingNode = null;

        if (isNewNode && editing.Kind == NodeKind.Text && string.IsNullOrWhiteSpace(editing.Text))
        {
            bool previousSuppress = _suppressDirtyTracking;
            _suppressDirtyTracking = true;
            try
            {
                if (SelectedNode == editing)
                {
                    SelectedNode = null;
                }

                Nodes.Remove(editing);
                HasUnsavedChanges = _savedUndoDepth != _undoStack.Count;
            }
            finally
            {
                _suppressDirtyTracking = previousSuppress;
            }

            if (returnToSelect && CurrentMode == ToolMode.Text)
            {
                CurrentMode = ToolMode.Select;
            }

            return;
        }

        if (beforeSnapshot is not null &&
            (isNewNode || !string.Equals(editing.Text, initialText, StringComparison.Ordinal)))
        {
            PushUndoSnapshot(beforeSnapshot);
        }

        if (returnToSelect && CurrentMode == ToolMode.Text)
        {
            CurrentMode = ToolMode.Select;
        }
    }

    public void HandleEscape()
    {
        if (EditingNode is not null)
        {
            EndEdit();
            return;
        }

        if (IsCreatingShape || IsCreatingArrow || IsMarqueeSelecting || _draggingNodes is not null || _resizingNode is not null)
        {
            CancelActiveInteraction();
            return;
        }

        if (CurrentMode != ToolMode.Select)
        {
            CurrentMode = ToolMode.Select;
            return;
        }

        ClearSelection();
    }

    public void HandleEdgePointerPressed(EdgeViewModel edge)
    {
        EndEdit();

        if (CurrentMode == ToolMode.Select)
        {
            SelectedEdge = edge;
        }
    }

    public void SelectNodeForContextMenu(NodeViewModel node)
    {
        EndEdit();
        CancelActiveInteraction();
        if (!_selectedNodes.Contains(node))
        {
            ApplySelectedNodes([node], node);
        }
    }

    public void SelectEdgeForContextMenu(EdgeViewModel edge)
    {
        EndEdit();
        CancelActiveInteraction();
        SelectedEdge = edge;
    }

    public void HandleCanvasPointerPressed(double x, double y, bool isShiftDown = false)
    {
        if (EditingNode is not null)
        {
            EndEdit();
            ClearSelection();
            return;
        }

        StatusNotification = null;

        if (IsConnectionMode(CurrentMode))
        {
            CancelActiveInteraction();
            return;
        }

        if (IsShapeCreationMode(CurrentMode))
        {
            _creatingShapeKind = ToNodeKind(CurrentMode);
            _createStartX = x;
            _createStartY = y;
            DraftX = x;
            DraftY = y;
            DraftWidth = 0;
            DraftHeight = 0;
            IsCreatingShape = true;
            return;
        }

        if (CurrentMode == ToolMode.Text)
        {
            DiagramDocument beforeCreate = CaptureSnapshot();
            var model = new DiagramNode
            {
                Kind = NodeKind.Text,
                X = Math.Max(0, x),
                Y = Math.Max(0, y - (DefaultTextHeight / 2)),
                Width = 60,
                Height = DefaultTextHeight,
                Text = string.Empty,
                FontSize = DefaultFontSize,
                IsAutoWidth = true
            };

            var nodeVm = new NodeViewModel(model);
            Nodes.Add(nodeVm);
            BeginEdit(nodeVm, beforeSnapshot: beforeCreate, isNewNode: true);
            return;
        }

        if (CurrentMode == ToolMode.Select)
        {
            _marqueeStartX = Math.Max(0, x);
            _marqueeStartY = Math.Max(0, y);
            _marqueeAdditive = isShiftDown;
            _marqueeInitialSelection = isShiftDown ? _selectedNodes.ToList() : [];
            if (!isShiftDown)
            {
                ClearSelection();
            }

            MarqueeX = _marqueeStartX;
            MarqueeY = _marqueeStartY;
            MarqueeWidth = 0;
            MarqueeHeight = 0;
            IsMarqueeSelecting = true;
        }
    }

    public void HandleNodePointerPressed(NodeViewModel node, double canvasX, double canvasY, bool isShiftDown = false)
    {
        if (EditingNode == node)
        {
            return;
        }

        EndEdit();
        StatusNotification = null;

        if (IsConnectionMode(CurrentMode))
        {
            if (_arrowSourceNode is not null && _arrowSourceNode != node)
            {
                CreateEdge(_arrowSourceNode, node, ToEdgeKind(CurrentMode));
                CancelActiveInteraction();
                CurrentMode = ToolMode.Select;
                return;
            }

            _arrowSourceNode = node;
            _arrowDraggedAway = false;
            ApplySelectedNodes([node], node);
            IsCreatingArrow = true;
            UpdateDraftArrow(canvasX, canvasY);
            return;
        }

        if (IsShapeCreationMode(CurrentMode))
        {
            HandleCanvasPointerPressed(canvasX, canvasY);
            return;
        }

        if (CurrentMode == ToolMode.Text)
        {
            if (node.Kind == NodeKind.Group)
            {
                HandleCanvasPointerPressed(canvasX, canvasY);
                return;
            }

            BeginEdit(node);
            return;
        }

        if (CurrentMode == ToolMode.Select)
        {
            if (isShiftDown)
            {
                ToggleNodeSelection(node);
                return;
            }

            if (_selectedNodes.Contains(node) && _selectedNodes.Count > 1)
            {
                _pendingSingleSelectOnClick = node;
            }
            else
            {
                _pendingSingleSelectOnClick = null;
                ApplySelectedNodes([node], node);
            }

            _dragBeforeSnapshot = CaptureSnapshot();
            _draggingNodes = _selectedNodes.Select(n => (n, n.X, n.Y)).ToList();
            _dragStartPointerX = canvasX;
            _dragStartPointerY = canvasY;
            _dragMinStartX = _draggingNodes.Min(item => item.StartX);
            _dragMinStartY = _draggingNodes.Min(item => item.StartY);
        }
    }

    public void HandleNodeDoubleTapped(NodeViewModel node)
    {
        CancelActiveInteraction();
        BeginEdit(node);
    }

    public void HandleResizeHandlePointerPressed(ResizeHandle handle, double canvasX, double canvasY)
    {
        if (CurrentMode != ToolMode.Select || _selectedNodes.Count != 1 || SelectedNode is null || EditingNode is not null)
        {
            return;
        }

        StatusNotification = null;
        _draggingNodes = null;
        _dragBeforeSnapshot = null;
        _pendingSingleSelectOnClick = null;

        _resizeBeforeSnapshot = CaptureSnapshot();
        _resizingNode = SelectedNode;
        _activeResizeHandle = handle;
        _resizeStartPointerX = canvasX;
        _resizeStartPointerY = canvasY;
        _resizeStartX = SelectedNode.X;
        _resizeStartY = SelectedNode.Y;
        _resizeStartWidth = SelectedNode.Width;
        _resizeStartHeight = SelectedNode.Height;
        _resizeStartIsAutoWidth = SelectedNode.IsAutoWidth;
    }

    public void HandlePointerMoved(double canvasX, double canvasY)
    {
        if (_resizingNode is not null)
        {
            if (_resizingNode.Kind == NodeKind.Text)
            {
                _resizingNode.IsAutoWidth = false;
            }

            double dx = canvasX - _resizeStartPointerX;
            double dy = canvasY - _resizeStartPointerY;
            (double minWidth, double minHeight) = GetMinNodeSize(_resizingNode.Kind);

            if (_activeResizeHandle is ResizeHandle.TopLeft or ResizeHandle.BottomLeft or ResizeHandle.Left)
            {
                double right = _resizeStartX + _resizeStartWidth;
                double newX = Math.Clamp(_resizeStartX + dx, 0, Math.Max(0, right - minWidth));
                _resizingNode.X = newX;
                _resizingNode.Width = Math.Max(minWidth, right - newX);
            }
            else if (_activeResizeHandle is ResizeHandle.TopRight or ResizeHandle.BottomRight or ResizeHandle.Right)
            {
                _resizingNode.Width = Math.Max(minWidth, _resizeStartWidth + dx);
            }

            if (_resizingNode.Kind != NodeKind.Text)
            {
                if (_activeResizeHandle is ResizeHandle.TopLeft or ResizeHandle.TopRight)
                {
                    double bottom = _resizeStartY + _resizeStartHeight;
                    double newY = Math.Clamp(_resizeStartY + dy, 0, Math.Max(0, bottom - minHeight));
                    _resizingNode.Y = newY;
                    _resizingNode.Height = Math.Max(minHeight, bottom - newY);
                }
                else if (_activeResizeHandle is ResizeHandle.BottomLeft or ResizeHandle.BottomRight)
                {
                    _resizingNode.Height = Math.Max(minHeight, _resizeStartHeight + dy);
                }
            }

            return;
        }

        if (IsCreatingArrow && _arrowSourceNode is not null)
        {
            bool insideSource =
                canvasX >= _arrowSourceNode.X &&
                canvasX <= _arrowSourceNode.X + _arrowSourceNode.Width &&
                canvasY >= _arrowSourceNode.Y &&
                canvasY <= _arrowSourceNode.Y + _arrowSourceNode.Height;

            if (!insideSource)
            {
                _arrowDraggedAway = true;
            }

            UpdateDraftArrow(canvasX, canvasY);
            return;
        }

        if (IsCreatingShape)
        {
            double clampedX = Math.Max(0, canvasX);
            double clampedY = Math.Max(0, canvasY);
            double startX = Math.Max(0, _createStartX);
            double startY = Math.Max(0, _createStartY);

            DraftX = Math.Min(startX, clampedX);
            DraftY = Math.Min(startY, clampedY);
            DraftWidth = Math.Abs(clampedX - startX);
            DraftHeight = Math.Abs(clampedY - startY);
            return;
        }

        if (IsMarqueeSelecting)
        {
            double clampedX = Math.Max(0, canvasX);
            double clampedY = Math.Max(0, canvasY);
            MarqueeX = Math.Min(_marqueeStartX, clampedX);
            MarqueeY = Math.Min(_marqueeStartY, clampedY);
            MarqueeWidth = Math.Abs(clampedX - _marqueeStartX);
            MarqueeHeight = Math.Abs(clampedY - _marqueeStartY);

            if (MarqueeWidth >= 4 || MarqueeHeight >= 4)
            {
                var matched = new List<NodeViewModel>();
                if (_marqueeAdditive)
                {
                    matched.AddRange(_marqueeInitialSelection);
                }

                double marqueeRight = MarqueeX + MarqueeWidth;
                double marqueeBottom = MarqueeY + MarqueeHeight;

                foreach (NodeViewModel node in Nodes)
                {
                    double nodeRight = node.X + node.Width;
                    double nodeBottom = node.Y + node.Height;
                    bool isMatch = node.Kind == NodeKind.Group
                        ? node.X >= MarqueeX && node.Y >= MarqueeY && nodeRight <= marqueeRight && nodeBottom <= marqueeBottom
                        : node.X < marqueeRight && nodeRight > MarqueeX && node.Y < marqueeBottom && nodeBottom > MarqueeY;

                    if (isMatch)
                    {
                        matched.Add(node);
                    }
                }

                ApplySelectedNodes(matched);
            }
            else
            {
                ApplySelectedNodes(_marqueeAdditive ? _marqueeInitialSelection : []);
            }

            return;
        }

        if (_draggingNodes is not null)
        {
            double dx = Math.Max(-_dragMinStartX, canvasX - _dragStartPointerX);
            double dy = Math.Max(-_dragMinStartY, canvasY - _dragStartPointerY);
            foreach ((NodeViewModel node, double startX, double startY) in _draggingNodes)
            {
                node.X = startX + dx;
                node.Y = startY + dy;
            }
        }
    }

    public void HandlePointerReleased(double canvasX, double canvasY)
    {
        if (IsMarqueeSelecting)
        {
            IsMarqueeSelecting = false;
            MarqueeWidth = 0;
            MarqueeHeight = 0;
            _marqueeInitialSelection.Clear();
            return;
        }

        if (_resizingNode is not null)
        {
            bool changed =
                Math.Abs(_resizingNode.X - _resizeStartX) > 0.1 ||
                Math.Abs(_resizingNode.Y - _resizeStartY) > 0.1 ||
                Math.Abs(_resizingNode.Width - _resizeStartWidth) > 0.1 ||
                (_resizingNode.Kind != NodeKind.Text && Math.Abs(_resizingNode.Height - _resizeStartHeight) > 0.1);

            if (changed && _resizeBeforeSnapshot is not null)
            {
                PushUndoSnapshot(_resizeBeforeSnapshot);
            }

            _resizingNode = null;
            _resizeBeforeSnapshot = null;
            return;
        }

        if (IsCreatingArrow && _arrowSourceNode is not null)
        {
            NodeViewModel? target = FindNodeAt(canvasX, canvasY);
            if (target is not null && target != _arrowSourceNode)
            {
                CreateEdge(_arrowSourceNode, target, ToEdgeKind(CurrentMode));
                CancelActiveInteraction();
                CurrentMode = ToolMode.Select;
                return;
            }

            if (target == _arrowSourceNode && !_arrowDraggedAway)
            {
                // クリック操作（Node A → Node B）を受け付けるため待機状態を維持する
                return;
            }

            CancelActiveInteraction();
            return;
        }

        if (IsCreatingShape)
        {
            double clampedX = Math.Max(0, canvasX);
            double clampedY = Math.Max(0, canvasY);
            double startX = Math.Max(0, _createStartX);
            double startY = Math.Max(0, _createStartY);

            double x = Math.Min(startX, clampedX);
            double y = Math.Min(startY, clampedY);
            double width = Math.Abs(clampedX - startX);
            double height = Math.Abs(clampedY - startY);

            (double defaultWidth, double defaultHeight) = GetDefaultNodeSize(_creatingShapeKind);
            (double minWidth, double minHeight) = GetMinNodeSize(_creatingShapeKind);

            if (width < MinDragThreshold && height < MinDragThreshold)
            {
                width = defaultWidth;
                height = defaultHeight;
                x = Math.Max(0, startX - (defaultWidth / 2));
                y = Math.Max(0, startY - (defaultHeight / 2));
            }
            else
            {
                width = Math.Max(minWidth, width);
                height = Math.Max(minHeight, height);
            }

            IsCreatingShape = false;
            DraftWidth = 0;
            DraftHeight = 0;

            var model = new DiagramNode
            {
                Kind = _creatingShapeKind,
                X = x,
                Y = y,
                Width = width,
                Height = height,
                Text = string.Empty
            };

            PushUndoSnapshot(CaptureSnapshot());
            var nodeVm = new NodeViewModel(model);
            Nodes.Add(nodeVm);
            SelectedNode = nodeVm;
            CurrentMode = ToolMode.Select;
            return;
        }

        if (_draggingNodes is not null)
        {
            bool moved = _draggingNodes.Any(item =>
                Math.Abs(item.Node.X - item.StartX) > 0.1 ||
                Math.Abs(item.Node.Y - item.StartY) > 0.1);

            if (moved && _dragBeforeSnapshot is not null)
            {
                PushUndoSnapshot(_dragBeforeSnapshot);
            }
            else if (!moved && _pendingSingleSelectOnClick is not null)
            {
                ApplySelectedNodes([_pendingSingleSelectOnClick], _pendingSingleSelectOnClick);
            }

            _draggingNodes = null;
            _dragBeforeSnapshot = null;
            _pendingSingleSelectOnClick = null;
        }
    }

    public void CancelActiveInteraction()
    {
        if (IsMarqueeSelecting)
        {
            ApplySelectedNodes(_marqueeInitialSelection);
            IsMarqueeSelecting = false;
            MarqueeWidth = 0;
            MarqueeHeight = 0;
            _marqueeInitialSelection.Clear();
        }

        if (_resizingNode is not null)
        {
            _resizingNode.X = _resizeStartX;
            _resizingNode.Y = _resizeStartY;
            _resizingNode.Width = _resizeStartWidth;
            _resizingNode.IsAutoWidth = _resizeStartIsAutoWidth;
            if (_resizingNode.Kind != NodeKind.Text)
            {
                _resizingNode.Height = _resizeStartHeight;
            }

            _resizingNode = null;
            _resizeBeforeSnapshot = null;
        }

        if (_draggingNodes is not null)
        {
            foreach ((NodeViewModel node, double startX, double startY) in _draggingNodes)
            {
                node.X = startX;
                node.Y = startY;
            }

            _draggingNodes = null;
            _dragBeforeSnapshot = null;
            _pendingSingleSelectOnClick = null;
        }

        IsCreatingShape = false;
        DraftWidth = 0;
        DraftHeight = 0;

        bool shouldReturnToSelect = _returnToSelectOnArrowCancel;
        _returnToSelectOnArrowCancel = false;
        _arrowSourceNode = null;
        _arrowDraggedAway = false;
        IsCreatingArrow = false;

        if (shouldReturnToSelect && IsConnectionMode(CurrentMode))
        {
            CurrentMode = ToolMode.Select;
        }
    }

    private void UpdateDraftArrow(double canvasX, double canvasY)
    {
        if (_arrowSourceNode is null)
        {
            return;
        }

        double targetX = Math.Max(0, canvasX);
        double targetY = Math.Max(0, canvasY);
        (double startX, double startY) = EdgeViewModel.ComputeRectBoundaryPoint(
            _arrowSourceNode.X,
            _arrowSourceNode.Y,
            _arrowSourceNode.Width,
            _arrowSourceNode.Height,
            targetX,
            targetY);

        DraftArrowX1 = startX;
        DraftArrowY1 = startY;
        DraftArrowX2 = targetX;
        DraftArrowY2 = targetY;
    }

    private NodeViewModel? FindNodeAt(double canvasX, double canvasY)
    {
        for (int i = Nodes.Count - 1; i >= 0; i--)
        {
            NodeViewModel node = Nodes[i];
            if (node.Kind != NodeKind.Group &&
                canvasX >= node.X &&
                canvasX <= node.X + node.Width &&
                canvasY >= node.Y &&
                canvasY <= node.Y + node.Height)
            {
                return node;
            }
        }

        for (int i = Nodes.Count - 1; i >= 0; i--)
        {
            NodeViewModel node = Nodes[i];
            if (node.Kind == NodeKind.Group &&
                canvasX >= node.X &&
                canvasX <= node.X + node.Width &&
                canvasY >= node.Y &&
                canvasY <= node.Y + node.Height)
            {
                return node;
            }
        }

        return null;
    }

    private static (double Width, double Height) GetDefaultNodeSize(NodeKind kind) =>
        kind switch
        {
            NodeKind.Database => (DefaultDatabaseWidth, DefaultDatabaseHeight),
            NodeKind.Group => (DefaultGroupWidth, DefaultGroupHeight),
            NodeKind.Text => (DefaultTextWidth, DefaultTextHeight),
            _ => (DefaultRectWidth, DefaultRectHeight)
        };

    private static (double MinWidth, double MinHeight) GetMinNodeSize(NodeKind kind) =>
        kind switch
        {
            NodeKind.Database => (MinDatabaseWidth, MinDatabaseHeight),
            NodeKind.Group => (MinGroupWidth, MinGroupHeight),
            NodeKind.Text => (MinTextWidth, DefaultTextHeight),
            _ => (MinRectWidth, MinRectHeight)
        };

    private static bool IsConnectionMode(ToolMode mode) =>
        mode is ToolMode.Arrow or ToolMode.Line;

    private static EdgeKind ToEdgeKind(ToolMode mode) =>
        mode == ToolMode.Line ? EdgeKind.Line : EdgeKind.Arrow;

    private static bool IsShapeCreationMode(ToolMode mode) =>
        mode is ToolMode.Rect or ToolMode.Database or ToolMode.Group;

    private static NodeKind ToNodeKind(ToolMode mode) =>
        mode switch
        {
            ToolMode.Database => NodeKind.Database,
            ToolMode.Group => NodeKind.Group,
            _ => NodeKind.Rect
        };

    private void CreateEdge(NodeViewModel fromNode, NodeViewModel toNode, EdgeKind kind = EdgeKind.Arrow)
    {
        EdgeViewModel? existing = Edges.FirstOrDefault(
            edge => edge.FromNodeId == fromNode.Id && edge.ToNodeId == toNode.Id);

        if (existing is not null)
        {
            if (existing.Kind != kind)
            {
                PushUndoSnapshot(CaptureSnapshot());
                existing.Kind = kind;
                HasUnsavedChanges = true;
                StatusNotification = null;
            }

            SelectedEdge = existing;
            return;
        }

        if (kind == EdgeKind.Line)
        {
            EdgeViewModel? reverseLine = Edges.FirstOrDefault(
                edge => edge.FromNodeId == toNode.Id &&
                        edge.ToNodeId == fromNode.Id &&
                        edge.Kind == EdgeKind.Line);

            if (reverseLine is not null)
            {
                SelectedEdge = reverseLine;
                return;
            }
        }

        var model = new DiagramEdge
        {
            FromNodeId = fromNode.Id,
            ToNodeId = toNode.Id,
            Kind = kind
        };

        PushUndoSnapshot(CaptureSnapshot());
        var edgeVm = new EdgeViewModel(model, fromNode, toNode);
        Edges.Add(edgeVm);
        SelectedEdge = edgeVm;
    }
}
