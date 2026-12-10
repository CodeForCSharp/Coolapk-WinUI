using CoolapkUWP.Models;
using CoolapkUWP.Models.Users;
using CoolapkUWP.ViewModels.DataSource;
using CoolapkUWP.ViewModels.Providers;
using Microsoft.UI.Dispatching;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CoolapkUWP.ViewModels.FeedPages
{
    /// <summary>
    /// 通用列表型数据源：不展开首页卡片子提供器。
    /// </summary>
    public partial class FeedListItemSource : EntityItemSource
    {
        private readonly bool _assignProductRank;
        private int _nextProductRank;

        public FeedListItemSource(string id, CoolapkListProvider provider, bool assignProductRank = false)
            : base(id, provider)
        {
            _assignProductRank = assignProductRank;
        }

        public FeedListItemSource(string id, CoolapkListProvider provider, DispatcherQueue dispatcher, bool assignProductRank = false)
            : base(id, provider, dispatcher)
        {
            _assignProductRank = assignProductRank;
        }

        protected override void AddItems(IList<Entity> items)
        {
            if (_assignProductRank && items != null)
            {
                foreach (Entity item in items)
                {
                    if (item is IStarRating rankingItem)
                    {
                        rankingItem.Rank = ++_nextProductRank;
                    }
                    else if (item is UserModel userItem)
                    {
                        userItem.Rank = ++_nextProductRank;
                    }
                    else if (item is IndexPageHasEntitiesModel card && card.Entities != null)
                    {
                        foreach (Entity child in card.Entities)
                        {
                            if (child is IStarRating nestedRankingItem)
                            {
                                nestedRankingItem.Rank = ++_nextProductRank;
                            }
                            else if (child is UserModel nestedUserItem)
                            {
                                nestedUserItem.Rank = ++_nextProductRank;
                            }
                        }
                    }
                }
            }
            base.AddItems(items);
        }

        public override async Task Reset()
        {
            _nextProductRank = 0;
            await base.Reset();
        }
    }
}
