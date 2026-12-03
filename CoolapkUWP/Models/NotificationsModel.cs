using CommunityToolkit.Mvvm.ComponentModel;
using CoolapkUWP.Data.Dtos;

namespace CoolapkUWP.Models
{
    /// <summary>
    /// 通知未读计数纯模型（不包含定时器或网络请求逻辑）。
    /// </summary>
    public partial class NotificationsModel : ObservableObject
    {
        [ObservableProperty]
        public partial int BadgeNum { get; private set; }

        [ObservableProperty]
        public partial int FollowNum { get; private set; }

        [ObservableProperty]
        public partial int MessageNum { get; private set; }

        [ObservableProperty]
        public partial int AtMeNum { get; private set; }

        [ObservableProperty]
        public partial int AtCommentMeNum { get; private set; }

        [ObservableProperty]
        public partial int CommentMeNum { get; private set; }

        [ObservableProperty]
        public partial int FeedLikeNum { get; private set; }

        [ObservableProperty]
        public partial int CloudInstall { get; private set; }

        [ObservableProperty]
        public partial int Notification { get; private set; }

        public void Clear()
        {
            BadgeNum = FollowNum = MessageNum = AtMeNum = AtCommentMeNum = CommentMeNum = FeedLikeNum = CloudInstall = Notification = 0;
        }

        public void Apply(NotificationNumbersDto dto)
        {
            if (dto == null) { return; }

            CloudInstall = dto.CloudInstall;
            Notification = dto.Notification;
            BadgeNum = dto.Badge;
            FollowNum = dto.ContactsFollow;
            MessageNum = dto.Message;
            AtMeNum = dto.Atme;
            AtCommentMeNum = dto.Atcommentme;
            CommentMeNum = dto.Commentme;
            FeedLikeNum = dto.Feedlike;
        }
    }
}
