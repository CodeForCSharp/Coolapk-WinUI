using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using System.Collections.Generic;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public class QuestionViewModel : FeedShellViewModel
    {
        internal QuestionViewModel(string id) : base(id) { }

        protected override EntityItemSource BuildTabs(List<FeedTabItem> tabs)
        {
            EntityItemSource first = AddTab(tabs, "热度排序", CreateAnswerSource("reply"));
            AddTab(tabs, "点赞排序", CreateAnswerSource("like"));
            AddTab(tabs, "时间排序", CreateAnswerSource("dateline"));
            return first;
        }

        private EntityItemSource CreateAnswerSource(string sortType)
            => EntityItemSource.CreateFeedSource(ID, (p, firstItem, lastItem) => CoolapkEndpoints.Feed.Answers(ID, sortType, p, firstItem, lastItem));
    }
}
