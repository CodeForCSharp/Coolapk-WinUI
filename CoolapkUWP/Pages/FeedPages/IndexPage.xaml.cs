using CoolapkUWP.ViewModels.FeedPages;
using Microsoft.UI.Xaml.Controls;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace CoolapkUWP.Pages.FeedPages
{
    /// <summary>
    /// 首页：对应酷安客户端的「首页」Tab，由 <see cref="IndexViewModel"/> 提供栏目配置。
    /// </summary>
    public sealed partial class IndexPage : PivotPageBase
    {
        public IndexViewModel ViewModel { get; } = new IndexViewModel();

        public IndexPage() => InitializeComponent();

        protected override Pivot PivotControl => Pivot;

        protected override async Task<ObservableCollection<PivotItem>> GetMainItemsAsync()
        {
            IReadOnlyList<IndexTabDescriptor> tabs = await ViewModel.LoadTabsAsync();
            return new ObservableCollection<PivotItem>(tabs.Select(CreateItem));
        }

        protected override ObservableCollection<PivotItem> GetMainItems()
            => new ObservableCollection<PivotItem>(IndexViewModel.GetFallbackTabs().Select(CreateItem));

        protected override int GetDefaultIndex(ObservableCollection<PivotItem> items)
        {
            PivotItem headline = items.FirstOrDefault(item => IndexViewModel.IsHeadline(item.Tag as string));
            return headline == null ? 0 : items.IndexOf(headline);
        }

        protected override void NavigateToPage(PivotItem item, Frame frame)
        {
            string tag = item.Tag.ToString();
            if (tag == IndexViewModel.TopicTab)
            {
                _ = frame.Navigate(typeof(TopicColumnsPage));
            }
            else
            {
                _ = frame.Navigate(typeof(AdaptivePage), new AdaptiveViewModel(IndexViewModel.ResolveAdaptiveUrl(tag)));
            }
        }

        private static PivotItem CreateItem(IndexTabDescriptor tab)
            => new PivotItem() { Tag = tab.Key, Header = tab.Header, Content = new Frame() };
    }
}
