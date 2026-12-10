using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Models.Users;
using System.Text.Json.Nodes;

namespace CoolapkUWP.Models
{
    /// <summary>
    /// 实体 JSON 解析入口：根据 wire entityType 与 entityTemplate 创建对应的领域模型。
    /// </summary>
    public static class EntityParser
    {
        public static Entity Parse(JsonObject json, bool isHotFeedPage = false)
        {
            if (json == null) { return null; }

            if (json.TryGetPropertyValue("entityTemplate", out JsonNode templatePreCheck)
                && templatePreCheck?.ToString() == "articleNews")
            {
                return ArticleNewsModel.FromJson(json);
            }

            switch ((string)json["entityType"])
            {
                case "feed":
                case "rating":
                case "discovery": return FeedModel.FromJson(json, isHotFeedPage);
                case "user": return UserModel.FromJson(json);
                case "topic": return TopicModel.FromJson(json);
                case "history": return HistoryModel.FromJson(json);
                case "collection": return CollectionModel.FromJson(json);
                case "album": return IndexPageModel.FromJson(json);
                case "goods": return IndexPageModel.FromJson(json);
                case "product": return ProductModel.FromJson(json);
                case "productBrand": return IndexPageModel.FromJson(json);
                case "liveTopic": return LiveTopicModel.FromJson(json);
                case "entity_type_user_card_manager": return IndexPageOperationCardModel.FromJson(json, OperationType.ShowTitle);
                default:
                    if (json.TryGetPropertyValue("entityTemplate", out JsonNode entityTemplate) && !string.IsNullOrEmpty(entityTemplate.ToString()))
                    {
                        switch (entityTemplate.ToString())
                        {
                            case "feed":
                            case "rating":
                            case "feedRating": return FeedModel.FromJson(json, isHotFeedPage);
                            case "imageSquareScrollCard":
                            case "iconScrollCard":
                            case "feedScrollCard":
                            case "imageTextScrollCard":
                            case "colorfulFatScrollCard":
                            case "linkCard":
                            case "apkScrollCardWithBackground":
                            case "imageScrollCard":
                            case "apkScrollCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.Others);
                            case "gridCard":
                            case "iconButtonGridCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.GridLink);
                            case "imageTextGridCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.ImageTextGrid);
                            case "iconLongTitleGridCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.IconLongTitleGrid);
                            case "iconMiniScrollCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.IconMiniScroll);
                            case "imageScaleCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.ImageScale);
                            case "iconGridCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.IconGrid);
                            case "iconListCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.IconList);
                            case "iconMiniLinkGridCard":
                            case "iconMiniGridCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.IconMiniGrid);
                            case "productTimelineListCard": return ProductTimelineListCardModel.FromJson(json);
                            case "sortSelectCard": return SortSelectCardModel.FromJson(json);
                            case "capsuleListCard": return CapsuleListCardModel.FromJson(json);
                            case "headCard":
                            case "imageCarouselCard_1":
                            case "imageCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.Image);
                            case "configCard":
                                return json.TryGetPropertyValue("url", out JsonNode url) && url.ToString().Length >= 5
                                    ? IndexPageHasEntitiesModel.FromJson(json, EntityType.IconLink)
                                    : null;
                            case "iconLinkGridCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.IconLink);
                            case "feedGroupListCard":
                            case "apkListCard":
                            case "textLinkListCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.TextLinks);
                            case "feedListCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.FeedList);
                            case "listCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.List);
                            case "colorfulScrollCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.ColorfulScroll);
                            case "textCard":
                            case "messageCard": return IndexPageMessageCardModel.FromJson(json);
                            case "refreshCard": return IndexPageOperationCardModel.FromJson(json, OperationType.Refresh);
                            case "unLoginCard": return IndexPageOperationCardModel.FromJson(json, OperationType.Login);
                            case "titleCard": return IndexPageOperationCardModel.FromJson(json, OperationType.ShowTitle);
                            case "iconTabLinkGridCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.TabLink);
                            case "selectorLinkCard": return SelectorLinkCardModel.FromJson(json);
                            default: return null;
                        }
                    }
                    return null;
            }
        }

        public static Entity ParseNested(string entityType, JsonObject json)
            => entityType switch
            {
                "feed" => FeedModel.FromJson(json),
                "user" => UserModel.FromJson(json),
                "collection" => CollectionModel.FromJson(json),
                _ => IndexPageModel.FromJson(json),
            };
    }
}
