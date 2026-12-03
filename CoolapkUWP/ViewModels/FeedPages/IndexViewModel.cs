using CoolapkUWP.Services;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Windows.ApplicationModel.Resources;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public sealed record IndexTabDescriptor(string Key, string Header);

    /// <summary>
    /// 首页栏目 ViewModel：从 /v6/main/init 拉取首页配置卡并在失败时回退到本地栏目定义。
    /// </summary>
    public sealed class IndexViewModel
    {
        public const string HeadlineTab = "V9_HOME_TAB_HEADLINE";
        public const string TopicTab = "V11_VERTICAL_TOPIC";

        public async Task<IReadOnlyList<IndexTabDescriptor>> LoadTabsAsync()
        {
            List<IndexTabDescriptor> remote = await GetRemoteTabsAsync();
            return remote.Count > 0 ? remote : GetFallbackTabs();
        }

        public static IReadOnlyList<IndexTabDescriptor> GetFallbackTabs()
        {
            ResourceLoader loader = ResourceLoader.GetForViewIndependentUse("IndexPage");
            string[] tags =
            {
                "V9_HOME_TAB_HEADLINE", "V9_HOME_TAB_FOLLOW", "V9_HOME_TAB_RANKING", "V11_HOME_TAB_NEWS",
                "V11_VERTICAL_TOPIC", "V11_HOME_NEW", "V13_IOSHOME_OPENSHOW", "V13_HOME_SHEYING",
                "V11_HOME_TAB_JC", "V11_HOME_CAR", "V9_HOME_TAB_SHIPIN", "V11_HOME_MEIHUA",
                "V9_HOME_TAB_LIVE", "V9_HOME_TAB_WENDA",
            };
            return tags.Select(tag => new IndexTabDescriptor(tag, loader.GetString(tag))).ToList();
        }

        public static bool IsHeadline(string tag) => tag == HeadlineTab || tag == "/main/headline";

        public static string ResolveAdaptiveUrl(string tag)
            => IsHeadline(tag)
                ? "/main/indexV8"
                : IsPageName(tag)
                    ? $"/page?url={tag}"
                    : tag;

        private static bool IsPageName(string tag)
            => !string.IsNullOrEmpty(tag) && !tag.Contains('/') && !tag.Contains('#');

        private static async Task<List<IndexTabDescriptor>> GetRemoteTabsAsync()
        {
            List<IndexTabDescriptor> items = new List<IndexTabDescriptor>();
            (bool isSucceed, JsonNode result) = await AppServices.Discovery.GetIndexPageNamesAsync();
            if (!isSucceed || result is not JsonArray array) { return items; }

            JsonObject card = array.OfType<JsonObject>().FirstOrDefault(IsHomeConfigCard);
            if (card?["entities"] is not JsonArray entities) { return items; }

            foreach (JsonObject entity in entities.OfType<JsonObject>())
            {
                string title = (string)entity["title"];
                string pageName = (string)entity["page_name"];
                string key = string.IsNullOrEmpty(pageName) ? (string)entity["url"] : pageName;
                if (!string.IsNullOrEmpty(title) && !string.IsNullOrEmpty(key))
                {
                    items.Add(new IndexTabDescriptor(key, title));
                }
            }
            return items;
        }

        private static bool IsHomeConfigCard(JsonObject json)
        {
            if (json["entityId"]?.ToString() == "6390") { return true; }
            if ((string)json["entityTemplate"] != "configCard") { return false; }
            string title = (string)json["title"] ?? string.Empty;
            return title == "首页" || title.Contains("TAB配置");
        }
    }
}
