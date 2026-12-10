using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using System.Collections.Generic;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public class VoteViewModel : FeedShellViewModel
    {
        internal VoteViewModel(string id) : base(id) { }

        protected override EntityItemSource BuildTabs(List<FeedTabItem> tabs)
        {
            if (FeedDetail.VoteType == 0)
            {
                EntityItemSource first = null;
                foreach (VoteItem vote in FeedDetail.VoteRows)
                {
                    EntityItemSource source = AddTab(tabs, vote.Title, CreateVoteCommentSource(vote.ID.ToString(), vote.VoteID.ToString()));
                    first ??= source;
                }
                return first;
            }

            EntityItemSource firstTab = AddTab(tabs, "观点", CreateVoteCommentSource(string.Empty, FeedDetail.ID.ToString()));
            if (!string.IsNullOrEmpty(FeedDetail.VoteTag))
            {
                string tag = FeedDetail.VoteTag;
                AddTab(tabs, "话题", EntityItemSource.CreateFeedSource(tag, (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.TagFeeds(tag, "lastupdate_desc", p, firstItem, lastItem)));
            }
            return firstTab;
        }

        private static EntityItemSource CreateVoteCommentSource(string id, string fid)
            => EntityItemSource.CreateFeedSource(id, (p, firstItem, lastItem) => CoolapkEndpoints.Feed.VoteComments(fid, id, p, firstItem, lastItem));
    }
}
