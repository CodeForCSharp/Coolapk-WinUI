using CoolapkUWP.Models;

namespace CoolapkUWP.Controls.DataTemplates
{
    /// <summary>
    /// 实体渲染变体：由父卡片模板（entityForward）决定，表示"紧凑/特殊排版"。
    /// </summary>
    internal enum EntityLayout
    {
        Default,
        Mini,
        FeedImageText,
        SquareLink,
        List,
    }

    /// <summary>
    /// 实体语义种类：由 wire entityType 决定，供模板选择器分发。
    /// </summary>
    internal enum EntityKind
    {
        Unknown = 0,
        Icon,
        Link,
        ImageText,
        TextLink,
        History,
    }

    /// <summary>
    /// 展示层模板映射器：将纯领域实体 <see cref="Entity"/> 映射为 UI 模板所需的种类与布局变体。
    /// </summary>
    internal static class EntityPresentationMapper
    {
        public static EntityLayout GetLayout(Entity entity)
            => entity == null ? EntityLayout.Default : ResolveLayout(entity.EntityType, entity.EntityForward);

        public static EntityKind GetKind(Entity entity)
            => entity == null ? EntityKind.Unknown : ResolveKind(entity.EntityType);

        private static EntityLayout ResolveLayout(string entityType, string entityForward)
        {
            switch (entityType)
            {
                case "user":
                    return entityForward is "iconScrollCard" or "iconGridCard" or "gridCard" or "iconButtonGridCard" or "imageTextGridCard"
                        ? EntityLayout.Mini
                        : EntityLayout.Default;
                case "collection":
                    return entityForward == "iconMiniGridCard" ? EntityLayout.Mini : EntityLayout.Default;
                case "feed":
                    return entityForward is "imageTextScrollCard" or "imageTextGridCard" or "gridCard"
                        ? EntityLayout.FeedImageText
                        : EntityLayout.Default;
                case "imageSquare":
                case "icon":
                case "iconMiniLink":
                case "recentHistory":
                case "iconMini":
                case "IconLink":
                case "dyh":
                case "apk":
                case "appForum":
                case "picCategory":
                case "product":
                case "entity":
                case "topic":
                    return entityForward switch
                    {
                        "imageSquareScrollCard" => EntityLayout.SquareLink,
                        "apkListCard" or "feedListCard" => EntityLayout.List,
                        _ => EntityLayout.Default,
                    };
                default:
                    return EntityLayout.Default;
            }
        }

        private static EntityKind ResolveKind(string entityType)
        {
            switch (entityType)
            {
                case "iconButton":
                case "link":
                    return EntityKind.Link;
                case "imageText":
                    return EntityKind.ImageText;
                case "textLink":
                    return EntityKind.TextLink;
                case "history":
                    return EntityKind.History;
                case "imageSquare":
                case "icon":
                case "iconMiniLink":
                case "recentHistory":
                case "iconMini":
                case "IconLink":
                case "dyh":
                case "apk":
                case "appForum":
                case "picCategory":
                case "product":
                case "entity":
                case "topic":
                    return EntityKind.Icon;
                default:
                    return EntityKind.Unknown;
            }
        }
    }
}
