using CoolapkUWP.Models.Pages;
using CoolapkUWP.Services;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public abstract partial class FeedListViewModel
    {
        internal class TagViewModel : FeedListViewModel
        {
            internal TagViewModel(string id) : base(id, FeedListType.TagPageList) { }

            public override async Task Refresh(bool reset = false)
            {
                if (Detail == null || reset)
                {
                    Detail = await GetDetail();
                    Title = (Detail as TopicDetail)?.Title;
                }
                if (ItemSource == null)
                {
                    List<FeedTabItem> ItemSource = new List<FeedTabItem>();
                    AddTab(ItemSource, "最近回复", (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.TagFeeds(ID, "lastupdate_desc", p, firstItem, lastItem));
                    AddTab(ItemSource, "最近发布", (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.TagFeeds(ID, "dateline_desc", p, firstItem, lastItem));
                    AddTab(ItemSource, "热门动态", (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.TagFeeds(ID, "popular", p, firstItem, lastItem));
                    base.ItemSource = ItemSource;
                }
            }

            public override Task<FeedListDetailBase> GetDetail() => GetDetailAsync(CoolapkEndpoints.Discovery.TagDetail(ID), TopicDetail.FromJson);
        }
    }
}
