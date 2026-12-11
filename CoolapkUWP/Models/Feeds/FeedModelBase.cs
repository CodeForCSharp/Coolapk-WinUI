using CoolapkUWP.Common;
using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Images;
using CoolapkUWP.Models.Users;
using CoolapkUWP.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.WinUI.Helpers;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace CoolapkUWP.Models.Feeds
{
    public partial class FeedModelBase : SourceFeedModel, ICanFollow, ICanLike, ICanReply, ICanStar
    {
        [ObservableProperty]
        public partial int LikeNum { get; set; }

        [ObservableProperty]
        public partial int ReplyNum { get; set; }

        [ObservableProperty]
        public partial int StarNum { get; set; }

        public bool Liked
        {
            get => UserAction.Like;
            set
            {
                if (UserAction.Like != value)
                {
                    UserAction.Like = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool Followed
        {
            get => UserAction.FollowAuthor;
            set
            {
                if (UserAction.FollowAuthor != value)
                {
                    UserAction.FollowAuthor = value;
                    OnPropertyChanged();
                }
            }
        }

        [ObservableProperty]
        public partial bool ShowButtons { get; set; } = true;

        int ICanFollow.ID => UID;

        public int ID => EntityID;
        public int UID => UserInfo.UID;
        public int VoteID { get; private set; }
        public int VoteType { get; private set; }
        public int VoteMinSelectNum { get; private set; } = 1;
        public int VoteMaxSelectNum { get; private set; } = 1;
        public int VoteAnonymousStatus { get; private set; }
        public int ShareNum { get; private set; }
        public int ReplyRowsCount { get; private set; }
        public int TotalCommentNum { get; private set; }
        public int QuestionAnswerNum { get; private set; }
        public int QuestionFollowNum { get; private set; }
        public long? VoteEndTimestamp { get; private set; }
        public bool IsVoteEnded { get; private set; }

        [ObservableProperty]
        public partial int TotalVoteNum { get; set; }

        [ObservableProperty]
        public partial bool HasVoted { get; set; }

        [ObservableProperty]
        public partial bool IsVoting { get; set; }

        public bool ShowVoteResult => IsVoteEnded || HasVoted;

        public bool CanSubmitVote => !IsVoteEnded && !HasVoted && !IsVoting && VoteRows.Any(x => x.IsChecked);

        public string VoteMaxSelectText => $"最多选{VoteMaxSelectNum}项";

        public string VoteSummaryText => BuildVoteSummaryText();

        public string VoteFeedSummaryText => TotalCommentNum > 0
            ? $"{TotalVoteNum}人投票 · {TotalCommentNum}个观点"
            : $"{TotalVoteNum}人投票";

        public string VoteButtonText => IsVoteEnded
            ? "投票已结束"
            : HasVoted
                ? "已投票"
                : IsVoting
                    ? "投票中..."
                    : "投票";

        public Brush VoteButtonBackground => (Brush)Application.Current.Resources[CanSubmitVote
            ? "CoolapkAccentBackgroundBrush"
            : "ControlAltFillColorTertiaryBrush"];

        public Brush VoteButtonForeground => (Brush)Application.Current.Resources[CanSubmitVote
            ? "CoolapkOnAccentForegroundBrush"
            : "TextFillColorSecondaryBrush"];

        public bool Stared { get; set; }
        public bool ShowSourceFeed { get; private set; }
        public bool EmptySourceFeed { get; private set; }
        public bool ShowRelationRows { get; private set; }

        [ObservableProperty]
        public partial bool ShowLinkSourceFeed { get; set; }

        public string Info { get; private set; }
        public string VoteTag { get; private set; }
        public string InfoHTML { get; private set; }

        /// <summary>动态来源（如 "头条推荐"），非酷安来源时显示"来自{Fromname}"。</summary>
        public string Fromname { get; private set; }

        /// <summary>是否显示"已编辑"标记（change_count &gt; 0）。</summary>
        public bool IsEdited { get; private set; }

        /// <summary>可绑定的来源文本：" 来自头条推荐"；酷安来源或为空时不显示。</summary>
        public string FromText => !string.IsNullOrEmpty(Fromname) && Fromname != "酷安" ? $" 来自{Fromname}" : string.Empty;

        /// <summary>可绑定的已编辑文本：" 已编辑"。</summary>
        public string EditedText => IsEdited ? " 已编辑" : string.Empty;

        [ObservableProperty]
        public partial string ExtraUrl { get; set; }

        [ObservableProperty]
        public partial string ExtraSubtitle { get; set; }

        public string MediaUrl { get; private set; }
        public string IPLocation { get; private set; }
        public string ExtraTitle { get; private set; }
        public string DeviceTitle { get; private set; }
        public string VoteEndTime { get; private set; }
        public string VoteStartTime { get; private set; }
        public string MediaSubtitle { get; private set; }
        public string EditorTitle { get; private set; }
        public FeedVideoInfo VideoInfo { get; private set; }
        public bool HasVideo => VideoInfo != null;
        public bool ShowMediaLinkCard => !HasVideo && !string.IsNullOrEmpty(MediaUrl);

        public ImageModel ExtraPic { get; private set; }
        public ImageModel MediaPic { get; private set; }
        public SourceFeedModel SourceFeed { get; private set; }

        [ObservableProperty]
        public partial LinkFeedModel LinkSourceFeed { get; private set; }

        public List<VoteItem> VoteRows { get; private set; } = new List<VoteItem>();
        public List<VoteItem> VotePreviewRows { get; private set; } = new List<VoteItem>();
        public List<RelationRowsItem> RelationRows { get; private set; } = new List<RelationRowsItem>();
        public List<SourceFeedReplyModel> ReplyRows { get; private set; } = new List<SourceFeedReplyModel>();

        /// <summary>热评区只展示第一条评论。</summary>
        public SourceFeedReplyModel HotReply => ReplyRows.Count > 0 ? ReplyRows[0] : null;

        public bool HasHotReply => HotReply != null;

        public FeedModelBase(FeedDto dto) : base(dto)
        {
            EditorTitle = dto.EditorTitle;
            LikeNum = dto.Likenum;
            ReplyNum = dto.Replynum;
            StarNum = dto.Favnum;
            ShareNum = dto.Forwardnum;

            Info = !string.IsNullOrEmpty(dto.Info)
                ? dto.Info
                : dto.FeedTypeName;

            InfoHTML = !string.IsNullOrEmpty(dto.InfoHtml)
                ? dto.InfoHtml
                : Dateline;

            Fromname = dto.Fromname;
            IsEdited = dto.ChangeCount > 0;

            if (IsVoteFeed && dto.Vote != null)
            {
                VoteDto vote = dto.Vote;

                VoteID = vote.Id;
                TotalVoteNum = vote.TotalVoteNum;
                TotalCommentNum = vote.TotalCommentNum;
                VoteStartTime = vote.StartTime?.ConvertUnixTimeStampToReadable(null);
                VoteEndTime = vote.EndTime?.ConvertUnixTimeStampToReadable(null);
                VoteEndTimestamp = vote.EndTime;
                VoteType = vote.Type;
                VoteMinSelectNum = Math.Max(1, vote.MinSelectNum);
                VoteMaxSelectNum = Math.Max(VoteMinSelectNum, vote.MaxSelectNum > 0 ? vote.MaxSelectNum : 1);
                VoteAnonymousStatus = vote.AnonymousStatus;
                VoteTag = vote.LinkTag;

                IsVoteEnded = (vote.EndTime is long endTs && endTs > 0 && DateTimeOffset.FromUnixTimeSeconds(endTs) <= DateTimeOffset.Now)
                    || vote.Status == -1;

                HashSet<int> selectedIds = ParseSelectedOptionIds(vote.UserSelectedOption);
                if (vote.Options != null)
                {
                    VoteRows = vote.Options.Select(item => new VoteItem(item, this)).ToList();
                    VotePreviewRows = VoteRows.Take(3).ToList();
                    if (VoteID <= 0 && VoteRows.Count > 0)
                    {
                        VoteID = VoteRows[0].VoteID;
                    }
                    foreach (VoteItem option in VoteRows)
                    {
                        if (selectedIds.Contains(option.ID) || option.IsVoted)
                        {
                            option.IsVoted = true;
                        }
                    }
                }

                HasVoted = vote.UserVoteStatus == 1 || selectedIds.Count > 0 || VoteRows.Any(x => x.IsVoted);
                UpdateVoteOptionsVisualState();
            }

            if (IsQuestionFeed)
            {
                QuestionAnswerNum = dto.QuestionAnswerNum;
                QuestionFollowNum = dto.QuestionFollowNum;
            }

            DeviceTitle = !string.IsNullOrEmpty(dto.DeviceTitle)
                ? dto.DeviceTitle
                : dto.DeviceName;

            IPLocation = dto.IpLocation;

            if (!string.IsNullOrEmpty(dto.ExtraTitle))
            {
                ExtraTitle = dto.ExtraTitle;

                if (dto.ExtraUrl != null)
                {
                    ExtraUrl = dto.ExtraUrl;

                    if (!string.IsNullOrEmpty(dto.ExtraPic))
                    {
                        ExtraPic = new ImageModel(dto.ExtraPic, ImageType.Icon);
                    }
                }
            }

            if (dto.MediaUrl != null)
            {
                MediaUrl = dto.MediaUrl;
                MediaSubtitle = MediaUrl.ValidateAndGetUri() is Uri ExtraUri && ExtraUri != null ? ExtraUri.Host : MediaUrl;

                if (!string.IsNullOrEmpty(dto.MediaPic))
                {
                    MediaPic = new ImageModel(dto.MediaPic, ImageType.Icon);
                }
            }

            VideoInfo = FeedVideoInfo.TryCreate(dto);

            ReplyRowsCount = dto.ReplyRowsCount;

            if (dto.ReplyRows != null)
            {
                ReplyRows = dto.ReplyRows
                    .Select(item => new SourceFeedReplyModel(item))
                    .ToList();
            }

            string location = dto.Location;
            string ttitle = dto.Ttitle;
            string dyhName = dto.DyhName;
            int status = dto.Status;
            int blockStatus = dto.BlockStatus;

            ShowRelationRows =
                (!string.IsNullOrEmpty(location)) |
                (!string.IsNullOrEmpty(ttitle)) |
                (!string.IsNullOrEmpty(dyhName)) |
                (dto.RelationRows is JsonArray relationRows && relationRows.Count > 0) |
                (status == -1) |
                (blockStatus != 0);

            if (ShowRelationRows)
            {
                List<RelationRowsItem> builder = new List<RelationRowsItem>();
                if (!string.IsNullOrEmpty(location))
                {
                    builder.Add(
                        new RelationRowsItem(
                            title: location,
                            icon: "\uE707"));
                }

                if (!string.IsNullOrEmpty(ttitle))
                {
                    builder.Add(
                        new RelationRowsItem(
                            url: dto.Turl,
                            title: ttitle,
                            logo: dto.Tpic,
                            isTopic: true));
                }

                if (EntityType != "article" && !string.IsNullOrEmpty(dyhName))
                {
                    builder.Add(
                        new RelationRowsItem(
                            url: $"/dyh/{dto.DyhId}",
                            title: dyhName));
                }

                if (dto.RelationRows is JsonArray relationRows2)
                {
                    foreach (JsonNode i in relationRows2)
                    {
                        JsonObject item = i.AsObject();
                        string url = (string)item["url"];
                        string entityType = item["entityType"]?.ToString();
                        int.TryParse(item["id"]?.ToString(), out int relationId);
                        bool isProduct = FeedRelationCard.IsProductLink(url, entityType);
                        builder.Add(
                            new RelationRowsItem(
                                url: url,
                                title: (string)item["title"],
                                logo: (string)item["logo"],
                                id: relationId,
                                isProduct: isProduct,
                                isTopic: FeedRelationCard.IsTopicLink(url, entityType),
                                starAverageScore: item["star_average_score"]?.ToString() ?? item["rating_average_score"]?.ToString(),
                                hotNum: item["hot_num_txt"]?.ToString(),
                                commentNum: item["feed_comment_num_txt"]?.ToString()));
                    }
                }

                if (status == -1)
                {
                    builder.Add(
                        new RelationRowsItem(
                            title: "仅自己可见",
                            icon: "\uE727"));
                }

                if (blockStatus != 0)
                {
                    builder.Add(
                        new RelationRowsItem(
                            title: "已折叠",
                            icon: "\uE7BA"));
                }

                ShowRelationRows = builder.Any();
                RelationRows = builder;
            }

            if (!IsQuestionFeed
                && !string.IsNullOrEmpty(dto.SourceId))
            {
                ShowSourceFeed = true;
                if (dto.ForwardSourceFeed is JsonObject forwardSourceFeed)
                {
                    SourceFeed = SourceFeedModel.FromJson(forwardSourceFeed);
                }
                else
                {
                    EmptySourceFeed = true;
                }
            }
        }
        private int _linkSourceFeedLoadState;

        internal bool TryBeginLoadLinkPreview()
            => Interlocked.CompareExchange(ref _linkSourceFeedLoadState, 1, 0) == 0;

        internal void ApplyLinkPreview(string resolvedUrl, string subtitle, LinkFeedModel previewModel, bool showPreview)
        {
            if (!string.IsNullOrEmpty(resolvedUrl))
            {
                ExtraUrl = resolvedUrl;
            }
            ExtraSubtitle = subtitle;
            if (previewModel != null)
            {
                LinkSourceFeed = previewModel;
            }
            ShowLinkSourceFeed = showPreview;
        }

        public void ToggleVoteOption(VoteItem option)
        {
            if (option == null || ShowVoteResult || IsVoting) { return; }

            if (VoteMaxSelectNum <= 1)
            {
                bool next = !option.IsChecked;
                foreach (VoteItem item in VoteRows)
                {
                    item.IsChecked = ReferenceEquals(item, option) && next;
                }
            }
            else if (option.IsChecked)
            {
                option.IsChecked = false;
            }
            else
            {
                int selectedCount = VoteRows.Count(x => x.IsChecked);
                if (selectedCount >= VoteMaxSelectNum)
                {
                    AppServices.ShellStatus.ShowMessage($"最多只能选择 {VoteMaxSelectNum} 项");
                    return;
                }
                option.IsChecked = true;
            }

            NotifyVoteStateChanged();
        }

        public async Task SubmitVoteAsync()
        {
            if (!CanSubmitVote) { return; }

            string uid = AppServices.Settings.Get<string>(SettingKeys.Uid);
            if (string.IsNullOrEmpty(uid))
            {
                AppServices.ShellStatus.ShowMessage("请先登录");
                return;
            }

            List<VoteItem> selected = VoteRows.Where(x => x.IsChecked).ToList();
            if (selected.Count < VoteMinSelectNum)
            {
                AppServices.ShellStatus.ShowMessage($"至少需要选择 {VoteMinSelectNum} 项");
                return;
            }

            int voteId = VoteID > 0 ? VoteID : ID;
            if (voteId <= 0) { return; }

            IsVoting = true;
            NotifyVoteStateChanged();
            try
            {
                List<KeyValuePair<string, string>> form = new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("id", voteId.ToString()),
                    new KeyValuePair<string, string>("anonymous_status", VoteAnonymousStatus.ToString()),
                };
                for (int i = 0; i < selected.Count; i++)
                {
                    form.Add(new KeyValuePair<string, string>($"select_option[{i}]", selected[i].ID.ToString()));
                }

                using FormUrlEncodedContent content = new FormUrlEncodedContent(form);
                ApiResult<JsonNode> result = await AppServices.Feeds.CreateUserVoteAsync(content);
                if (!result.IsSuccess)
                {
                    result.NotifyOnFailure();
                    return;
                }

                TotalVoteNum++;
                foreach (VoteItem item in selected)
                {
                    item.IsChecked = false;
                    item.IsVoted = true;
                    item.SelectNum++;
                }

                HasVoted = true;
                UpdateVoteOptionsVisualState();
                AppServices.ShellStatus.ShowMessage("投票成功");
            }
            finally
            {
                IsVoting = false;
                NotifyVoteStateChanged();
            }
        }

        private void UpdateVoteOptionsVisualState()
        {
            int sum = VoteRows.Sum(x => Math.Max(0, x.SelectNum));
            int denominator = sum > 0 ? sum : TotalVoteNum;
            bool showResult = ShowVoteResult;
            bool showCounts = showResult && (TotalVoteNum == 0 || sum > 0);

            foreach (VoteItem option in VoteRows)
            {
                int percent = denominator > 0
                    ? Math.Max(0, Math.Min(100, (int)Math.Round(option.SelectNum * 100.0 / denominator)))
                    : 0;
                option.Percent = percent;
                option.ShowResult = showResult;
                option.ShowCounts = showCounts;
            }
        }

        private void NotifyVoteStateChanged()
        {
            OnPropertyChanged(nameof(ShowVoteResult));
            OnPropertyChanged(nameof(CanSubmitVote));
            OnPropertyChanged(nameof(VoteSummaryText));
            OnPropertyChanged(nameof(VoteButtonText));
            OnPropertyChanged(nameof(VoteButtonBackground));
            OnPropertyChanged(nameof(VoteButtonForeground));
        }

        private string BuildVoteSummaryText()
        {
            string baseText = $"共{TotalVoteNum}人参与";
            if (VoteEndTimestamp is not long endTs || endTs <= 0)
            {
                return baseText;
            }

            DateTimeOffset end = DateTimeOffset.FromUnixTimeSeconds(endTs).ToLocalTime();
            DateTimeOffset now = DateTimeOffset.Now;
            if (IsVoteEnded || end <= now)
            {
                return $"{baseText} {end:yyyy-MM-dd}已截止";
            }

            TimeSpan remaining = end - now;
            if (remaining.TotalDays >= 1)
            {
                return $"{baseText} 剩余{(int)Math.Ceiling(remaining.TotalDays)}天";
            }
            if (remaining.TotalHours >= 1)
            {
                return $"{baseText} 剩余{(int)Math.Ceiling(remaining.TotalHours)}小时";
            }
            return $"{baseText} 即将截止";
        }

        private static HashSet<int> ParseSelectedOptionIds(JsonNode raw)
        {
            HashSet<int> ids = new HashSet<int>();
            if (raw == null) { return ids; }

            if (raw is JsonArray array)
            {
                foreach (JsonNode item in array)
                {
                    if (item != null && int.TryParse(item.ToString(), out int id))
                    {
                        ids.Add(id);
                    }
                }
                return ids;
            }

            string text = raw.ToString();
            if (string.IsNullOrWhiteSpace(text)) { return ids; }

            foreach (string part in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (int.TryParse(part, out int id))
                {
                    ids.Add(id);
                }
            }
            return ids;
        }
    }

    public partial class VoteItem : ObservableObject
    {
        public int ID { get; set; }
        public int Order { get; set; }
        public int VoteID { get; set; }
        public int Status { get; set; }

        public string Title { get; set; }

        public Color Color { get; set; }

        public FeedModelBase Parent { get; }

        [ObservableProperty]
        public partial int SelectNum { get; set; }

        [ObservableProperty]
        public partial int Percent { get; set; }

        [ObservableProperty]
        public partial bool IsChecked { get; set; }

        [ObservableProperty]
        public partial bool IsVoted { get; set; }

        [ObservableProperty]
        public partial bool ShowResult { get; set; }

        [ObservableProperty]
        public partial bool ShowCounts { get; set; }

        public string VoteCountText => $"{SelectNum}票";

        public string PercentText => $"{Percent}%";

        public GridLength FillLength => new GridLength(Math.Max(0, Percent), GridUnitType.Star);

        public GridLength RestLength => new GridLength(Math.Max(0, 100 - Percent), GridUnitType.Star);

        public bool ShowCheckMark => !ShowResult && IsChecked;

        public bool ShowUncheckedCircle => !ShowResult && !IsChecked;

        public bool ShowVotedTag => ShowResult && IsVoted;

        public Brush ProgressFillBrush => (Brush)Application.Current.Resources[IsVoted
            ? "CoolapkTintedBackgroundBrush"
            : "ControlAltFillColorTertiaryBrush"];

        public Brush OptionBorderBrush => (Brush)Application.Current.Resources[(!ShowResult && IsChecked) || (ShowResult && IsVoted)
            ? "CoolapkAccentBrush"
            : "CardStrokeColorDefaultBrush"];

        public VoteItem(VoteItemDto dto, FeedModelBase parent = null)
        {
            Parent = parent;
            ID = dto.Id;
            Order = dto.Order;
            VoteID = dto.VoteId;
            Status = dto.Status;
            Title = dto.Title;
            SelectNum = dto.TotalSelectNum;
            IsVoted = dto.IsSelected == 1;

            if (!string.IsNullOrEmpty(dto.Color))
            {
                try
                {
                    Color = dto.Color.ToColor();
                }
                catch
                {
                    Color = Colors.Transparent;
                }
            }
            else
            {
                Color = Colors.Transparent;
            }
        }

        partial void OnSelectNumChanged(int value) => OnPropertyChanged(nameof(VoteCountText));

        partial void OnPercentChanged(int value)
        {
            OnPropertyChanged(nameof(PercentText));
            OnPropertyChanged(nameof(FillLength));
            OnPropertyChanged(nameof(RestLength));
        }

        partial void OnIsCheckedChanged(bool value)
        {
            OnPropertyChanged(nameof(ShowCheckMark));
            OnPropertyChanged(nameof(ShowUncheckedCircle));
            OnPropertyChanged(nameof(OptionBorderBrush));
        }

        partial void OnIsVotedChanged(bool value)
        {
            OnPropertyChanged(nameof(ShowVotedTag));
            OnPropertyChanged(nameof(ProgressFillBrush));
            OnPropertyChanged(nameof(OptionBorderBrush));
        }

        partial void OnShowResultChanged(bool value)
        {
            OnPropertyChanged(nameof(ShowCheckMark));
            OnPropertyChanged(nameof(ShowUncheckedCircle));
            OnPropertyChanged(nameof(ShowVotedTag));
            OnPropertyChanged(nameof(OptionBorderBrush));
        }
    }

    public class RelationRowsItem
    {
        public int Id { get; set; }
        public string Url { get; set; }
        public string Title { get; set; }

        public string Icon { get; set; }
        public ImageModel Logo { get; set; }

        public bool IsProduct { get; set; }
        public bool IsTopic { get; set; }
        public string StarAverageScore { get; set; }
        public string HotNum { get; set; }
        public string CommentNum { get; set; }

        public bool IsShowLogo => Logo != null;
        public bool IsShowIcon => Logo != null || !string.IsNullOrWhiteSpace(Icon);

        public RelationRowsItem(
            string url = null,
            string title = null,
            string icon = null,
            string logo = null,
            int id = 0,
            bool isProduct = false,
            bool isTopic = false,
            string starAverageScore = null,
            string hotNum = null,
            string commentNum = null)
        {
            Id = id;
            Url = url;
            Title = title;
            Icon = icon;
            IsProduct = isProduct;
            IsTopic = isTopic && !isProduct;
            StarAverageScore = starAverageScore;
            HotNum = hotNum;
            CommentNum = commentNum;
            if (logo != null)
            {
                Logo = new ImageModel(logo, ImageType.Icon);
            }
        }
    }
}
