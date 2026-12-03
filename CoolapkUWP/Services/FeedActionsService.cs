using CoolapkUWP.Data;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Models.Pages;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    /// <summary>
    /// 动态/评论/详情卡片的关注与点赞等网络操作。
    /// </summary>
    internal static class FeedActionsService
    {
        internal static Task ChangeLikeAsync(ICanLike target) => target switch
        {
            FeedModelBase feed => ChangeFeedLikeAsync(feed),
            FeedReplyModel reply => ChangeReplyLikeAsync(reply),
            CollectionDetail collection => ChangeCollectionLikeAsync(collection),
            _ => Task.CompletedTask
        };

        internal static Task ChangeFollowAsync(ICanFollow target) => target switch
        {
            FeedModelBase feed => ChangeFeedFollowAsync(feed),
            TopicDetail topic => ChangeTopicFollowAsync(topic),
            DyhDetail dyh => ChangeDyhFollowAsync(dyh),
            UserDetail user => ChangeUserFollowAsync(user),
            CollectionDetail collection => ChangeCollectionFollowAsync(collection),
            ProductDetail product => ChangeProductFollowAsync(product),
            _ => Task.CompletedTask
        };

        internal static async Task ChangeFeedLikeAsync(FeedModelBase detail)
        {
            (bool isSucceed, JsonNode result) = await PostLikeAsync(detail.ID.ToString(), !detail.Liked, isReply: false);
            if (!isSucceed) { return; }
            detail.Liked = !detail.Liked;
            if (result.AsObject().TryGetPropertyValue("count", out JsonNode count))
            {
                detail.LikeNum = count.ToInt32Safe();
            }
        }

        private static async Task<(bool isSucceed, JsonNode result)> PostLikeAsync(string id, bool like, bool isReply)
        {
            using (FormUrlEncodedContent content = new FormUrlEncodedContent(new Dictionary<string, string> { ["trace"] = string.Empty }))
            {
                ApiResult<JsonNode> result = isReply
                    ? await AppServices.Feeds.SetReplyLikeAsync(id, like, content)
                    : await AppServices.Feeds.SetFeedLikeAsync(id, like, content);
                result.NotifyServerMessage();
                return (result.IsSuccess, result.Data);
            }
        }

        internal static async Task ChangeFeedFollowAsync(FeedModelBase detail)
        {
            (bool isSucceed, _) = await AppServices.Users.SetFollowAsync(detail.UID.ToString(), !detail.Followed);
            if (!isSucceed) { return; }

            detail.Followed = !detail.Followed;
        }

        internal static async Task ChangeReplyLikeAsync(FeedReplyModel reply)
        {
            (bool isSucceed, JsonNode result) = await PostLikeAsync(reply.ID.ToString(), !reply.Liked, isReply: true);
            if (!isSucceed) { return; }
            reply.Liked = !reply.Liked;
            if (result.ToInt32Safe() is int likenum && likenum >= 0)
            {
                reply.LikeNum = likenum;
            }
        }

        internal static async Task ChangeTopicFollowAsync(TopicDetail detail)
        {
            if (await ChangeTopicFollowByTitleAsync(detail.Title, detail.Followed))
            {
                detail.Followed = !detail.Followed;
            }
        }

        internal static async Task<bool> ChangeTopicFollowByTitleAsync(string title, bool currentlyFollowed)
        {
            if (string.IsNullOrEmpty(title)) { return false; }

            (bool isSucceed, _) = await AppServices.Discovery.SetTopicFollowAsync(title, !currentlyFollowed);
            return isSucceed;
        }

        internal static async Task ChangeDyhFollowAsync(DyhDetail detail)
        {
            (bool isSucceed, JsonNode result) = await AppServices.Discovery.SetDyhFollowAsync(detail.ID.ToString(), !detail.Followed);
            if (!isSucceed) { return; }

            detail.Followed = !detail.Followed;
            if (result.ToInt32Safe() is int follownum && follownum >= 0)
            {
                detail.SetFollowNum(follownum);
            }
        }

        internal static async Task ChangeUserFollowAsync(UserDetail detail)
        {
            (bool isSucceed, _) = await AppServices.Users.SetFollowAsync(detail.UID.ToString(), !detail.Followed);
            if (!isSucceed) { return; }

            detail.Followed = !detail.Followed;
        }

        internal static async Task ChangeCollectionLikeAsync(CollectionDetail detail)
        {
            (bool isSucceed, JsonNode result) = await AppServices.Discovery.SetCollectionLikeAsync(detail.ID.ToString(), !detail.Liked);
            if (!isSucceed) { return; }
            detail.Liked = !detail.Liked;
            if (result.ToInt32Safe() is int likenum && likenum >= 0)
            {
                detail.LikeNum = likenum;
            }
        }

        internal static async Task ChangeCollectionFollowAsync(CollectionDetail detail)
        {
            (bool isSucceed, JsonNode result) = await AppServices.Discovery.SetCollectionFollowAsync(detail.ID.ToString(), !detail.Followed);
            if (!isSucceed) { return; }
            detail.Followed = !detail.Followed;
            if (result.ToInt32Safe() is int follownum && follownum >= 0)
            {
                detail.SetFollowNum(follownum);
            }
        }

        internal static async Task ChangeProductFollowAsync(ProductDetail detail)
        {
            if (await ChangeProductFollowByIdAsync(detail.ID, detail.Followed))
            {
                detail.Followed = !detail.Followed;
            }
        }

        internal static async Task<bool> ChangeProductFollowByIdAsync(int id, bool currentlyFollowed)
        {
            if (id <= 0) { return false; }

            using (MultipartFormDataContent content = new MultipartFormDataContent())
            {
                using (StringContent idContent = new StringContent(id.ToString()))
                using (StringContent status = new StringContent(currentlyFollowed ? "0" : "1"))
                {
                    content.Add(idContent, "id");
                    content.Add(status, "status");
                    ApiResult<JsonNode> result = await AppServices.Discovery.SetProductFollowAsync(content);
                    result.NotifyServerMessage();
                    return result.IsSuccess;
                }
            }
        }
    }
}
