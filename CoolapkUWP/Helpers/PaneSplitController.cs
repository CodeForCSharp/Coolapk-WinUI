using CommunityToolkit.WinUI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;

namespace CoolapkUWP.Helpers
{
    /// <summary>
    /// 双栏工作区布局控制器：管理侧栏展开/收起、分隔条拖拽调宽以及宽度自适应重算。
    /// </summary>
    internal sealed class PaneSplitController
    {
        private const double DetailMinWidth = 420;
        private const double PrimaryMinWidth = 360;
        private const double SplitterWidth = 8;
        /// <summary>侧栏占工作区的比例。窗口缩放时按这个比例重算，不把多出来的宽度全部给左边。</summary>
        private const double DefaultDetailRatio = 0.6;

        private readonly Grid _workspace;
        private readonly Grid _splitter;
        private readonly ColumnDefinition _splitterColumn;
        private readonly ColumnDefinition _detailColumn;
        private readonly Border _detailPane;
        private readonly DispatcherQueue _dispatcherQueue;
        private readonly Action<InputCursor> _setCursor;
        private readonly Action _onStateApplied;

        private bool _isDraggingSplitter;
        private double _detailRatio = DefaultDetailRatio;
        private bool _isAttached;

        public PaneSplitController(
            Grid workspace,
            Grid splitter,
            ColumnDefinition splitterColumn,
            ColumnDefinition detailColumn,
            Border detailPane,
            DispatcherQueue dispatcherQueue,
            Action<InputCursor> setCursor,
            Action onStateApplied)
        {
            _workspace = workspace ?? throw new ArgumentNullException(nameof(workspace));
            _splitter = splitter ?? throw new ArgumentNullException(nameof(splitter));
            _splitterColumn = splitterColumn ?? throw new ArgumentNullException(nameof(splitterColumn));
            _detailColumn = detailColumn ?? throw new ArgumentNullException(nameof(detailColumn));
            _detailPane = detailPane ?? throw new ArgumentNullException(nameof(detailPane));
            _dispatcherQueue = dispatcherQueue ?? throw new ArgumentNullException(nameof(dispatcherQueue));
            _setCursor = setCursor ?? throw new ArgumentNullException(nameof(setCursor));
            _onStateApplied = onStateApplied;
        }

        public void Attach(Frame detailFrame)
        {
            PaneNavigation.Attach(detailFrame);
            if (_isAttached) { return; }

            PaneNavigation.StateChanged += OnPaneStateChanged;
            _splitter.PointerPressed += Splitter_PointerPressed;
            _workspace.SizeChanged += Workspace_SizeChanged;
            _isAttached = true;
        }

        public void Detach()
        {
            if (!_isAttached) { return; }

            PaneNavigation.StateChanged -= OnPaneStateChanged;
            _splitter.PointerPressed -= Splitter_PointerPressed;
            _workspace.SizeChanged -= Workspace_SizeChanged;
            DetachDragEvents();
            _isAttached = false;
        }

        public void EnsureStartupSplitPane()
        {
            // 窗口够宽时启动即双栏，右边先放占位页。
            if (!PaneNavigation.IsDetailOpen && _workspace.ActualWidth >= PaneNavigation.DetailThreshold)
            {
                PaneNavigation.ShowPlaceholder();
                PaneNavigation.SetOpen(true);
            }
        }

        public Frame ResolveFrame(NavigationTarget target, Type pageType, Frame primaryFrame, Frame detailFrame)
        {
            if (PaneNavigation.ShouldOpenInDetail(target, pageType))
            {
                if (!PaneNavigation.IsDetailOpen)
                {
                    PaneNavigation.SetOpen(true);
                }
                return detailFrame;
            }
            return primaryFrame;
        }

        public void ApplyPaneState()
        {
            bool open = PaneNavigation.IsDetailOpen && _workspace.ActualWidth >= PaneNavigation.DetailThreshold;
            _splitter.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            _detailPane.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            _splitterColumn.Width = open ? new GridLength(SplitterWidth) : new GridLength(0);
            _detailColumn.MinWidth = open ? DetailMinWidth : 0;
            _detailColumn.Width = open ? new GridLength(WidthForRatio(_detailRatio)) : new GridLength(0);
            _onStateApplied?.Invoke();
        }

        private void OnPaneStateChanged()
        {
            if (!_dispatcherQueue.HasThreadAccess)
            {
                _ = _dispatcherQueue.EnqueueAsync(ApplyPaneState);
                return;
            }
            ApplyPaneState();
        }

        /// <summary>按比例算侧栏宽度，同时给主栏留出最小宽度。</summary>
        private double WidthForRatio(double ratio)
        {
            double available = Math.Max(0, _workspace.ActualWidth - SplitterWidth);
            double max = Math.Max(DetailMinWidth, available - PrimaryMinWidth);
            return Math.Clamp(available * ratio, Math.Min(DetailMinWidth, available), max);
        }

        private void Workspace_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (PaneNavigation.IsDetailOpen && !_isDraggingSplitter)
            {
                ApplyPaneState();
            }
        }

        private void Splitter_PointerPressed(object sender, PointerRoutedEventArgs e)
        {
            _isDraggingSplitter = true;
            _splitter.CapturePointer(e.Pointer);
            _setCursor(InputSystemCursor.Create(InputSystemCursorShape.SizeWestEast));
            DetachDragEvents();
            _workspace.PointerMoved += Splitter_PointerMoved;
            _workspace.PointerReleased += Splitter_PointerReleased;
            _workspace.PointerCanceled += Splitter_PointerReleased;
        }

        private void Splitter_PointerMoved(object sender, PointerRoutedEventArgs e)
        {
            if (!_isDraggingSplitter) { return; }
            double available = _workspace.ActualWidth - SplitterWidth;
            double x = e.GetCurrentPoint(_workspace).Position.X;
            double width = Math.Clamp(available - x, DetailMinWidth, Math.Max(DetailMinWidth, available - PrimaryMinWidth));
            if (available > 0) { _detailRatio = width / available; }
            _detailColumn.Width = new GridLength(width);
        }

        private void Splitter_PointerReleased(object sender, PointerRoutedEventArgs e)
        {
            if (!_isDraggingSplitter) { return; }
            _isDraggingSplitter = false;
            _splitter.ReleasePointerCapture(e.Pointer);
            _setCursor(null);
            DetachDragEvents();
        }

        private void DetachDragEvents()
        {
            _workspace.PointerMoved -= Splitter_PointerMoved;
            _workspace.PointerReleased -= Splitter_PointerReleased;
            _workspace.PointerCanceled -= Splitter_PointerReleased;
        }
    }
}
