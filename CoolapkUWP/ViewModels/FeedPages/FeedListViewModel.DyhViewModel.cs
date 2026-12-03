using CoolapkUWP.Models.Pages;
using CoolapkUWP.Services;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public abstract partial class FeedListViewModel
    {
        internal class DyhViewModel : FeedListViewModel
        {
            internal DyhViewModel(string id) : base(id, FeedListType.DyhPageList) { }

            public override async Task Refresh(bool reset = false)
            {
                if (Detail == null || reset)
                {
                    Detail = await GetDetail();
                    Title = (Detail as DyhDetail)?.Title;
                }
                if (ItemSource == null)
                {
                    List<FeedTabItem> ItemSource = new List<FeedTabItem>();
                    AddTab(ItemSource, "精选", (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.DyhFeeds(ID, "all", p, firstItem, lastItem));
                    AddTab(ItemSource, "广场", (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.DyhFeeds(ID, "square", p, firstItem, lastItem));
                    base.ItemSource = ItemSource;
                }
            }

            public override Task<FeedListDetailBase> GetDetail() => GetDetailAsync(CoolapkEndpoints.Discovery.DyhDetail(ID), DyhDetail.FromJson);
        }
    }
}
