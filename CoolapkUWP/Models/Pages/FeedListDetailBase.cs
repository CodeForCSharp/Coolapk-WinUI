using CommunityToolkit.Mvvm.ComponentModel;
using CoolapkUWP.Data.Dtos;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace CoolapkUWP.Models.Pages
{
    [INotifyPropertyChanged]
    public abstract partial class FeedListDetailBase : Entity
    {
        [ObservableProperty]
        public partial bool IsCopyEnabled { get; set; }

        [ObservableProperty]
        public partial bool Followed { get; set; }

        [ObservableProperty]
        public partial string FollowGlyph { get; set; }

        [ObservableProperty]
        public partial string FollowStatus { get; set; }

        partial void OnFollowedChanged(bool value) => OnFollowChanged();

        /// <summary>
        /// 根据关注状态刷新按钮文案与图标。
        /// </summary>
        protected abstract void OnFollowChanged();

        protected FeedListDetailBase(EntityDto dto) : base(dto) { }

        /// <summary>
        /// 从详情响应的 tabList / subTab 解析页面标签，并读出默认选中的 selectedTab。
        /// </summary>
        protected static List<ProductTab> ReadTabs(JsonObject json, out string selected)
        {
            selected = null;
            List<ProductTab> tabs = new List<ProductTab>();
            if (json == null) { return tabs; }

            selected = json["selectedTab"]?.ToString() ?? json["selected_tab"]?.ToString();
            AddTabs(tabs, AsArray(json["tabList"] ?? json["tab_list"]));
            AddTabs(tabs, AsArray(json["subTab"] ?? json["sub_tab"]));
            return tabs;
        }

        private static void AddTabs(List<ProductTab> tabs, JsonArray array)
        {
            if (array == null) { return; }

            foreach (JsonObject item in array.OfType<JsonObject>())
            {
                string title = item["title"]?.ToString();
                string url = item["url"]?.ToString() ?? item["pageUrl"]?.ToString() ?? item["page_url"]?.ToString();
                string pageName = item["page_name"]?.ToString() ?? item["pageName"]?.ToString();
                string subTitle = item["subTitle"]?.ToString() ?? item["sub_title"]?.ToString();
                if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(pageName)) { continue; }
                tabs.Add(new ProductTab(string.IsNullOrEmpty(title) ? pageName : title, url, pageName, subTitle));
            }
        }

        protected static JsonArray AsArray(JsonNode node)
        {
            if (node is JsonArray array) { return array; }
            string text = node?.ToString();
            if (string.IsNullOrEmpty(text) || text[0] != '[') { return null; }
            try { return JsonNode.Parse(text) as JsonArray; }
            catch (JsonException) { return null; }
        }
    }

    /// <summary>
    /// 详情页 tabList 里的一项。没有 url 的标签只显示标题，不去猜列表地址。
    /// </summary>
    public class ProductTab
    {
        public string Title { get; }

        public string Url { get; }

        public string PageName { get; }

        public string SubTitle { get; }

        public ProductTab(string title, string url, string pageName, string subTitle)
        {
            Title = title ?? string.Empty;
            Url = url ?? string.Empty;
            PageName = pageName ?? string.Empty;
            SubTitle = subTitle ?? string.Empty;
        }
    }
}
