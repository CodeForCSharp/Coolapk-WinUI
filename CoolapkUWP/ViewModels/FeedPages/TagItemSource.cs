using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using CoolapkUWP.ViewModels.Providers;
using System.Linq;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public partial class TagItemSource : EntityItemSource
    {
        public TagItemSource(string id) : base(id, new CoolapkListProvider(
            (p, firstItem, lastItem) => CoolapkEndpoints.Discovery.TagFeeds(id, "lastupdate_desc", p, firstItem, lastItem),
            a => DtoJson.DeserializeList<FeedDto>(a).Select(d => new FeedModel(d)),
            "id")) { }
    }
}
