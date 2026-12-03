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
        protected async Task<FeedListDetailBase> GetDetailAsync(UriType type, Func<JsonObject, FeedListDetailBase> fromJson)
        {
            (bool isSucceed, JsonNode result) = await AppServices.RequestClient.GetDataAsync(UriHelper.GetUri(type, ID));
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
        /// 打开页面时要停在的标签。没有指定时是第一项。
        /// </summary>
        [ObservableProperty]
        public partial int SelectedTabIndex { get; protected set; }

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
