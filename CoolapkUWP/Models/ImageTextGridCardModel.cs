using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using System.Text.Json.Nodes;

namespace CoolapkUWP.Models
{
    internal class ImageTextGridCardModel : IndexPageHasEntitiesModel
    {
        public ImageTextGridCardModel(IndexPageHasEntitiesDto dto)
            : base(dto, global::CoolapkUWP.Models.EntityType.GridLink) { }

        public static ImageTextGridCardModel FromJson(JsonObject json)
            => new ImageTextGridCardModel(DtoJson.Deserialize<IndexPageHasEntitiesDto>(json));
    }
}
