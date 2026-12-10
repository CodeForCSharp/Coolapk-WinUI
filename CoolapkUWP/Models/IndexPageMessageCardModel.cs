using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Collections.Generic;

namespace CoolapkUWP.Models
{
    internal class IndexPageMessageCardModel : Entity
    {
        public string Title { get; private set; }
        public string Url { get; private set; }
        public string EntityTemplate { get; private set; }
        public bool ShowEntities { get; private set; }
        public string Description { get; private set; }
        public bool IsTextCard => EntityTemplate == "textCard";
        public string DisplayText => !string.IsNullOrEmpty(Title) ? Title : Description;
        public List<Entity> Entities { get; private set; } = new List<Entity>();

        public IndexPageMessageCardModel(IndexPageMessageCardDto dto) : base(dto)
        {

            Title = dto.Title;
            Url = dto.Url;
            EntityTemplate = dto.EntityTemplate;
            Description = dto.Description;

            if (dto.Entities != null && dto.Entities.Count > 0)
            {
                List<Entity> builder = new List<Entity>();
                foreach (JsonObject itemObj in dto.Entities)
                {
                    if (itemObj.TryGetPropertyValue("entityType", out JsonNode entityType))
                    {
                        builder.Add(EntityParser.ParseNested(entityType.ToString(), itemObj));
                    }
                }
                Entities = builder;
                ShowEntities = true;
            }
            else { ShowEntities = false; }
        }

        public static IndexPageMessageCardModel FromJson(JsonObject json)
            => new IndexPageMessageCardModel(DtoJson.Deserialize<IndexPageMessageCardDto>(json));

        public override string ToString() => $"{Title} - {Description}";
    }

}
