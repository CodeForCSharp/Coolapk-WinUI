using CoolapkUWP.ViewModels.FeedPages;
using Microsoft.UI.Xaml.Controls;

namespace CoolapkUWP.Pages.FeedPages
{
    /// <summary>
    /// 话题页：左侧话题分类列，右侧展示所选分类的话题列表。
    /// </summary>
    public sealed partial class TopicColumnsPage : Page
    {
        public TopicColumnsViewModel ViewModel { get; } = new TopicColumnsViewModel();

        public TopicColumnsPage()
        {
            InitializeComponent();
            _ = ViewModel.LoadColumnsAsync();
        }

        private void ColumnList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            string url = ViewModel.GetColumnUrl(ColumnList.SelectedIndex);
            if (!string.IsNullOrEmpty(url))
            {
                _ = ContentFrame.Navigate(typeof(AdaptivePage), new AdaptiveViewModel(url));
            }
        }
    }
}
