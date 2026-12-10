using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Models;
using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.Providers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;

namespace CoolapkUWP.ViewModels.DataSource
{
    public partial class EntityItemSource : DataSourceBase
    {
        protected CoolapkListProvider Provider;
        private CoolapkListProvider _defaultProvider;
        private bool _skipSortSelectCard;

        /// <summary>当前列表所属的实体 ID，用于区分不同数据源。</summary>
        public string ID { get; }

        public EntityItemSource() : this(App.MainWindow.DispatcherQueue) { }

        public EntityItemSource(DispatcherQueue dispatcher) : base(dispatcher) { }

        protected EntityItemSource(string id) : this(App.MainWindow.DispatcherQueue)
        {
            ID = id;
        }

        public EntityItemSource(string id, CoolapkListProvider provider)
            : this(id, provider, App.MainWindow.DispatcherQueue)
        {
        }

        public EntityItemSource(string id, CoolapkListProvider provider, DispatcherQueue dispatcher)
            : base(dispatcher)
        {
            ID = id;
            // 没有列表地址的标签传 null，加载时直接返回空。
            Provider = provider;
        }

        public static EntityItemSource CreateFeedSource(string id, Func<int, string, string, Uri> getUri)
            => new EntityItemSource(id, new CoolapkListProvider(
                getUri,
                a => DtoJson.DeserializeList<FeedDto>(a).Select(d => new FeedModel(d)),
                "id"));

        protected override async Task<IList<Entity>> LoadItemsAsync(uint count)
        {
            // 一页回来就交给列表显示。凑满 count 再返回会把第二页的网络等待算进首屏。
            List<Entity> Models = new List<Entity>();
            if (Provider != null)
            {
                await Provider.GetEntity(Models, _currentPage);
            }
            if (_skipSortSelectCard && Models.Count > 0)
            {
                Models.RemoveAll(item => item is SortSelectCardModel);
            }
            return Models;
        }

        public override async Task Reset()
        {
            _skipSortSelectCard = false;
            await base.Reset();
        }

        /// <summary>
        /// 就地切换当前列表的排序数据源，保留排序栏本身并重新加载下方条目。
        /// </summary>
        public async Task SwitchSortAsync(SortSelectCardModel sortCard, SortSelectOptionModel option)
        {
            if (option == null) { return; }

            _defaultProvider ??= Provider;

            CoolapkListProvider nextProvider;
            if (string.IsNullOrEmpty(option.Url))
            {
                if (_defaultProvider == null) { return; }
                nextProvider = _defaultProvider;
            }
            else
            {
                Func<JsonArray, IEnumerable<Entity>> getEntities = Provider?.GetEntities ?? ParseEntities;
                nextProvider = new CoolapkListProvider(
                    (p, firstItem, lastItem) => BuildSortUri(option, p, firstItem, lastItem),
                    getEntities,
                    "id");
            }

            int keepCount = 0;
            if (sortCard != null)
            {
                int index = IndexOf(sortCard);
                if (index >= 0)
                {
                    keepCount = index + 1;
                }
            }

            await ResetKeepPrefixAsync(keepCount, () =>
            {
                Provider = nextProvider;
                _skipSortSelectCard = keepCount > 0;
            });
        }

        private static Uri BuildSortUri(SortSelectOptionModel option, int page, string firstItem, string lastItem)
            => CoolapkEndpoints.Discovery.ResolveListUri(option.Url, option.Title, option.SubTitle, page, firstItem, lastItem);

        private static IEnumerable<Entity> ParseEntities(JsonArray array)
        {
            foreach (JsonNode item in array)
            {
                yield return EntityParser.Parse(item.AsObject());
            }
        }

        public virtual async Task Refresh(bool reset = false)
        {
            if (reset)
            {
                await Reset();
            }
            else
            {
                _ = await LoadMoreItemsAsync(20);
            }
        }
    }
}
