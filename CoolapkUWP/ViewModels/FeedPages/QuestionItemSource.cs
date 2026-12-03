using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using CoolapkUWP.ViewModels.Providers;
using System.Linq;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public partial class QuestionItemSource : EntityItemSource
    {
        public QuestionItemSource(string id, string answerSortType = "reply") : base(id, new CoolapkListProvider(
            (p, firstItem, lastItem) => CoolapkEndpoints.Feed.Answers(id, answerSortType, p, firstItem, lastItem),
            a => DtoJson.DeserializeList<FeedDto>(a).Select(d => new FeedModel(d)),
            "id")) { }
    }
}
