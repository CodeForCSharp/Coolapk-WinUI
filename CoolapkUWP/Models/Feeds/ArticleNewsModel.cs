using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Models.Images;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace CoolapkUWP.Models.Feeds
{
    internal partial class ArticleNewsModel : FeedModel
    {
        public string NewsTitle { get; private set; }

        /// <summary>视频快讯优先展示视频封面在右侧；否则有图时（含 1~2 张图）展示首图在右侧。</summary>
        public ImageModel SinglePreviewPic { get; private set; }
        public bool HasSinglePreviewPic => SinglePreviewPic != null;

        /// <summary>仅非视频且图片数 >= 3 时走第二行三图横排模板；2 张图只取首图放右侧。</summary>
        public bool IsMultiPic => !HasVideo && PicArr.Count >= 3;
        public bool IsSinglePic => !IsMultiPic && HasSinglePreviewPic;

        public List<ImageModel> PreviewPics { get; private set; } = new List<ImageModel>();
        public ImageModel PreviewPic0 => PreviewPics.Count > 0 ? PreviewPics[0] : null;
        public ImageModel PreviewPic1 => PreviewPics.Count > 1 ? PreviewPics[1] : null;
        public ImageModel PreviewPic2 => PreviewPics.Count > 2 ? PreviewPics[2] : null;

        /// <summary>多图角标(如 "6图")，不超过 3 图时不显示。</summary>
        public string PicCountText => PicArr.Count > 3 ? $"{PicArr.Count}图" : null;

        /// <summary>信息行(作者 评论数 时间)，如 "竹本青 7评论 54分钟前"。</summary>
        public string MetaText
        {
            get
            {
                List<string> parts = new List<string>();
                if (!string.IsNullOrEmpty(UserInfo?.UserName)) { parts.Add(UserInfo.UserName); }
                if (ReplyNum > 0) { parts.Add($"{ReplyNum}评论"); }
                if (!string.IsNullOrEmpty(Dateline)) { parts.Add(Dateline); }
                return string.Join("  ", parts);
            }
        }

        public ArticleNewsModel(FeedDto dto) : base(dto)
        {
            NewsTitle = ExtractTitle(Message);
            PreviewPics = PicArr.Take(3).ToList();
            SinglePreviewPic = ResolveSinglePreviewPic();
        }

        private ImageModel ResolveSinglePreviewPic()
        {
            if (HasVideo)
            {
                if (VideoInfo.HasUsableCover) { return VideoInfo.Cover; }
                if (MediaPic != null && !FeedVideoInfo.NeedsCoolapkSign(MediaPic.Uri)) { return MediaPic; }
                if (PicArr.Count > 0) { return PicArr[0]; }
                if (Pic != null) { return Pic; }
                return VideoInfo.Cover ?? MediaPic;
            }

            if (PicArr.Count > 0) { return PicArr[0]; }
            return Pic ?? MediaPic;
        }

        public static new ArticleNewsModel FromJson(JsonObject json)
            => new ArticleNewsModel(DtoJson.Deserialize<FeedDto>(json));

        private static string ExtractTitle(string message)
        {
            if (string.IsNullOrEmpty(message)) { return string.Empty; }

            string firstLine = message.Split('\n')[0];
            firstLine = Regex.Replace(firstLine, "<[^>]+>", string.Empty).Trim();
            if (firstLine.StartsWith("【") && firstLine.EndsWith("】"))
            {
                firstLine = firstLine[1..^1].Trim();
            }
            return firstLine.Length > 100 ? firstLine[..100] : firstLine;
        }
    }
}
