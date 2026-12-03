using CoolapkUWP.Helpers;
using CoolapkUWP.ViewModels.FeedPages;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;

namespace CoolapkUWP.Pages.FeedPages
{
    /// <summary>
    /// 数码库：左侧分类列表，右侧展示该分类下的产品（图片 + 名称 + 热度）。
    /// </summary>
    public sealed partial class DigitalLibraryPage : Page
    {
        public DigitalLibraryViewModel ViewModel { get; } = new DigitalLibraryViewModel();

        public DigitalLibraryPage()
        {
            InitializeComponent();
            _ = ViewModel.LoadCategoriesAsync();
        }

        private async void CategoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
            => await ViewModel.LoadDevicesForCategoryAsync(CategoryList.SelectedIndex);

        private void Device_Tapped(object sender, TappedRoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.Tag is string url)
            {
                _ = this.OpenLinkAsync(url);
            }
        }

        private void Device_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter || e.Key == Windows.System.VirtualKey.Space)
            {
                Device_Tapped(sender, null);
            }
        }
    }
}
