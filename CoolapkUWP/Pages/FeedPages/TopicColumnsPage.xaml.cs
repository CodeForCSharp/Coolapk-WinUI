using CoolapkUWP.Helpers;
using CoolapkUWP.ViewModels.FeedPages;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.ComponentModel;

namespace CoolapkUWP.Pages.FeedPages
{
    /// <summary>
    /// 话题页：左侧话题分类列，右侧展示所选分类的图标网格话题列表。
    /// </summary>
    public sealed partial class TopicColumnsPage : Page
    {
        public TopicColumnsViewModel ViewModel { get; } = new TopicColumnsViewModel();

        public TopicColumnsPage()
        {
            InitializeComponent();
            ViewModel.PropertyChanged += ViewModel_PropertyChanged;
            _ = ViewModel.LoadColumnsAsync();
        }

        private void ViewModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(TopicColumnsViewModel.IsLoading) && !ViewModel.IsLoading)
            {
                ScheduleCheckViewportFill();
            }
        }

        private void ColumnList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ColumnList.SelectedIndex >= 0 && ColumnList.SelectedIndex != ViewModel.SelectedColumnIndex)
            {
                TopicScrollViewer.ChangeView(null, 0, null, disableAnimation: true);
                _ = ViewModel.SelectColumnAsync(ColumnList.SelectedIndex);
            }
        }

        private void TopicItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { Tag: string url } element && !string.IsNullOrEmpty(url))
            {
                _ = element.OpenLinkAsync(url);
            }
        }

        private void TopicScrollViewer_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            if (TopicScrollViewer.ScrollableHeight > 0
                && TopicScrollViewer.VerticalOffset >= TopicScrollViewer.ScrollableHeight - 240)
            {
                _ = ViewModel.LoadMoreAsync();
            }
        }

        private void TopicScrollViewer_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ScheduleCheckViewportFill();
        }

        private void ScheduleCheckViewportFill()
        {
            _ = DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
            {
                if (ViewModel.HasMore
                    && !ViewModel.IsLoading
                    && ViewModel.Topics.Count > 0
                    && TopicScrollViewer.ViewportHeight > 0
                    && TopicScrollViewer.ScrollableHeight <= 0)
                {
                    _ = ViewModel.LoadMoreAsync();
                }
            });
        }
    }
}
