using CoolapkUWP.Models;
using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Models.Pages;
using CoolapkUWP.Models.Users;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace CoolapkUWP.Controls.DataTemplates
{
    public sealed partial class CardTemplateSelector : DataTemplateSelector
    {
        public DataTemplate Feed { get; set; }
        public DataTemplate FeedCover { get; set; }
        public DataTemplate User { get; set; }
        public DataTemplate Product { get; set; }
        public DataTemplate List { get; set; }
        public DataTemplate Images { get; set; }
        public DataTemplate Others { get; set; }
        public DataTemplate FeedReply { get; set; }
        public DataTemplate IconLinks { get; set; }
        public DataTemplate LoginCard { get; set; }
        public DataTemplate TitleCard { get; set; }
        public DataTemplate CommentMe { get; set; }
        public DataTemplate LikeNotify { get; set; }
        public DataTemplate AtCommentMe { get; set; }
        public DataTemplate RefreshCard { get; set; }
        public DataTemplate MessageCard { get; set; }
        public DataTemplate TextCard { get; set; }
        public DataTemplate SubtitleList { get; set; }
        public DataTemplate MessageNotify { get; set; }
        public DataTemplate Rating { get; set; }
        public DataTemplate GridScrollCard { get; set; }
        public DataTemplate ImageTextGridCard { get; set; }
        public DataTemplate ImageTextScrollCard { get; set; }
        public DataTemplate IconLongTitleGridCard { get; set; }
        public DataTemplate IconGridCard { get; set; }
        public DataTemplate IconListCard { get; set; }
        public DataTemplate FeedListCard { get; set; }
        public DataTemplate ListCard { get; set; }
        public DataTemplate ColorfulScrollCard { get; set; }
        public DataTemplate IconMiniGridCard { get; set; }
        public DataTemplate IconMiniScrollCard { get; set; }
        public DataTemplate ImageScaleCard { get; set; }
        public DataTemplate SelectorLinkCard { get; set; }
        public DataTemplate ArticleNewsSingle { get; set; }
        public DataTemplate ArticleNewsMulti { get; set; }
        public DataTemplate ProductTimelineListCard { get; set; }
        public DataTemplate SortSelectCard { get; set; }
        public DataTemplate CapsuleListCard { get; set; }
        public DataTemplate LiveTopic { get; set; }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            if (item is ArticleNewsModel articleNews) { return articleNews.IsMultiPic ? ArticleNewsMulti : ArticleNewsSingle; }
            else if (item is FeedModel feed) { return feed.IsFeedCover && FeedCover != null ? FeedCover : feed.IsRatingFeed ? Rating : Feed; }
            else if (item is UserModel) { return User; }
            else if (item is IStarRating && Product != null) { return Product; }
            else if (item is FeedReplyModel) { return FeedReply; }
            else if (item is LiveTopicModel) { return LiveTopic; }
            else if (item is IndexPageMessageCardModel msgCard) { return msgCard.IsTextCard && !msgCard.ShowEntities && TextCard != null ? TextCard : MessageCard; }
            else if (item is ImageTextGridCardModel) { return ImageTextGridCard ?? GridScrollCard; }
            else if (item is IconLongTitleGridCardModel) { return IconLongTitleGridCard; }
            else if (item is IconGridCardModel) { return IconGridCard; }
            else if (item is IconListCardModel) { return IconListCard; }
            else if (item is FeedListCardModel) { return FeedListCard; }
            else if (item is ListCardModel) { return ListCard; }
            else if (item is ColorfulScrollCardModel) { return ColorfulScrollCard; }
            else if (item is IconMiniGridCardModel) { return IconMiniGridCard; }
            else if (item is IconMiniScrollCardModel) { return IconMiniScrollCard; }
            else if (item is ImageScaleCardModel) { return ImageScaleCard; }
            else if (item is SelectorLinkCardModel) { return SelectorLinkCard; }
            else if (item is ProductTimelineListCardModel) { return ProductTimelineListCard; }
            else if (item is SortSelectCardModel) { return SortSelectCard; }
            else if (item is CapsuleListCardModel) { return CapsuleListCard; }
            else if (item is IndexPageHasEntitiesModel IndexPageHasEntitiesModel)
            {
                switch (IndexPageHasEntitiesModel.EntitiesType)
                {
                    case EntityType.Image: return Images;
                    case EntityType.IconLink: return IconLinks;
                    case EntityType.GridLink: return GridScrollCard;
                    case EntityType.Others:
                    default: return ImageTextScrollCard;
                }
            }
            else if (item is IndexPageOperationCardModel IndexPageOperationCardModel)
            {
                switch (IndexPageOperationCardModel.OperationType)
                {
                    case OperationType.Refresh: return RefreshCard;
                    case OperationType.Login: return LoginCard;
                    case OperationType.ShowTitle: return TitleCard;
                    default: return Others;
                }
            }
            else if (item is LikeNotificationModel) { return LikeNotify; }
            else if (item is SimpleNotificationModel) { return CommentMe; }
            else if (item is MessageNotificationModel) { return MessageNotify; }
            else if (item is AtCommentMeNotificationModel) { return AtCommentMe; }
            else if (item is IHasDescription) { return List; }
            else if (item is IHasSubtitle) { return SubtitleList; }
            else { return Others; }
        }
    }

    public sealed partial class DetailTemplateSelector : DataTemplateSelector
    {
        public DataTemplate Others { get; set; }
        public DataTemplate DyhDetail { get; set; }
        public DataTemplate UserDetail { get; set; }
        public DataTemplate TopicDetail { get; set; }
        public DataTemplate ProductDetail { get; set; }
        public DataTemplate CollectionDetail { get; set; }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            if (item is DyhDetail) { return DyhDetail; }
            if (item is UserDetail) { return UserDetail; }
            if (item is TopicDetail) { return TopicDetail; }
            if (item is ProductDetail) { return ProductDetail; }
            if (item is CollectionDetail) { return CollectionDetail; }
            return Others;
        }
    }

    public sealed partial class ItemTemplateSelector : DataTemplateSelector
    {
        public DataTemplate Feed { get; set; }
        public DataTemplate User { get; set; }
        public DataTemplate Product { get; set; }
        public DataTemplate List { get; set; }
        public DataTemplate Link { get; set; }
        public DataTemplate Empty { get; set; }
        public DataTemplate IconLink { get; set; }
        public DataTemplate MiniUser { get; set; }
        public DataTemplate FeedReply { get; set; }
        public DataTemplate ImageText { get; set; }
        public DataTemplate MiniIconLink { get; set; }
        public DataTemplate SubtitleList { get; set; }
        public DataTemplate FeedImageText { get; set; }
        public DataTemplate SquareLinkCard { get; set; }
        public DataTemplate Rating { get; set; }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            if (item is UserModel user)
            {
                return EntityPresentationMapper.GetLayout(user) == EntityLayout.Mini ? MiniUser : User;
            }
            else if (item is SourceFeedModel feed)
            {
                if (feed.IsRatingFeed) { return Rating; }
                return EntityPresentationMapper.GetLayout(feed) == EntityLayout.FeedImageText ? FeedImageText : Feed;
            }
            else if (item is CollectionModel collection)
            {
                return EntityPresentationMapper.GetLayout(collection) == EntityLayout.Mini ? MiniIconLink : List;
            }
            else if (item is FeedReplyModel) { return FeedReply; }
            else if (item is IStarRating && Product != null) { return Product; }
            else if (item is IndexPageModel indexPage)
            {
                switch (EntityPresentationMapper.GetKind(indexPage))
                {
                    case EntityKind.Icon:
                        return EntityPresentationMapper.GetLayout(indexPage) switch
                        {
                            EntityLayout.SquareLink => SquareLinkCard,
                            EntityLayout.List => List,
                            _ => IconLink,
                        };
                    case EntityKind.Link: return Link;
                    case EntityKind.ImageText: return ImageText;
                    default: return Empty;
                }
            }
            else
            {
                return item is IHasDescription ? List : item is IHasSubtitle ? SubtitleList : Empty;
            }
        }
    }

    public sealed partial class IconListItemSelector : DataTemplateSelector
    {
        public DataTemplate Feed { get; set; }
        public DataTemplate User { get; set; }
        public DataTemplate Product { get; set; }
        public DataTemplate List { get; set; }
        public DataTemplate Icon { get; set; }
        public DataTemplate Rating { get; set; }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            if (item is FeedModel feed)
            {
                return feed.IsRatingFeed ? Rating : Feed;
            }
            else if (item is UserModel) { return User; }
            else if (item is IStarRating && Product != null) { return Product; }
            else if (item is CollectionModel) { return List; }
            return Icon;
        }

        protected override DataTemplate SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
    }

    public sealed partial class IconGridItemSelector : DataTemplateSelector
    {
        public DataTemplate Icon { get; set; }
        public DataTemplate User { get; set; }
        public DataTemplate Product { get; set; }
        public DataTemplate Subtitle { get; set; }
        public DataTemplate Description { get; set; }
        public DataTemplate Empty { get; set; }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            if (item is UserModel) { return User; }
            if (item is IStarRating && Product != null) { return Product; }
            if (item is CollectionModel) { return Subtitle ?? Description ?? Empty; }
            if (item is IndexPageModel) { return Icon; }
            if (item is IHasSubtitle && Subtitle != null) { return Subtitle; }
            if (item is IHasDescription && Description != null) { return Description; }
            return Empty;
        }

        protected override DataTemplate SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
    }

    public sealed partial class GridItemTemplateSelector : DataTemplateSelector
    {
        public DataTemplate User { get; set; }
        public DataTemplate FeedImageText { get; set; }
        public DataTemplate Product { get; set; }
        public DataTemplate IconLink { get; set; }
        public DataTemplate Link { get; set; }
        public DataTemplate ImageText { get; set; }
        public DataTemplate SquareLinkCard { get; set; }
        public DataTemplate Subtitle { get; set; }
        public DataTemplate Description { get; set; }
        public DataTemplate Empty { get; set; }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            if (item is UserModel) { return User; }
            else if (item is SourceFeedModel) { return FeedImageText; }
            else if (item is IStarRating && Product != null) { return Product; }
            else if (item is CollectionModel) { return Subtitle ?? Description ?? Empty; }
            else if (item is IndexPageModel indexPage)
            {
                switch (EntityPresentationMapper.GetKind(indexPage))
                {
                    case EntityKind.Icon:
                        return EntityPresentationMapper.GetLayout(indexPage) == EntityLayout.SquareLink
                            ? SquareLinkCard
                            : IconLink;
                    case EntityKind.Link: return Link;
                    case EntityKind.ImageText: return ImageText;
                    default: return IconLink;
                }
            }
            else if (item is IHasSubtitle && Subtitle != null) { return Subtitle; }
            else if (item is IHasDescription && Description != null) { return Description; }
            else { return Empty; }
        }

        protected override DataTemplate SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
    }

    public sealed partial class ImageTextGridItemSelector : DataTemplateSelector
    {
        public DataTemplate ImageText { get; set; }
        public DataTemplate FeedImageText { get; set; }
        public DataTemplate Empty { get; set; }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            if (item is SourceFeedModel) { return FeedImageText; }
            if (item is IndexPageModel) { return ImageText; }
            return Empty;
        }

        protected override DataTemplate SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
    }

    public sealed partial class FeedListItemSelector : DataTemplateSelector
    {
        public DataTemplate Feed { get; set; }
        public DataTemplate Rating { get; set; }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            return item is FeedModel feed && feed.IsRatingFeed ? Rating : Feed;
        }

        protected override DataTemplate SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
    }

    public sealed partial class ProfileCardTemplateSelector : DataTemplateSelector
    {
        public DataTemplate Others { get; set; }
        public DataTemplate TitleCard { get; set; }
        public DataTemplate TextLinkList { get; set; }
        public DataTemplate ImageTextScrollCard { get; set; }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            if (item is IndexPageHasEntitiesModel IndexPageHasEntitiesModel)
            {
                switch (IndexPageHasEntitiesModel.EntitiesType)
                {
                    case EntityType.TextLinks: return TextLinkList;
                    default: return ImageTextScrollCard;
                }
            }
            else if (item is IndexPageOperationCardModel IndexPageOperationCardModel)
            {
                switch (IndexPageOperationCardModel.OperationType)
                {
                    case OperationType.ShowTitle: return TitleCard;
                    default: return Others;
                }
            }
            else { return Others; }
        }

        protected override DataTemplate SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
    }

    public sealed partial class ProfileItemTemplateSelector : DataTemplateSelector
    {
        public DataTemplate Empty { get; set; }
        public DataTemplate History { get; set; }
        public DataTemplate IconLink { get; set; }
        public DataTemplate TextLink { get; set; }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            if (item is CollectionModel)
            {
                return History;
            }
            else if (item is IndexPageModel indexPage)
            {
                switch (EntityPresentationMapper.GetKind(indexPage))
                {
                    case EntityKind.Icon: return IconLink;
                    case EntityKind.TextLink: return TextLink;
                    case EntityKind.History: return History;
                    default: return Empty;
                }
            }
            else { return Empty; }
        }

        protected override DataTemplate SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
    }

    public sealed partial class SearchTemplateSelector : DataTemplateSelector
    {
        public DataTemplate App { get; set; }
        public DataTemplate SearchWord { get; set; }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            return item is AppModel ? App : SearchWord;
        }

        protected override DataTemplate SelectTemplateCore(object item, DependencyObject container) => SelectTemplateCore(item);
    }
}
