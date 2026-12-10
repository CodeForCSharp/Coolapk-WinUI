using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Models.Users;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using CoolapkUWP.ViewModels.Providers;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.WinUI;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public partial class AdaptiveViewModel : ObservableObject, IViewModel
    {
        private readonly string _uri;
        private readonly CoolapkListProvider _provider;
        private readonly DispatcherQueue _dispatcher = App.MainWindow.DispatcherQueue;

        protected bool IsHotFeedPage => _uri == "/main/indexV8" || _uri == "/main/index";

        public EntityItemSource ItemSource { get; }

        [ObservableProperty]
        public partial string Title { get; protected set; } = string.Empty;

        [ObservableProperty]
        public partial bool IsShowTitle { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasTabs))]
        public partial List<FeedTabItem> Tabs { get; private set; }

        public bool HasTabs => Tabs != null && Tabs.Count > 0;
        public bool HasLoaded => ItemSource.HasLoaded;

        internal AdaptiveViewModel(string uri, string title = null, string subTitle = null)
        {
            if (!string.IsNullOrEmpty(title))
            {
                Title = title;
            }
            else if (uri != null && uri.Contains("&title=", StringComparison.Ordinal))
            {
                const string Value = "&title=";
                Title = uri.Substring(uri.LastIndexOf(Value, StringComparison.Ordinal) + Value.Length);
            }
            _uri = CoolapkEndpoints.Discovery.NormalizeListPath(uri, title, subTitle);
            _provider = new CoolapkListProvider(
                (p, _, __) => CoolapkEndpoints.Discovery.IndexPage(_uri, p),
                GetEntities,
                "entityId");
            ItemSource = new EntityItemSource(_uri, _provider, _dispatcher);
        }

        internal AdaptiveViewModel(CoolapkListProvider provider)
        {
            _provider = provider;
            ItemSource = new EntityItemSource(string.Empty, provider, _dispatcher);
        }

        public Task Refresh(bool reset = false) => ItemSource.Refresh(reset);

        public static AdaptiveViewModel GetUserListProvider(string uid, bool isFollowList, string name)
        {
            return string.IsNullOrEmpty(uid)
                ? throw new ArgumentException(nameof(uid))
                : new AdaptiveViewModel(
                new CoolapkListProvider(
                    (p, firstItem, lastItem) => CoolapkEndpoints.User.List(
                        isFollowList ? "followList" : "fansList",
                        uid,
                        p,
                        firstItem,
                        lastItem),
                    (a) => a.Select(o => UserModel.FromJson((isFollowList ? o["fUserInfo"] : o["userInfo"]).AsObject())),
                    "fuid"))
                { Title = $"{name}的{(isFollowList ? "关注" : "粉丝")}" };
        }

        public static AdaptiveViewModel GetReplyListProvider(string id, FeedReplyModel reply = null)
        {
            return string.IsNullOrEmpty(id)
                ? throw new ArgumentException(nameof(id))
                : reply == null
                ? new AdaptiveViewModel(
                    new CoolapkListProvider(
                        (p, firstItem, lastItem) => CoolapkEndpoints.Feed.HotReplies(id, p, firstItem, lastItem),
                        (a) => DtoJson.DeserializeList<FeedReplyDto>(a).Select(d => new FeedReplyModel(d)),
                        "uid"))
                { Title = $"热门回复" }
                : new AdaptiveViewModel(
                    new CoolapkListProvider(
                        (p, firstItem, lastItem) => CoolapkEndpoints.Feed.ReplyReplies(id, p, lastItem),
                        (a) => DtoJson.DeserializeList<FeedReplyDto>(a).Select(d => new FeedReplyModel(d, false)),
                        "uid"))
                { Title = $"回复({reply.ReplyNum})" };
        }

        public static AdaptiveViewModel GetHistoryProvider(HistoryKind kind)
        {
            (string title, Func<int, string, string, Uri> getUri) = kind switch
            {
                HistoryKind.Recent => ("我的常去", (Func<int, string, string, Uri>)CoolapkEndpoints.User.RecentHistory),
                HistoryKind.Hit => ("浏览历史", (Func<int, string, string, Uri>)CoolapkEndpoints.User.HitHistory),
                _ => throw new ArgumentOutOfRangeException(nameof(kind))
            };

            return new AdaptiveViewModel(
                new CoolapkListProvider(
                    getUri,
                    (a) => DtoJson.DeserializeList<HistoryDto>(a).Select(d => new HistoryModel(d)),
                    "uid"))
            { Title = title };
        }

        public static AdaptiveViewModel GetUserFeedsProvider(string uid, string branch)
        {
            return string.IsNullOrEmpty(uid)
                ? throw new ArgumentException(nameof(uid))
                : new AdaptiveViewModel(
                    new CoolapkListProvider(
                        (p, firstItem, lastItem) => CoolapkEndpoints.User.Feeds(uid, branch, p, firstItem, lastItem),
                        (a) => DtoJson.DeserializeList<FeedDto>(a).Select(d => new FeedModel(d)),
                        "uid"));
        }

        bool IViewModel.IsEqual(IViewModel other) => other is AdaptiveViewModel model && IsEqual(model);

        public bool IsEqual(AdaptiveViewModel other) => !string.IsNullOrWhiteSpace(_uri) ? _uri == other._uri : _provider == other._provider;

        private IEnumerable<Entity> GetEntities(JsonArray array)
        {
            foreach (JsonNode node in array)
            {
                JsonObject json = node.AsObject();
                if (json.TryGetPropertyValue("entityTemplate", out JsonNode t) && t?.ToString() == "configCard")
                {
                    ApplyConfigCard(json);
                    yield return null;
                }
                else if (json.TryGetPropertyValue("entityTemplate", out JsonNode tabLink) && tabLink?.ToString() == "iconTabLinkGridCard")
                {
                    BuildTabs(json);
                    yield return null;
                }
                else if (json.TryGetPropertyValue("entityTemplate", out JsonNode tt) && tt?.ToString() == "fabCard") { yield return null; }
                else if (tt?.ToString() == "feedCoolPictureGridCard")
                {
                    foreach (JsonNode item in json["entities"]?.AsArray())
                    {
                        Entity entity = EntityParser.Parse(item.AsObject(), IsHotFeedPage);
                        if (entity != null)
                        {
                            yield return entity;
                        }
                    }
                }
                else
                {
                    yield return EntityParser.Parse(json, IsHotFeedPage);
                }
            }
            yield break;
        }

        /// <summary>
        /// 解析 configCard 卡片：仅在有 pageTitle 时更新页面标题，避免无标题的配置卡片（如 withRanking）
        /// 把已显示的标题清空；同时兼容缺失或非法的 extraData。
        /// </summary>
        private void ApplyConfigCard(JsonObject json)
        {
            try
            {
                string extraData = (string)json["extraData"];
                if (string.IsNullOrEmpty(extraData)) { return; }

                JsonObject config = JsonNode.Parse(extraData)?.AsObject();
                string pageTitle = (string)config?["pageTitle"];
                if (!string.IsNullOrEmpty(pageTitle))
                {
                    _ = _dispatcher.EnqueueAsync(() => Title = pageTitle);
                }
            }
            catch (Exception ex)
            {
                AppServices.CreateLogger(nameof(AdaptiveViewModel)).LogWarning(ex, ex.ExceptionToMessage());
            }
        }

        /// <summary>
        /// 将 TabLink 卡片（iconTabLinkGridCard）的子 tab 展开为独立的 <see cref="FeedTabItem"/> 列表，
        /// 供 ShyHeaderListView 渲染顶部可切换的 tab 栏。
        /// </summary>
        private void BuildTabs(JsonObject json)
        {
            if (json["entities"] is not JsonArray entities || entities.Count == 0) { return; }

            List<FeedTabItem> items = new List<FeedTabItem>();
            foreach (JsonNode node in entities)
            {
                JsonObject tab = node.AsObject();
                string title = (string)tab["title"];
                string url = (string)tab["url"];
                if (string.IsNullOrEmpty(url)) { continue; }
                string tabUrl = url;
                string tabTitle = title;
                FeedListItemSource source = new FeedListItemSource(
                    tabTitle,
                    new CoolapkListProvider(
                        (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.ResolveListUri(tabUrl, tabTitle, page: p, firstItem: firstItem, lastItem: lastItem, preferDataList: true),
                        GetEntities,
                        "entityId"),
                    _dispatcher,
                    assignProductRank: true);
                items.Add(new FeedTabItem { Header = tabTitle, ItemSource = source });
            }

            if (items.Count > 0)
            {
                _ = _dispatcher.EnqueueAsync(() => Tabs = items);
            }
        }
    }
}
