using CoolapkUWP.Data.Dtos;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace CoolapkUWP.Data
{
    /// <summary>
    /// DTO 反序列化统一入口:源生成上下文 + 宽松字符串 + 字符串数字互读。
    /// </summary>
    public static class DtoJson
    {
        public static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            TypeInfoResolver = JsonContext.Default,
            PropertyNameCaseInsensitive = true,
            NumberHandling = JsonNumberHandling.AllowReadingFromString,
            Converters = { new LenientStringConverter(), new LenientNumberConverterFactory() }
        };

        private static JsonTypeInfo<T> GetTypeInfo<T>()
            => (JsonTypeInfo<T>)Options.GetTypeInfo(typeof(T));

        /// <summary>
        /// 单个节点反序列化为指定 DTO。
        /// </summary>
        public static TDto Deserialize<TDto>(JsonNode node)
            => JsonSerializer.Deserialize(node, GetTypeInfo<TDto>());

        /// <summary>
        /// 直接从 JsonElement 反序列化为指定 DTO（避免经由 JsonNode 的二次解析）。
        /// </summary>
        public static TDto Deserialize<TDto>(JsonElement element)
            => JsonSerializer.Deserialize(element, GetTypeInfo<TDto>());

        /// <summary>
        /// 一次性反序列化整个数组，避免逐节点对每个元素反复做"序列化 + 再解析"的往返。
        /// </summary>
        public static List<T> DeserializeList<T>(JsonNode node)
            => JsonSerializer.Deserialize(node, GetTypeInfo<List<T>>()) ?? new List<T>();

        /// <summary>
        /// 直接从 JsonElement 反序列化整个数组。
        /// </summary>
        public static List<T> DeserializeList<T>(JsonElement element)
            => JsonSerializer.Deserialize(element, GetTypeInfo<List<T>>()) ?? new List<T>();
    }
}
