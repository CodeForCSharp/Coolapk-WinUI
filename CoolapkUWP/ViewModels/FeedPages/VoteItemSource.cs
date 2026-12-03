using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using CoolapkUWP.ViewModels.Providers;
using System.Linq;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public partial class VoteItemSource : EntityItemSource
    {
        public VoteItemSource(string id, string fid) : base(id, new CoolapkListProvider(
            (p, firstItem, lastItem) => CoolapkEndpoints.Feed.VoteComments(fid, id, p, firstItem, lastItem),
            a => DtoJson.DeserializeList<FeedDto>(a).Select(d => new FeedModel(d)),
            "id")) { }
    }
}
