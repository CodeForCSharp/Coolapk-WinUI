using CoolapkUWP.Data.Dtos;

namespace CoolapkUWP.Models
{
    public class Entity
    {
        public bool EntityFixed { get; set; }
        public int EntityID { get; private set; }
        public string EntityIDText { get; private set; }
        public string EntityType { get; private set; }
        public string EntityForward { get; private set; }

        protected Entity() { }

        protected Entity(EntityDto dto)
        {
            if (dto != null)
            {
                if (!string.IsNullOrEmpty(dto.EntityId))
                {
                    if (int.TryParse(dto.EntityId, out int id))
                    {
                        EntityID = id;
                    }
                    else
                    {
                        EntityIDText = dto.EntityId;
                    }
                }

                EntityType = dto.EntityType;
                EntityForward = dto.EntityForward;
                EntityFixed = dto.EntityFixed is "1" or "true" or "True";
            }
        }

        public override string ToString() => $"{EntityType} - {EntityID}";
    }

    public class NullEntity : Entity
    {
        public NullEntity() { }
    }
}
