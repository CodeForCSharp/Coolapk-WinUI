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
                if (ItemSource == null || reset)
                {
                    List<FeedTabItem> tabs = new List<FeedTabItem>();
                    TopicDetail detail = Detail as TopicDetail;
                    if (detail != null && detail.Tabs.Count > 0)
                    {
                        AddDetailTabs(tabs, detail.Tabs, detail.SelectedTabName);
                    }
                    else
                    {
                        AddTab(tabs, "最近回复", (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.TagFeeds(ID, "lastupdate_desc", p, firstItem, lastItem));
                        AddTab(tabs, "最近发布", (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.TagFeeds(ID, "dateline_desc", p, firstItem, lastItem));
                        AddTab(tabs, "热门动态", (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.TagFeeds(ID, "popular", p, firstItem, lastItem));
                    }
                    ItemSource = tabs;
                }
            }

            public override Task<FeedListDetailBase> GetDetail() => GetDetailAsync(CoolapkEndpoints.Discovery.TagDetail(ID), TopicDetail.FromJson);
        }
    }
}
