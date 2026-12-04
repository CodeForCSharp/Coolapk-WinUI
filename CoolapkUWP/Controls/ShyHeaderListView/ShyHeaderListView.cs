using CoolapkUWP.Common;
using CoolapkUWP.Helpers;
using CoolapkUWP.Helpers.Converters;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels;
using CoolapkUWP.ViewModels.DataSource;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;

// The Templated Control item template is documented at https://go.microsoft.com/fwlink/?LinkId=234235

namespace CoolapkUWP.Controls
{
    [TemplatePart(Name = "TopHeader", Type = typeof(Grid))]
    [TemplatePart(Name = "ListViewHeader", Type = typeof(Grid))]
    [TemplatePart(Name = "PivotHeader", Type = typeof(PivotHeader))]
    [TemplatePart(Name = "ScrollViewer", Type = typeof(ScrollViewer))]
    public sealed partial class ShyHeaderListView : ListView, IShyHeader
    {
        private Grid _topHeader;
        private Grid _listViewHeader;
        private PivotHeader _pivotHeader;
        private ScrollViewer _scrollViewer;
        private EntityItemSource _watchedSource;
        private bool _isUpdatingHeaderSelection;

        private double _topheight;
        private CompositionPropertySet _propSet;
        private ScrollProgressProvider _progressProvider;
        private string _currentVisualState = string.Empty;
        private readonly bool HasGetElementVisual =
            AppServices.Settings.Get<bool>(SettingKeys.IsUseCompositor);

        public static readonly DependencyProperty TopHeaderProperty =
            DependencyProperty.Register(
                nameof(TopHeader),
                typeof(object),
                typeof(ShyHeaderListView),
                null);

        public static readonly DependencyProperty LeftHeaderProperty =
            DependencyProperty.Register(
                nameof(LeftHeader),
                typeof(object),
                typeof(ShyHeaderListView),
                null);

        public static readonly DependencyProperty RightHeaderProperty =
            DependencyProperty.Register(
                nameof(RightHeader),
                typeof(object),
                typeof(ShyHeaderListView),
                null);

        public static readonly DependencyProperty HeaderMarginProperty =
            DependencyProperty.Register(
                nameof(HeaderMargin),
                typeof(double),
                typeof(ShyHeaderListView),
                new PropertyMetadata(0d));

        public static readonly DependencyProperty StickyHeaderHeightProperty =
            DependencyProperty.Register(
                nameof(StickyHeaderHeight),
                typeof(double),
                typeof(ShyHeaderListView),
                new PropertyMetadata(0d));

        public static readonly DependencyProperty HeaderHeightProperty =
            DependencyProperty.Register(
                nameof(HeaderHeight),
                typeof(double),
                typeof(ShyHeaderListView),
                new PropertyMetadata(double.NaN));

        public static readonly DependencyProperty HeaderVisibilityProperty =
            DependencyProperty.Register(
                nameof(HeaderVisibility),
                typeof(Visibility),
                typeof(ShyHeaderListView),
                new PropertyMetadata(Visibility.Visible));

        public static readonly DependencyProperty HeaderRowHeightProperty =
            DependencyProperty.Register(
                nameof(HeaderRowHeight),
                typeof(GridLength),
                typeof(ShyHeaderListView),
                new PropertyMetadata(GridLength.Auto));

        public static readonly DependencyProperty HeaderBackgroundProperty =
            DependencyProperty.Register(
                nameof(HeaderBackground),
                typeof(Brush),
                typeof(ShyHeaderListView),
                null);

        public static readonly DependencyProperty FlatTabsProperty =
            DependencyProperty.Register(
                nameof(FlatTabs),
                typeof(bool),
                typeof(ShyHeaderListView),
                new PropertyMetadata(false, OnFlatTabsPropertyChanged));

        public static readonly DependencyProperty TopHeaderBackgroundProperty =
            DependencyProperty.Register(
                nameof(TopHeaderBackground),
                typeof(Brush),
                typeof(ShyHeaderListView),
                null);

        public static readonly DependencyProperty ShyHeaderItemSourceProperty =
            DependencyProperty.Register(
                nameof(ShyHeaderItemSource),
                typeof(IList<FeedTabItem>),
                typeof(ShyHeaderListView),
                new PropertyMetadata(null, OnShyHeaderItemSourcePropertyChanged));

        public static readonly DependencyProperty ShyHeaderSelectedIndexProperty =
            DependencyProperty.Register(
                nameof(ShyHeaderSelectedIndex),
                typeof(int),
                typeof(ShyHeaderListView),
                new PropertyMetadata(-1, OnShyHeaderSelectedIndexPropertyChanged));

        public static readonly DependencyProperty ShyHeaderSelectedItemProperty =
            DependencyProperty.Register(
                nameof(ShyHeaderSelectedItem),
                typeof(object),
                typeof(ShyHeaderListView),
                null);

        public event SelectionChangedEventHandler ShyHeaderSelectionChanged;

        public object TopHeader
        {
            get => GetValue(TopHeaderProperty);
            set => SetValue(TopHeaderProperty, value);
        }

        public object LeftHeader
        {
            get => GetValue(LeftHeaderProperty);
            set => SetValue(LeftHeaderProperty, value);
        }

        public object RightHeader
        {
            get => GetValue(RightHeaderProperty);
            set => SetValue(RightHeaderProperty, value);
        }

        public double HeaderMargin
        {
            get => (double)GetValue(HeaderMarginProperty);
            set => SetValue(HeaderMarginProperty, value);
        }

        public double StickyHeaderHeight
        {
            get => (double)GetValue(StickyHeaderHeightProperty);
            set => SetValue(StickyHeaderHeightProperty, value);
        }

        public double HeaderHeight
        {
            get => (double)GetValue(HeaderHeightProperty);
            set => SetValue(HeaderHeightProperty, value);
        }

        public Visibility HeaderVisibility
        {
            get => (Visibility)GetValue(HeaderVisibilityProperty);
            set => SetValue(HeaderVisibilityProperty, value);
        }

        public GridLength HeaderRowHeight
        {
            get => (GridLength)GetValue(HeaderRowHeightProperty);
            set => SetValue(HeaderRowHeightProperty, value);
        }

        public Brush HeaderBackground
        {
            get => (Brush)GetValue(HeaderBackgroundProperty);
            set => SetValue(HeaderBackgroundProperty, value);
        }

        /// <summary>产品页用的平铺标签：白底、通栏、绿色短下划线。其他页面保持原来的胶囊标签。</summary>
        public bool FlatTabs
        {
            get => (bool)GetValue(FlatTabsProperty);
            set => SetValue(FlatTabsProperty, value);
        }

        public Brush TopHeaderBackground
        {
            get => (Brush)GetValue(TopHeaderBackgroundProperty);
            set => SetValue(TopHeaderBackgroundProperty, value);
        }

        public IList<FeedTabItem> ShyHeaderItemSource
        {
            get => (IList<FeedTabItem>)GetValue(ShyHeaderItemSourceProperty);
            set => SetValue(ShyHeaderItemSourceProperty, value);
        }

        public int ShyHeaderSelectedIndex
        {
            get => (int)GetValue(ShyHeaderSelectedIndexProperty);
            set => SetValue(ShyHeaderSelectedIndexProperty, value);
        }

        public object ShyHeaderSelectedItem
        {
            get => GetValue(ShyHeaderSelectedItemProperty);
            set => SetValue(ShyHeaderSelectedItemProperty, value);
        }

        /// <summary>
        /// 当前标签已经加载完，而且一条内容都没有。
        /// </summary>
        public Visibility ShowEmpty
        {
            get => (Visibility)GetValue(ShowEmptyProperty);
            private set => SetValue(ShowEmptyProperty, value);
        }

        public static readonly DependencyProperty ShowEmptyProperty =
            DependencyProperty.Register(
                nameof(ShowEmpty),
                typeof(Visibility),
                typeof(ShyHeaderListView),
                new PropertyMetadata(Visibility.Collapsed));

        private static void OnShyHeaderItemSourcePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue != e.OldValue)
            {
                (d as ShyHeaderListView).UpdateShyHeaderItem(e.NewValue as IList<FeedTabItem>);
            }
        }

        private static void OnShyHeaderSelectedIndexPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue != e.OldValue)
            {
                (d as ShyHeaderListView).UpdateShyHeaderSelectedIndex(e.NewValue as int?);
            }
        }

        private static void OnFlatTabsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (e.NewValue != e.OldValue)
            {
                (d as ShyHeaderListView).ApplyFlatTabs();
            }
        }

        public ShyHeaderListView()
        {
            DefaultStyleKey = typeof(ShyHeaderListView);
            if (HasGetElementVisual)
            {
                _progressProvider = new ScrollProgressProvider();
                _progressProvider.ProgressChanged += ProgressProvider_ProgressChanged;
            }
        }

        protected override void OnApplyTemplate()
        {
            _currentVisualState = string.Empty;

            if (_topHeader != null)
            {
                _topHeader.SizeChanged -= TopHeader_SizeChanged;
            }
            if (_pivotHeader != null)
            {
                _pivotHeader.SelectionChanged -= PivotHeader_SelectionChanged;
            }
            if (_listViewHeader != null)
            {
                _listViewHeader.Loaded -= ListViewHeader_Loaded;
                _listViewHeader.Unloaded -= ListViewHeader_Unloaded;
            }
            if (_scrollViewer != null)
            {
                _scrollViewer.ViewChanged -= ScrollViewer_ViewChanged;
            }

            _topHeader = (Grid)GetTemplateChild("TopHeader");
            _listViewHeader = (Grid)GetTemplateChild("ListViewHeader");
            _pivotHeader = (PivotHeader)GetTemplateChild("PivotHeader");
            _scrollViewer = (ScrollViewer)GetTemplateChild("ScrollViewer");

            if (_topHeader != null)
            {
                _topHeader.SizeChanged += TopHeader_SizeChanged;
            }
            if (_pivotHeader != null)
            {
                _pivotHeader.SelectionChanged += PivotHeader_SelectionChanged;
                ApplyFlatTabs();
                if (ShyHeaderItemSource != null)
                {
                    UpdateShyHeaderItem();
                }
            }
            if (_scrollViewer != null)
            {
                _scrollViewer.ViewChanged += ScrollViewer_ViewChanged;
                if (_progressProvider != null)
                {
                    _progressProvider.ScrollViewer = _scrollViewer;
                }
                else
                {
                    RegisterScrollViewer();
                }
            }
            if (_listViewHeader != null)
            {
                _listViewHeader.Loaded += ListViewHeader_Loaded;
                _listViewHeader.Unloaded += ListViewHeader_Unloaded;
            }
            base.OnApplyTemplate();
        }

        private void RegisterScrollViewer()
        {
            TranslateTransform transform = new TranslateTransform();
            BindingOperations.SetBinding(transform, TranslateTransform.YProperty, new Binding
            {
                Source = _scrollViewer,
                Mode = BindingMode.OneWay,
                Converter = new VerticalOffsetConverter(this),
                Path = new PropertyPath(nameof(_scrollViewer.VerticalOffset))
            });
            _listViewHeader.RenderTransform = transform;
        }

        private void ProgressProvider_ProgressChanged(object sender, double args)
        {
            GoToState(args == 1 || _progressProvider.Threshold == 0 ? "OnThreshold" : "BeforeThreshold");
        }

        private void UpdateVisualState(double offset)
        {
            GoToState(offset >= _topheight || _topheight == 0 ? "OnThreshold" : "BeforeThreshold");
        }

        private void GoToState(string stateName)
        {
            if (stateName != _currentVisualState)
            {
                _currentVisualState = stateName;
                _ = VisualStateManager.GoToState(this, stateName, true);
            }
        }

        private void PivotHeader_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingHeaderSelection || sender is not ListBox list || ShyHeaderItemSource == null || list.SelectedIndex < 0)
            {
                return;
            }

            ShyHeaderSelectedIndex = list.SelectedIndex;
            IList<object> AddedItems = (from item in ShyHeaderItemSource
                                        where item != null && e.AddedItems.Contains(item.Header)
                                        select (object)item).ToList();
            IList<object> RemovedItems = (from item in ShyHeaderItemSource
                                          where item != null && e.RemovedItems.Contains(item.Header)
                                          select (object)item).ToList();
            ShyHeaderSelectionChanged?.Invoke(this, new SelectionChangedEventArgs(RemovedItems, AddedItems));
        }

        private void ApplyFlatTabs()
        {
            if (_pivotHeader != null)
            {
                // 主题字典里的样式不在 Application.Resources 里，用索引器取不到会直接抛。
                _pivotHeader.Style = FlatTabs ? FindProductTabStyle() : null;
            }
            VisualStateManager.GoToState(this, FlatTabs ? "FlatTabs" : "CapsuleTabs", false);
        }

        private static Style FindProductTabStyle()
        {
            try
            {
                if (Application.Current.Resources.TryGetValue("ProductPivotHeaderStyle", out object resource))
                {
                    return resource as Style;
                }
            }
            catch (Exception ex)
            {
                AppServices.CreateLogger(nameof(ShyHeaderListView)).LogWarning(ex, ex.ExceptionToMessage());
            }

            return null;
        }

        private void UpdateShyHeaderItem(IList<FeedTabItem> items = null)
        {
            items = items ?? ShyHeaderItemSource;
            if (items == null) { return; }

            // 先快照预期选中下标：给 PivotHeader.ItemsSource 重新赋值时 ListBox 会先把 SelectedIndex 清成 -1 并触发 SelectionChanged。
            int index = ShyHeaderSelectedIndex;
            if (index < 0 || index >= items.Count) { index = 0; }

            if (_pivotHeader != null)
            {
                _isUpdatingHeaderSelection = true;
                try
                {
                    _pivotHeader.ItemsSource = (from item in items
                                                select item?.Header ?? string.Empty).ToArray();
                    if (items.Count > 0)
                    {
                        _pivotHeader.SelectedIndex = index;
                    }
                }
                finally
                {
                    _isUpdatingHeaderSelection = false;
                }
            }
            bool showHeader = items.Count > 1;
            HeaderVisibility = showHeader ? Visibility.Visible : Visibility.Collapsed;
            HeaderRowHeight = showHeader ? GridLength.Auto : new GridLength(0);
            if (items.Count == 0) { return; }

            if (ShyHeaderSelectedIndex != index)
            {
                ShyHeaderSelectedIndex = index;
            }
            else
            {
                // 标签栏的选中项没变时不会再发通知，但列表还停在上一份数据源上。
                UpdateShyHeaderSelectedIndex(index);
            }
        }

        private void UpdateShyHeaderSelectedIndex(int? index = null)
        {
            if (index == null) { index = ShyHeaderSelectedIndex; }
            IList<FeedTabItem> items = ShyHeaderItemSource;
            if (items == null || index < 0 || index >= items.Count) { return; }

            if (_pivotHeader != null && _pivotHeader.SelectedIndex != index.Value)
            {
                _isUpdatingHeaderSelection = true;
                try
                {
                    _pivotHeader.SelectedIndex = index.Value;
                }
                finally
                {
                    _isUpdatingHeaderSelection = false;
                }
            }

            FeedTabItem item = items[index.Value];
            if (item == null) { return; }

            ShyHeaderSelectedItem = item;
            object newSource = item.ItemSource;
            WatchSource(newSource);
            if (ItemsSource == newSource)
            {
                RefreshIfEmpty(newSource);
                return;
            }

            ItemsSource = newSource;
            RefreshIfEmpty(newSource);
        }

        private void WatchSource(object source)
        {
            if (_watchedSource != null)
            {
                ((INotifyPropertyChanged)_watchedSource).PropertyChanged -= Source_PropertyChanged;
                _watchedSource = null;
            }
            if (source is EntityItemSource entitySource)
            {
                _watchedSource = entitySource;
                ((INotifyPropertyChanged)entitySource).PropertyChanged += Source_PropertyChanged;
            }
            UpdateEmpty();
        }

        private void Source_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(EntityItemSource.IsLoading)
                || e.PropertyName == nameof(EntityItemSource.Any)
                || e.PropertyName == nameof(EntityItemSource.ShowEmpty))
            {
                UpdateEmpty();
            }
        }

        private void UpdateEmpty()
        {
            ShowEmpty = _watchedSource != null && _watchedSource.ShowEmpty ? Visibility.Visible : Visibility.Collapsed;
        }

        private void RefreshIfEmpty(object source)
        {
            if (source is EntityItemSource entitySource && entitySource.Count == 0 && entitySource.HasMoreItems)
            {
                _ = entitySource.Refresh();
            }
        }

        private void ScrollViewer_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (_scrollViewer == null || _scrollViewer.ScrollableHeight <= 0) { return; }
            if (_scrollViewer.VerticalOffset >= _scrollViewer.ScrollableHeight - 240
                && ItemsSource is ISupportIncrementalLoading { HasMoreItems: true } loader
                && loader is not DataSourceBase { IsLoading: true })
            {
                _ = loader.LoadMoreItemsAsync(20);
            }
        }

        private double GetCollapsingHeight()
            => Math.Max(0, _topHeader.ActualHeight - HeaderMargin - StickyHeaderHeight);

        private void TopHeader_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            _topheight = GetCollapsingHeight();
            if (HasGetElementVisual)
            {
                if (_progressProvider == null)
                {
                    _progressProvider = new ScrollProgressProvider();
                    _progressProvider.ProgressChanged += ProgressProvider_ProgressChanged;
                    _progressProvider.ScrollViewer = _scrollViewer;
                }
                _progressProvider.Threshold = _topheight;
                _propSet = _propSet ?? Microsoft.UI.Xaml.Media.CompositionTarget.GetCompositorForCurrentThread().CreatePropertySet();
                _propSet.InsertScalar("height", (float)_topheight);
            }
            UpdateVisualState(_scrollViewer.VerticalOffset);
        }

        private void ListViewHeader_Loaded(object sender, RoutedEventArgs e)
        {
            Grid ListViewHeader = sender as Grid;
            Canvas.SetZIndex(ItemsPanelRoot, -1);

            if (HasGetElementVisual)
            {
                if (_progressProvider == null)
                {
                    _progressProvider = new ScrollProgressProvider();
                    _progressProvider.ProgressChanged += ProgressProvider_ProgressChanged;
                    _progressProvider.ScrollViewer = _scrollViewer;
                }

                _propSet = _propSet ?? Microsoft.UI.Xaml.Media.CompositionTarget.GetCompositorForCurrentThread().CreatePropertySet();
                _propSet.InsertScalar("height", (float)GetCollapsingHeight());

                _topheight = GetCollapsingHeight();
            }
            else
            {
                _topheight = GetCollapsingHeight();
            }
        }

        private void ListViewHeader_Unloaded(object sender, RoutedEventArgs e)
        {
            if (_progressProvider != null)
            {
                _progressProvider.ProgressChanged -= ProgressProvider_ProgressChanged;
                _progressProvider = null;
            }
        }

        public partial class VerticalOffsetConverter : IValueConverter
        {
            public ShyHeaderListView ShyHeaderListView { get; private set; }

            public VerticalOffsetConverter(ShyHeaderListView shyHeaderListView) => ShyHeaderListView = shyHeaderListView;

            public object Convert(object value, Type targetType, object parameter, string language)
            {
                double offset = System.Convert.ToDouble(value);
                ShyHeaderListView.UpdateVisualState(offset);
                double result = offset < ShyHeaderListView._topheight ? 0 : -ShyHeaderListView._topheight + offset;
                return ConverterTools.Convert(result, targetType);
            }

            public object ConvertBack(object value, Type targetType, object parameter, string language)
            {
                double offset = System.Convert.ToDouble(value);
                double result = offset + ShyHeaderListView._topheight;
                return ConverterTools.Convert(result, targetType);
            }
        }
    }
}
