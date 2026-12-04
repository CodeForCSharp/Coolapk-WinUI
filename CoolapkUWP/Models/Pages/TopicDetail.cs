using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Images;
using CoolapkUWP.Models.Users;
using CoolapkUWP.Services;
using Microsoft.UI.Xaml;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Windows.ApplicationModel.Resources;

namespace CoolapkUWP.Models.Pages
{
    internal partial class TopicDetail : FeedListDetailBase, IHasSubtitle, ICanFollow
    {
        public int ID { get; private set; }

        public string Url { get; private set; }
        public string Title { get; private set; }
        public string HotNum { get; private set; }
        public string SubTitle { get; private set; }
        public string FollowNum { get; private set; }
        public string CommentNum { get; private set; }
        public string Description { get; private set; }

        public ImageModel Logo { get; private set; }

        public ImageModel Pic => Logo;

        public UserModel Creator { get; private set; }

        public string CreatorUrl => Creator?.Url;

        public string CreatorLine { get; private set; }

        public string StatLine { get; private set; }

        public string IntroText { get; private set; }

        public string ScoreText { get; private set; }

        public List<bool> StarStates { get; private set; } = new List<bool>();

        public List<TopicStarBar> StarBars { get; private set; } = new List<TopicStarBar>();

        public string RatingCountText { get; private set; }

        public string DetailRatingSummary { get; private set; }

        public string SelectedTabName { get; private set; }

        public List<ProductTab> Tabs { get; private set; } = new List<ProductTab>();

        public List<UserModel> FollowUsers { get; private set; } = new List<UserModel>();

        public List<UserModel> RecentFollowers { get; private set; } = new List<UserModel>();

        public bool ShowStatLine => !string.IsNullOrEmpty(StatLine);

        public bool ShowCreator => Creator != null;

        public bool ShowFollowers => !ShowCreator && (RecentFollowers.Count > 0 || !string.IsNullOrEmpty(FollowNum));

        public bool ShowRecentFollowerAvatars => RecentFollowers.Count > 0;

        public bool ShowIntro => !string.IsNullOrEmpty(IntroText);

        public bool ShowRatingCard { get; private set; }

        public bool HasDetailStats => !string.IsNullOrEmpty(DetailRatingSummary);

        internal TopicDetail(TopicDetailDto dto) : base(dto)
        {
            ID = dto.Id;
            Url = dto.Url;
            Title = dto.Title;
            Followed = dto.UserAction?.Follow == 1;

            ResourceLoader loader = ResourceLoader.GetForViewIndependentUse("FeedListPage");

            if (!string.IsNullOrEmpty(dto.HotNumTxt))
            {
                HotNum = $"{dto.HotNumTxt}{loader.GetString("HotNum")}";
            }

            if (!string.IsNullOrEmpty(dto.FollownumTxt))
            {
                FollowNum = $"{dto.FollownumTxt}{loader.GetString("Follow")}";
            }

            if (!string.IsNullOrEmpty(dto.CommentnumTxt))
            {
                CommentNum = $"{dto.CommentnumTxt}{loader.GetString("CommentNum")}";
            }

            StatLine = string.Join(" ", new[] { HotNum, CommentNum }.Where(s => !string.IsNullOrEmpty(s)));

            if (!string.IsNullOrEmpty(dto.Description))
            {
                Description = dto.Description;
            }

            if (dto.Intro != null && Description != dto.Intro)
            {
                SubTitle = dto.Intro;
            }

            IntroText = !string.IsNullOrEmpty(dto.Intro) ? dto.Intro : dto.Description;

            if (!string.IsNullOrEmpty(dto.Logo))
            {
                Logo = new ImageModel(dto.Logo, ImageType.Icon);
            }

            if (dto.HiddenCreator != 1 && dto.Creator?.UserInfo != null)
            {
                Creator = new UserModel(dto.Creator.UserInfo);
                CreatorLine = !string.IsNullOrEmpty(FollowNum)
                    ? $"{Creator.UserName} 创建 | {FollowNum}"
                    : $"{Creator.UserName} 创建";
            }

            if (dto.RecentFollowList != null && dto.RecentFollowList.Count > 0)
            {
                FollowUsers = dto.RecentFollowList
                    .Where(x => x.UserInfo != null)
                    .Select(x => new UserModel(x.UserInfo))
                    .ToList();
                RecentFollowers = FollowUsers.Take(3).ToList();
            }

            double score = dto.StarAverageScore > 0 ? dto.StarAverageScore : dto.RatingAverageScore;
            int totalRatings = dto.StarTotalCount;
            bool allowRate = dto.AllowRate == 1 || dto.OpenRate == 1;
            ShowRatingCard = allowRate || score > 0 || totalRatings > 0;

            if (ShowRatingCard)
            {
                ScoreText = score > 0 ? score.ToString("0.0") : "--";
                int litStars = score > 0 ? Math.Max(0, Math.Min(5, (int)Math.Round(score / 2.0))) : 0;
                for (int i = 0; i < 5; i++)
                {
                    StarStates.Add(i < litStars);
                }

                int[] counts = new[]
                {
                    dto.Star5Count,
                    dto.Star4Count,
                    dto.Star3Count,
                    dto.Star2Count,
                    dto.Star1Count
                };
                int maxCount = Math.Max(1, counts.Max());
                for (int i = 0; i < 5; i++)
                {
                    StarBars.Add(new TopicStarBar($"{5 - i}星", counts[i], maxCount));
                }

                RatingCountText = totalRatings > 0 ? $"{totalRatings}用户点评" : "暂无用户点评";

                List<string> stats = new List<string>();
                if (dto.Recent7DaysStarTotalCount > 0)
                {
                    stats.Add($"近7天评分 {dto.Recent7DaysStarAverageScore:0.0}（{dto.Recent7DaysStarTotalCount}人）");
                }
                if (dto.Recent30DaysStarTotalCount > 0)
                {
                    stats.Add($"近30天评分 {dto.Recent30DaysStarAverageScore:0.0}（{dto.Recent30DaysStarTotalCount}人）");
                }
                if (!string.IsNullOrEmpty(dto.Recent30DaysGoodsPercent))
                {
                    stats.Add($"近30天好评率 {dto.Recent30DaysGoodsPercent}%");
                }
                DetailRatingSummary = string.Join("\n", stats);
            }

            OnFollowChanged();
        }

        public static TopicDetail FromJson(JsonObject json)
        {
            TopicDetail detail = new TopicDetail(DtoJson.Deserialize<TopicDetailDto>(json));
            detail.Tabs = ReadTabs(json, out string selected);
            detail.SelectedTabName = selected;
            return detail;
        }

        protected override void OnFollowChanged()
        {
            ResourceLoader loader = ResourceLoader.GetForViewIndependentUse("FeedListPage");
            FollowStatus = Followed ? loader.GetString("Unfollow") : loader.GetString("Follow");
            FollowGlyph = Followed ? "\uE8FB" : "\uE710";
        }

        public Task ChangeFollow() => FeedActionsService.ChangeTopicFollowAsync(this);

        public override string ToString() => $"{Title} - {Description}";
    }

    /// <summary>
    /// 话题评分卡片里的星级分布条（5星到1星）。用星号列宽避开 ProgressBar 在列表头中的布局循环。
    /// </summary>
    public class TopicStarBar
    {
        public string Label { get; }

        public int Count { get; }

        public string CountText { get; }

        public GridLength FillLength { get; }

        public GridLength RestLength { get; }

        public TopicStarBar(string label, int count, int maxCount)
        {
            Label = label;
            Count = count;
            CountText = count.ToString();

            if (count <= 0 || maxCount <= 0)
            {
                FillLength = new GridLength(0, GridUnitType.Star);
                RestLength = new GridLength(100, GridUnitType.Star);
            }
            else
            {
                double percent = Math.Max(4.0, Math.Min(100.0, count * 100.0 / maxCount));
                FillLength = new GridLength(percent, GridUnitType.Star);
                RestLength = new GridLength(Math.Max(0.001, 100.0 - percent), GridUnitType.Star);
            }
        }
    }
}
