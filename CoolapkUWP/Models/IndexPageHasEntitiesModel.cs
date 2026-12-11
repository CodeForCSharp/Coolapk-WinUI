using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Images;
using CoolapkUWP.Services;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Text.Json.Nodes;
using System;
using System.Collections.Generic;

namespace CoolapkUWP.Models
{
    public class IndexPageHasEntitiesModel : Entity, IHasDescription
    {
        public string Url { get; private set; }
        public string Title { get; private set; }
        public string SubTitle { get; private set; }
        public bool ShowPic { get; private set; }
        public bool ShowTitle { get; private set; }
        public ImageModel Pic { get; private set; }
        public bool ShowEntities { get; private set; }
        public string Description { get; private set; }
        public string EntityTemplate { get; private set; }
        public EntityType EntitiesType { get; private set; }
        public List<Entity> Entities { get; private set; } = new List<Entity>();

        public IndexPageHasEntitiesModel(IndexPageHasEntitiesDto dto, EntityType type) : base(dto)
        {

            EntitiesType = type;
            Title = dto.Title?.Trim();
            Url = dto.Url?.Trim();
            SubTitle = dto.SubTitle?.Trim();
            Description = dto.Description;

            EntityTemplate = dto.EntityTemplate;

            if (dto.Entities != null && dto.Entities.Count > 0)
            {
                List<Entity> builder = new List<Entity>();
                foreach (JsonObject itemObj in dto.Entities)
                {
                    if (itemObj.TryGetPropertyValue("entityType", out JsonNode entityType))
                    {
                        try { itemObj["entityForward"] = EntityTemplate; }
                        catch (Exception ex) { AppServices.CreateLogger(nameof(IndexPageModel)).LogWarning(ex, ex.ExceptionToMessage()); }
                        builder.Add(CreateEntity(itemObj, entityType.ToString()));
                    }
                }

                Entities = builder;
                ShowEntities = true;
            }
            else { ShowEntities = false; }

            if (!string.IsNullOrEmpty(dto.Pic))
            {
                Pic = new ImageModel(dto.Pic, ImageType.OriginImage);
                ShowPic = true;
            }
            else if (!string.IsNullOrEmpty(dto.Logo))
            {
                Pic = new ImageModel(dto.Logo, ImageType.Icon);
                ShowPic = true;
            }
            else { ShowPic = false; }

            ShowTitle = type is global::CoolapkUWP.Models.EntityType.IconLongTitleGrid
                or global::CoolapkUWP.Models.EntityType.IconMiniGrid
                ? !string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(SubTitle)
                : !(string.IsNullOrEmpty(Title) && string.IsNullOrEmpty(Url));
        }

        public static IndexPageHasEntitiesModel FromJson(JsonObject json, EntityType type)
            => new IndexPageHasEntitiesModel(DtoJson.Deserialize<IndexPageHasEntitiesDto>(json), type);

        protected virtual Entity CreateEntity(JsonObject itemObj, string entityType)
        {
            if (EntitiesType == global::CoolapkUWP.Models.EntityType.FeedList)
            {
                return Feeds.FeedModel.FromJson(itemObj);
            }

            if (EntitiesType is global::CoolapkUWP.Models.EntityType.IconList or global::CoolapkUWP.Models.EntityType.List)
            {
                if (entityType == "product") { return ProductModel.FromJson(itemObj); }
                if (entityType == "topic") { return TopicModel.FromJson(itemObj); }
            }

            return EntityParser.ParseNested(entityType, itemObj);
        }

        public override string ToString() => $"{Title} - {Description}";
    }

}
