using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Images;
using CoolapkUWP.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Text.Json.Nodes;
using Windows.ApplicationModel.Resources;
using Windows.UI;

namespace CoolapkUWP.Models.Users
{
    [INotifyPropertyChanged]
    public partial class UserModel : Entity, IUserModel, IHasSubtitle, ICanFollow, IRankable
    {
        private static readonly Color Rank1Color = Color.FromArgb(0xFF, 0xE5, 0x39, 0x35);
        private static readonly Color Rank2Color = Color.FromArgb(0xFF, 0xFF, 0x8A, 0x00);
        private static readonly Color Rank3Color = Color.FromArgb(0xFF, 0xF5, 0xB0, 0x14);
        private static readonly Color TransparentColor = Color.FromArgb(0, 0, 0, 0);

        private readonly int fansNum;
        int IUserModel.FansNum => fansNum;

        private readonly int followNum;
        int IUserModel.FollowNum => followNum;

        int ICanFollow.ID => UID;

        public int UID { get; private set; }
        public int Level { get; private set; }
        public int Status { get; private set; }
        public int RegDate { get; private set; }
        public int Experience { get; private set; }
        public int BlockStatus { get; private set; }
        public int VerifyStatus { get; private set; }

        [ObservableProperty]
        public partial bool Followed { get; set; }

        [ObservableProperty]
        public partial string FollowStatus { get; set; }

        public string Bio { get; private set; }
        public string FansNum { get; private set; }
        public string UserName { get; private set; }
        public string SubTitle { get; private set; }
        public string LoginTime { get; private set; }
        public string FollowNum { get; private set; }
        public string Description { get; private set; }

        public ImageModel Cover { get; private set; }
        public ImageModel UserAvatar { get; private set; }

        public string Url => $"/u/{UID}";
        public string Title => UserName;
        public bool ShowLevel => Level > 0;
        public string LevelText => $"Lv.{Level}";
        public bool IsVerified => VerifyStatus == 1;

        public int Rank { get; set; }
        public bool HasRank => Rank > 0;
        public bool IsTopThreeRank => Rank is >= 1 and <= 3;
        public bool IsPlainRank => Rank > 3;
        public string RankText => Rank > 0 ? Rank.ToString() : string.Empty;
        public Color RankBadgeColor => Rank switch
        {
            1 => Rank1Color,
            2 => Rank2Color,
            3 => Rank3Color,
            _ => TransparentColor,
        };

        public bool ShowFollowButton => UID > 0 && UID.ToString() != AppServices.Settings.Get<string>(SettingKeys.Uid);
        public bool ShowBio => !HasRank && !string.IsNullOrEmpty(Bio);
        public string LoginTimeDisplay => HasRank ? string.Empty : LoginTime;

        public ImageModel Pic => UserAvatar;

        public UserModel(UserDto dto) : base(dto)
        {
            if (dto == null) { return; }

            UID = dto.Uid;
            Bio = dto.Bio;
            VerifyStatus = dto.VerifyStatus;
            Followed = dto.UserAction?.Follow == 1;

            ResourceLoader loader = ResourceLoader.GetForViewIndependentUse("FeedListPage");
            FollowStatus = Followed ? loader.GetString("Unfollow") : loader.GetString("Follow");

            if (dto.Fans != null)
            {
                fansNum = dto.Fans.Value;
                FansNum = $"{fansNum}{loader.GetString("Fan")}";
            }

            Level = dto.Level;

            if (dto.Cover != null)
            {
                Cover = new ImageModel(dto.Cover, ImageType.OriginImage);
            }

            Status = dto.Status;
            RegDate = dto.Regdate;
            UserName = dto.Username;

            if (dto.Logintime != null)
            {
                LoginTime = $"{dto.Logintime.Value.ConvertUnixTimeStampToReadable()}活跃";
            }

            if (dto.Follow != null)
            {
                followNum = dto.Follow.Value;
                FollowNum = $"{followNum}{loader.GetString("Follow")}";
            }

            Experience = dto.Experience;

            if (dto.UserAvatar != null)
            {
                UserAvatar = new ImageModel(dto.UserAvatar, ImageType.BigAvatar);
            }

            BlockStatus = dto.BlockStatus;
        }

        partial void OnFollowedChanged(bool value)
        {
            ResourceLoader loader = ResourceLoader.GetForViewIndependentUse("FeedListPage");
            FollowStatus = value ? loader.GetString("Unfollow") : loader.GetString("Follow");
        }

        public static UserModel FromJson(JsonObject json)
            => new UserModel(DtoJson.Deserialize<UserDto>(json));

        public override string ToString() => $"{Title} - {Description}";
    }
}
