using CommunityToolkit.WinUI;
using System;
using System.Collections;
using System.Collections.Specialized;
using System.Linq;
using System.Numerics;
using Windows.Foundation;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using CoolapkUWP.Helpers;
using CoolapkUWP.Services;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation.Collections;

// The Templated Control item template is documented at https://go.microsoft.com/fwlink/?LinkId=234235

namespace CoolapkUWP.Controls
{
    public sealed partial class PivotHeader : ListBox
    {
        private ScrollViewer _scrollViewer;
        private long _pivotItemsSourceToken;
        private INotifyCollectionChanged _pivotItemsCollection;
        private bool _isSyncingSelection;

        #region Const Values

        private static readonly Vector2 c_frame1point1 = new Vector2(0.9f, 0.1f);
        private static readonly Vector2 c_frame1point2 = new Vector2(0.7f, 0.4f);
        private static readonly Vector2 c_frame2point1 = new Vector2(0.1f, 0.9f);
        private static readonly Vector2 c_frame2point2 = new Vector2(0.2f, 1f);

        #endregion Const Values

        public static readonly DependencyProperty PivotProperty =
            DependencyProperty.Register(
                nameof(Pivot),
                typeof(Pivot),
                typeof(PivotHeader),
                new PropertyMetadata(null, OnPivotPropertyChanged));

        public Pivot Pivot
        {
            get => (Pivot)GetValue(PivotProperty);
            set => SetValue(PivotProperty, value);
        }

        private static void OnPivotPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue != e.OldValue)
            {
                PivotHeader header = (PivotHeader)d;
                header.DetachPivot(e.OldValue as Pivot);
                header.SetPivot();
            }
        }

        public PivotHeader()
        {
            DefaultStyleKey = typeof(PivotHeader);
            SelectionChanged += ShyHeader_SelectionChanged;
            Loaded += PivotHeader_Loaded;
            SizeChanged += PivotHeader_SizeChanged;
        }

        protected override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _scrollViewer = GetTemplateChild("ScrollViewer") as ScrollViewer;
            ScrollSelectedIntoView();
        }

        protected override void OnPointerWheelChanged(PointerRoutedEventArgs e)
        {
            if (_scrollViewer != null && _scrollViewer.ScrollableWidth > 0)
            {
                PointerPointProperties props = e.GetCurrentPoint(this).Properties;
                if (!props.IsHorizontalMouseWheel && props.MouseWheelDelta != 0)
                {
                    // 纵向滚轮直接映射为横向滚动，方便桌面端鼠标浏览长标签栏。
                    double target = Math.Clamp(
                        _scrollViewer.HorizontalOffset - props.MouseWheelDelta,
                        0,
                        _scrollViewer.ScrollableWidth);
                    if (Math.Abs(target - _scrollViewer.HorizontalOffset) > 0.5)
                    {
                        _scrollViewer.ChangeView(target, null, null, false);
                        e.Handled = true;
                        return;
                    }
                }
            }

            base.OnPointerWheelChanged(e);
        }

        private void PivotHeader_Loaded(object sender, RoutedEventArgs e)
        {
            if (Pivot == null && Name == "ScrollablePivotHeader")
            {
                Pivot = this.FindAscendant<Pivot>();
            }
            if (Pivot != null)
            {
                SyncPivotHeaders();
            }
            ScrollSelectedIntoView();
        }

        private void PivotHeader_SizeChanged(object sender, SizeChangedEventArgs e)
            => ScrollSelectedIntoView();

        private void DetachPivot(Pivot oldPivot)
        {
            if (oldPivot == null) { return; }

            if (_pivotItemsSourceToken != 0)
            {
                oldPivot.UnregisterPropertyChangedCallback(ItemsControl.ItemsSourceProperty, _pivotItemsSourceToken);
                _pivotItemsSourceToken = 0;
            }
            if (_pivotItemsCollection != null)
            {
                _pivotItemsCollection.CollectionChanged -= PivotItemsSource_CollectionChanged;
                _pivotItemsCollection = null;
            }
            oldPivot.Items.VectorChanged -= Pivot_ItemsVectorChanged;
            oldPivot.SelectionChanged -= Pivot_SelectionChanged;
            oldPivot.Loaded -= Pivot_Loaded;
        }

        private void SetPivot()
        {
            if (Pivot == null) { return; }

            _pivotItemsSourceToken = Pivot.RegisterPropertyChangedCallback(ItemsControl.ItemsSourceProperty, OnPivotItemsSourceChanged);
            Pivot.Items.VectorChanged += Pivot_ItemsVectorChanged;
            Pivot.SelectionChanged += Pivot_SelectionChanged;
            Pivot.Loaded += Pivot_Loaded;
            UpdatePivotItemsCollection();
            SyncPivotHeaders();
        }

        private void UpdatePivotItemsCollection()
        {
            if (_pivotItemsCollection != null)
            {
                _pivotItemsCollection.CollectionChanged -= PivotItemsSource_CollectionChanged;
                _pivotItemsCollection = null;
            }

            if (Pivot?.ItemsSource is INotifyCollectionChanged notify)
            {
                _pivotItemsCollection = notify;
                _pivotItemsCollection.CollectionChanged += PivotItemsSource_CollectionChanged;
            }
        }

        private void Pivot_Loaded(object sender, RoutedEventArgs e) => SyncPivotHeaders();

        private void OnPivotItemsSourceChanged(DependencyObject sender, DependencyProperty dp)
        {
            UpdatePivotItemsCollection();
            SyncPivotHeaders();
        }

        private void PivotItemsSource_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e) => SyncPivotHeaders();

        private void Pivot_ItemsVectorChanged(IObservableVector<object> sender, IVectorChangedEventArgs @event) => SyncPivotHeaders();

        private void SyncPivotHeaders()
        {
            if (Pivot == null) { return; }

            if (Pivot.HeaderTemplate != null && ItemTemplate != Pivot.HeaderTemplate)
            {
                ItemTemplate = Pivot.HeaderTemplate;
            }

            // WinUI 3 在 ItemsSource 属性变更回调触发时 Pivot.Items 可能尚未同步完成，优先直接枚举 ItemsSource。
            object[] rawItems = Pivot.ItemsSource is IEnumerable source
                ? source.Cast<object>().ToArray()
                : Pivot.Items.ToArray();
            if (rawItems.Length == 0 && Pivot.Items.Count > 0)
            {
                rawItems = Pivot.Items.ToArray();
            }

            object[] headers = rawItems
                .Select(item => item is PivotItem pi ? (pi.Header ?? string.Empty) : (item ?? string.Empty))
                .ToArray();

            if (ItemsSource is object[] existing && existing.SequenceEqual(headers))
            {
                if (Pivot.SelectedIndex >= 0 && Pivot.SelectedIndex < headers.Length && SelectedIndex != Pivot.SelectedIndex)
                {
                    _isSyncingSelection = true;
                    try { SelectedIndex = Pivot.SelectedIndex; }
                    finally { _isSyncingSelection = false; }
                    ScrollSelectedIntoView();
                }
                return;
            }

            _isSyncingSelection = true;
            try
            {
                ItemsSource = headers;
                int targetIndex = Pivot.SelectedIndex;
                if (targetIndex >= 0 && targetIndex < headers.Length)
                {
                    SelectedIndex = targetIndex;
                }
            }
            finally
            {
                _isSyncingSelection = false;
            }

            ScrollSelectedIntoView();
        }

        private void Pivot_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Pivot == null || _isSyncingSelection) { return; }

            if (Items.Count == 0 && (Pivot.ItemsSource != null || Pivot.Items.Count > 0))
            {
                SyncPivotHeaders();
            }

            int index = Pivot.SelectedIndex;
            if (index >= 0 && index < Items.Count && SelectedIndex != index)
            {
                _isSyncingSelection = true;
                try
                {
                    SelectedIndex = index;
                }
                finally
                {
                    _isSyncingSelection = false;
                }
            }
        }

        private void ScrollSelectedIntoView()
        {
            object selected = SelectedItem;
            if (selected == null || _scrollViewer == null) { return; }

            if (ContainerFromItem(selected) is FrameworkElement container)
            {
                BringContainerIntoView(container);
            }
            else
            {
                _ = DispatcherQueue?.TryEnqueue(() =>
                {
                    if (SelectedItem is object current && ContainerFromItem(current) is FrameworkElement realized)
                    {
                        BringContainerIntoView(realized);
                    }
                    else if (SelectedItem != null)
                    {
                        ScrollIntoView(SelectedItem);
                    }
                });
            }
        }

        private static void BringContainerIntoView(FrameworkElement container)
            => container.StartBringIntoView(new BringIntoViewOptions
            {
                AnimationDesired = true,
                HorizontalAlignmentRatio = 0.5
            });

        private void ShyHeader_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SelectionMode != SelectionMode.Single)
            {
                return;
            }

            if (Pivot != null && !_isSyncingSelection && SelectedIndex >= 0 && SelectedIndex < Pivot.Items.Count && Pivot.SelectedIndex != SelectedIndex)
            {
                _isSyncingSelection = true;
                try
                {
                    Pivot.SelectedIndex = SelectedIndex;
                }
                finally
                {
                    _isSyncingSelection = false;
                }
            }

            ScrollSelectedIntoView();

            // 产品页的下划线是固定短线。这条缩放动画会把线留在隔壁标签上，清掉偏移后不再播。
            if (Style != null)
            {
                ResetIndicator(GetIndicator(e.RemovedItems.FirstOrDefault()));
                ResetIndicator(GetIndicator(e.AddedItems.FirstOrDefault()));
                return;
            }

            Rectangle oldIndicator = GetIndicator(e.RemovedItems.FirstOrDefault());
            if (oldIndicator == null)
            {
                return;
            }

            Rectangle newIndicator = GetIndicator(e.AddedItems.FirstOrDefault());
            if (newIndicator == null)
            {
                return;
            }

            try { TryStartAnimationWithScale(newIndicator, oldIndicator); }
            catch (Exception ex) { AppServices.CreateLogger(nameof(PivotHeader)).LogDebug(ex, ex.ExceptionToMessage()); }
        }

        private static void ResetIndicator(Rectangle indicator)
        {
            if (indicator == null) { return; }
            Visual visual = ElementCompositionPreview.GetElementVisual(indicator);
            visual.Offset = Vector3.Zero;
            visual.Scale = Vector3.One;
            visual.CenterPoint = Vector3.Zero;
        }

        private Rectangle GetIndicator(object item)
        {
            if (item == null)
            {
                return null;
            }

            DependencyObject container = ContainerFromItem(item);
            return container == null || VisualTreeHelper.GetChildrenCount(container) == 0
                ? null
                : !(VisualTreeHelper.GetChild(container, 0) is Grid grid) ? null : grid.FindName("Indicator") as Rectangle;
        }

        private void TryStartAnimationWithScale(FrameworkElement newIndicator, FrameworkElement oldIndicator)
        {
            Compositor compositor = Microsoft.UI.Xaml.Media.CompositionTarget.GetCompositorForCurrentThread();

            Visual old_target = ElementCompositionPreview.GetElementVisual(oldIndicator);
            Visual new_target = ElementCompositionPreview.GetElementVisual(newIndicator);

            old_target.Offset = Vector3.Zero;
            old_target.CenterPoint = Vector3.Zero;
            old_target.Scale = Vector3.One;

            Vector2 oldSize = new Vector2((float)oldIndicator.ActualWidth, (float)oldIndicator.ActualHeight);
            Vector2 newSize = new Vector2((float)newIndicator.ActualWidth, (float)newIndicator.ActualHeight);
            if (oldSize.X <= 0 || oldSize.Y <= 0 || newSize.X <= 0 || newSize.Y <= 0)
            {
                return;
            }

            Vector2 oldScale = oldSize / newSize;
            if (oldScale.Y < 0)
            {
                return;
            }

            Vector2 oldOffset = newIndicator.TransformToVisual(oldIndicator).TransformPoint(new Point(0, 0)).ToVector2();

            float startx = 0, endx = 0, starty = 0, endy = 0;

            if (oldOffset.X > 0)
            {
                endx = newSize.X;
            }
            else
            {
                startx = newSize.X;
                oldOffset.X = oldOffset.X + newSize.X - oldSize.X;
            }

            if (oldOffset.Y > 0)
            {
                endy = newSize.Y;
            }
            else
            {
                starty = newSize.Y;
                oldOffset.Y = oldOffset.Y + newSize.Y - oldSize.Y;
            }

            TimeSpan duration = TimeSpan.FromSeconds(0.6d);

            CubicBezierEasingFunction standard = compositor.CreateCubicBezierEasingFunction(new Vector2(0.8f, 0.0f), new Vector2(0.2f, 1.0f));

            StepEasingFunction singleStep = compositor.CreateStepEasingFunction();
            singleStep.IsFinalStepSingleFrame = true;

            Vector3KeyFrameAnimation centerAnimation = compositor.CreateVector3KeyFrameAnimation();
            centerAnimation.InsertExpressionKeyFrame(0f, "Vector3(startx,starty,0f)", singleStep);
            centerAnimation.InsertExpressionKeyFrame(0.333f, "Vector3(endx,endy,0f)", singleStep);
            centerAnimation.SetScalarParameter("startx", startx);
            centerAnimation.SetScalarParameter("starty", starty);
            centerAnimation.SetScalarParameter("endx", endx);
            centerAnimation.SetScalarParameter("endy", endy);
            centerAnimation.Duration = duration;

            Vector2KeyFrameAnimation offsetAnimation = compositor.CreateVector2KeyFrameAnimation();
            offsetAnimation.InsertExpressionKeyFrame(0f, "-oldOffset", singleStep);
            offsetAnimation.InsertExpressionKeyFrame(0.333f, "This.StartingValue", singleStep);
            offsetAnimation.SetVector2Parameter("oldOffset", oldOffset);
            offsetAnimation.Duration = duration;

            Vector2KeyFrameAnimation scaleAnimation = compositor.CreateVector2KeyFrameAnimation();
            scaleAnimation.InsertExpressionKeyFrame(0f, "oldScale", standard);
            scaleAnimation.InsertExpressionKeyFrame(0.333f, "(target.Size + abs(oldOffset)) / target.Size",
                compositor.CreateCubicBezierEasingFunction(c_frame1point1, c_frame1point2));
            scaleAnimation.InsertExpressionKeyFrame(1f, "this.StartingValue",
                compositor.CreateCubicBezierEasingFunction(c_frame2point1, c_frame2point2));
            scaleAnimation.SetVector2Parameter("oldScale", oldScale);
            scaleAnimation.SetVector2Parameter("oldOffset", oldOffset);
            scaleAnimation.SetReferenceParameter("target", new_target);
            scaleAnimation.SetReferenceParameter("old", old_target);
            scaleAnimation.Duration = duration;

            new_target.StartAnimation("CenterPoint", centerAnimation);
            new_target.StartAnimation("Offset.XY", offsetAnimation);
            new_target.StartAnimation("Scale.XY", scaleAnimation);
        }
    }
}
