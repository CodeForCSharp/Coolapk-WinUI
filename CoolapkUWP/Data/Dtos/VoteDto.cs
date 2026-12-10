using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace CoolapkUWP.Data.Dtos
{
    /// <summary>
    /// 投票信息(feed 的 vote 字段)。
    /// </summary>
    public class VoteDto
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }
        [JsonPropertyName("total_vote_num")]
        public int TotalVoteNum { get; set; }
        [JsonPropertyName("total_option_num")]
        public int TotalOptionNum { get; set; }
        [JsonPropertyName("total_comment_num")]
        public int TotalCommentNum { get; set; }
        [JsonPropertyName("start_time")]
        public long? StartTime { get; set; }
        [JsonPropertyName("end_time")]
        public long? EndTime { get; set; }
        [JsonPropertyName("type")]
        public int Type { get; set; }
        [JsonPropertyName("min_select_num")]
        public int MinSelectNum { get; set; }
        [JsonPropertyName("max_select_num")]
        public int MaxSelectNum { get; set; }
        [JsonPropertyName("anonymous_status")]
        public int AnonymousStatus { get; set; }
        [JsonPropertyName("status")]
        public int Status { get; set; }
        [JsonPropertyName("link_tag")]
        public string LinkTag { get; set; }
        [JsonPropertyName("user_selected_option")]
        public JsonNode UserSelectedOption { get; set; }
        [JsonPropertyName("user_vote_status")]
        public int UserVoteStatus { get; set; }
        [JsonPropertyName("options")]
        public List<VoteItemDto> Options { get; set; }
    }
}
