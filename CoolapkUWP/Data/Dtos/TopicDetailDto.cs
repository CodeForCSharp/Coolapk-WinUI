using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CoolapkUWP.Data.Dtos
{
    /// <summary>
    /// 话题详情(topic detail)。
    /// </summary>
    public class TopicDetailDto : EntityDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }
        [JsonPropertyName("url")]
        public string Url { get; set; }
        [JsonPropertyName("title")]
        public string Title { get; set; }
        [JsonPropertyName("userAction")]
        public UserActionDto UserAction { get; set; }
        [JsonPropertyName("hot_num_txt")]
        public string HotNumTxt { get; set; }
        [JsonPropertyName("follownum_txt")]
        public string FollownumTxt { get; set; }
        [JsonPropertyName("commentnum_txt")]
        public string CommentnumTxt { get; set; }
        [JsonPropertyName("description")]
        public string Description { get; set; }
        [JsonPropertyName("intro")]
        public string Intro { get; set; }
        [JsonPropertyName("logo")]
        public string Logo { get; set; }
        [JsonPropertyName("cover")]
        public string Cover { get; set; }
        [JsonPropertyName("creator")]
        public RecentFollowDto Creator { get; set; }
        [JsonPropertyName("hidden_creator")]
        public int HiddenCreator { get; set; }
        [JsonPropertyName("allow_rate")]
        public int AllowRate { get; set; }
        [JsonPropertyName("open_rate")]
        public int OpenRate { get; set; }
        [JsonPropertyName("star_1_count")]
        public int Star1Count { get; set; }
        [JsonPropertyName("star_2_count")]
        public int Star2Count { get; set; }
        [JsonPropertyName("star_3_count")]
        public int Star3Count { get; set; }
        [JsonPropertyName("star_4_count")]
        public int Star4Count { get; set; }
        [JsonPropertyName("star_5_count")]
        public int Star5Count { get; set; }
        [JsonPropertyName("star_average_score")]
        public double StarAverageScore { get; set; }
        [JsonPropertyName("rating_average_score")]
        public double RatingAverageScore { get; set; }
        [JsonPropertyName("star_total_count")]
        public int StarTotalCount { get; set; }
        [JsonPropertyName("recent_7_days_star_average_score")]
        public double Recent7DaysStarAverageScore { get; set; }
        [JsonPropertyName("recent_7_days_star_total_count")]
        public int Recent7DaysStarTotalCount { get; set; }
        [JsonPropertyName("recent_30_days_star_average_score")]
        public double Recent30DaysStarAverageScore { get; set; }
        [JsonPropertyName("recent_30_days_star_total_count")]
        public int Recent30DaysStarTotalCount { get; set; }
        [JsonPropertyName("recent_30_days_goods_percent")]
        public string Recent30DaysGoodsPercent { get; set; }
        [JsonPropertyName("recent_follow_list")]
        public List<RecentFollowDto> RecentFollowList { get; set; }
    }
}
