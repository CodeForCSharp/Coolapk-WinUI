using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Models.Pages;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using CoolapkUWP.ViewModels.Providers;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Text.Json.Nodes;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public enum FeedListType
    {
        TagPageList,
        DyhPageList,
        UserPageList,
        ProductPageList,
        CollectionPageList,
    }

    public abstract partial class FeedListViewModel : ObservableObject, IViewModel
    {
        protected const string idName = "id";

        public string ID { get; }
        private FeedListType ListType { get; }

        [ObservableProperty]
        public partial string Title { get; protected set; }

        [ObservableProperty]
        public partial List<FeedTabItem> ItemSource { get; protected set; }

        [ObservableProperty]
        public partial FeedListDetailBase Detail { get; protected set; }

        protected FeedListViewModel(string id, FeedListType type)
        {
            ID = string.IsNullOrEmpty(id)
                ? throw new ArgumentException(nameof(id))
                : id;
            ListType = type;
        }

        public static FeedListViewModel GetProvider(FeedListType type, string id)
        {
            if (string.IsNullOrEmpty(id) || id == "0") { return null; }
            switch (type)
            {
                case FeedListType.UserPageList: return new UserViewModel(id);
                case FeedListType.TagPageList: return new TagViewModel(id);
                case FeedListType.DyhPageList: return new DyhViewModel(id);
                case FeedListType.ProductPageList: return new ProductViewModel(id);
                case FeedListType.CollectionPageList: return new CollectionViewModel(id);
                default: return null;
            }
        }

        /// <summary>
        /// 拉取详情并转换为指定类型的详情模型。
        /// </summary>
        protected async Task<FeedListDetailBase> GetDetailAsync(Uri uri, Func<JsonObject, FeedListDetailBase> fromJson)
        {
            (bool isSucceed, JsonNode result) = await AppServices.RequestClient.GetDataAsync(uri);
            if (!isSucceed) { return null; }

            JsonObject token = result.AsObject();
            return token != null ? fromJson(token) : null;
        }

        /// <summary>
        /// 构建一个列表 Tab，并将其加入 <paramref name="tabs"/>。
        /// </summary>
        protected FeedListItemSource AddTab(List<FeedTabItem> tabs, string header, Func<int, string, string, Uri> getUri, string idName = "id")
        {
            FeedListItemSource itemSource = new FeedListItemSource(ID, new CoolapkListProvider(getUri, GetEntities, idName));
            tabs.Add(new FeedTabItem { Header = header, ItemSource = itemSource });
            return itemSource;
        }

        /// <summary>
        /// 将详情页下发的 tabList 填充到 <paramref name="tabs"/>，并定位默认选中标签。
        /// </summary>
        protected void AddDetailTabs(List<FeedTabItem> tabs, IReadOnlyList<ProductTab> detailTabs, string selectedTabName)
        {
            int selected = 0;
            for (int i = 0; i < detailTabs.Count; i++)
            {
                ProductTab tab = detailTabs[i];
                if (string.IsNullOrEmpty(tab.Url))
                {
                    tabs.Add(new FeedTabItem { Header = tab.Title, ItemSource = new FeedListItemSource(ID, null) });
                }
                else
                {
                    string url = tab.Url;
                    string title = tab.Title;
                    string subTitle = tab.SubTitle;
                    AddTab(tabs, title, (p, firstItem, lastItem) => BuildDetailTabUri(url, title, subTitle, p, firstItem, lastItem));
                }
                if (IsDetailTabSelected(selectedTabName, tab)) { selected = i; }
            }
            SelectedTabIndex = selected;
        }

        private static bool IsDetailTabSelected(string selected, ProductTab tab)
        {
            if (string.IsNullOrWhiteSpace(selected)) { return false; }
            string trimmed = selected.Trim();
            return string.Equals(trimmed, tab.PageName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(trimmed, tab.Title, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 标签地址原样放进 dataList 的 url。空地址不会走到这里。
        /// </summary>
        private static Uri BuildDetailTabUri(string url, string title, string subTitle, int page, string firstItem, string lastItem)
        {
            string paging = page > 1
                ? UriHelper.GetOptionalArg("firstItem", firstItem) + UriHelper.GetOptionalArg("lastItem", lastItem)
                : string.Empty;
            if (url.StartsWith("/v6/", StringComparison.Ordinal))
            {
                return CoolapkEndpoints.Discovery.IndexPage(url.Substring(3), page, paging);
            }

            string extra = "&title=" + Uri.EscapeDataString(title ?? string.Empty);
            if (!string.IsNullOrEmpty(subTitle))
            {
                extra += "&subTitle=" + Uri.EscapeDataString(subTitle);
            }
            extra += "&page=" + page + paging;
            return CoolapkEndpoints.Discovery.DataList(Uri.EscapeDataString(url), extra);
        }

        /// <summary>
        /// 打开页面时要停在的标签。没有指定时是第一项。
        /// </summary>
        [ObservableProperty]
        public partial int SelectedTabIndex { get; set; }

        public bool HasLoaded => Detail != null || (ItemSource != null && ItemSource.Count > 0);

        public abstract Task<FeedListDetailBase> GetDetail();

        public abstract Task Refresh(bool reset = false);

        bool IViewModel.IsEqual(IViewModel other) => other is FeedListViewModel model && IsEqual(model);

        public bool IsEqual(FeedListViewModel other) => ListType == other.ListType && ID == other.ID;

        private IEnumerable<Entity> GetEntities(JsonArray array)
        {
            foreach (JsonNode item in array)
            {
                yield return EntityParser.Parse(item.AsObject());
            }
        }
    }
}
