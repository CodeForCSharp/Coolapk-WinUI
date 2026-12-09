using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.Providers;
using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.UI.Dispatching;

namespace CoolapkUWP.ViewModels.DataSource
{
    public abstract partial class EntityItemSource : DataSourceBase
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

        protected EntityItemSource(string id, CoolapkListProvider provider)
            : this(id, provider, App.MainWindow.DispatcherQueue)
        {
        }

        protected EntityItemSource(string id, CoolapkListProvider provider, DispatcherQueue dispatcher)
            : base(dispatcher)
        {
            ID = id;
            // 没有列表地址的标签传 null，加载时直接返回空。
            Provider = provider;
        }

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
        {
            string paging = page > 1
                ? UriHelper.GetOptionalArg("firstItem", firstItem) + UriHelper.GetOptionalArg("lastItem", lastItem)
                : string.Empty;

            string url = option.Url;
            if (url.StartsWith("/v6/", StringComparison.Ordinal))
            {
                return CoolapkEndpoints.Discovery.IndexPage(url.Substring(3), page, paging);
            }

            CoolapkRoute route = CoolapkUriRouter.ParseCard(option);
            if (route.Kind == CoolapkRouteKind.AdaptivePage && !string.IsNullOrEmpty(route.Target))
            {
                string normalized = UriHelper.NormalizePageUri(route.Target);
                return CoolapkEndpoints.Discovery.IndexPage(normalized, page, paging);
            }

            if (url.Contains("/main/", StringComparison.Ordinal)
                || url.Contains("/user/", StringComparison.Ordinal)
                || url.Contains("/apk/", StringComparison.Ordinal)
                || url.Contains("/appForum/", StringComparison.Ordinal)
                || url.Contains("/picture/", StringComparison.Ordinal)
                || url.Contains("/topic/", StringComparison.Ordinal)
                || url.Contains("/discovery/", StringComparison.Ordinal))
            {
                return CoolapkEndpoints.Discovery.IndexPage(UriHelper.NormalizePageUri(url), page, paging);
            }

            string extra = "&title=" + Uri.EscapeDataString(option.Title ?? string.Empty);
            if (!string.IsNullOrEmpty(option.SubTitle))
            {
                extra += "&subTitle=" + Uri.EscapeDataString(option.SubTitle);
            }
            extra += "&page=" + page + paging;
            return CoolapkEndpoints.Discovery.DataList(Uri.EscapeDataString(url), extra);
        }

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
