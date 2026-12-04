using CoolapkUWP.Models.Pages;
using CoolapkUWP.Services;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public abstract partial class FeedListViewModel
    {
        public class ProductViewModel : FeedListViewModel
        {
            internal ProductViewModel(string id) : base(id, FeedListType.ProductPageList) { }

            public override async Task Refresh(bool reset = false)
            {
                if (Detail == null || reset)
                {
                    Detail = await GetDetail();
                    Title = (Detail as ProductDetail)?.Title;
                }
                if (ItemSource == null || reset)
                {
                    List<FeedTabItem> tabs = new List<FeedTabItem>();
                    ProductDetail detail = Detail as ProductDetail;
                    if (detail != null && detail.Tabs.Count > 0)
                    {
                        AddDetailTabs(tabs, detail.Tabs, detail.SelectedTabName);
                    }
                    else
                    {
                        // 详情没下发标签时，只保留地址明确的讨论。
                        AddTab(tabs, "讨论", (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.ProductFeeds(ID, "feed", p, firstItem, lastItem));
                    }
                    ItemSource = tabs;
                }
            }

            public override Task<FeedListDetailBase> GetDetail() => GetDetailAsync(CoolapkEndpoints.Discovery.ProductDetail(ID), ProductDetail.FromJson);
        }
    }
}
