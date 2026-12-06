using CoolapkUWP.Data;
using CoolapkUWP.Helpers;
using Microsoft.UI.Xaml;
using System;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Windows.Storage;

namespace CoolapkUWP.Services
{
    public sealed class LocalSettingsService : ISettingsService
    {
        private static readonly object MissingSentinel = new object();

        private readonly ApplicationDataContainer _settings;
        private readonly ConcurrentDictionary<string, object> _cache = new ConcurrentDictionary<string, object>(StringComparer.Ordinal);
        private readonly JsonSerializerOptions _options = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            TypeInfoResolver = JsonContext.Default
        };

        public LocalSettingsService()
        {
            _settings = ApplicationData.Current.LocalSettings;
            EnsureDefaults();
        }

        private JsonTypeInfo<T> GetTypeInfo<T>() => (JsonTypeInfo<T>)_options.GetTypeInfo(typeof(T));

        public T Get<T>(string key)
        {
            if (_cache.TryGetValue(key, out object cached))
            {
                if (ReferenceEquals(cached, MissingSentinel)) { return default; }
                if (cached is T typed) { return typed; }
            }

            if (_settings.Values.TryGetValue(key, out object value) && value is string str)
            {
                try
                {
                    T deserialized = JsonSerializer.Deserialize(str, GetTypeInfo<T>());
                    _cache[key] = deserialized is null ? MissingSentinel : deserialized;
                    return deserialized;
                }
                catch (JsonException)
                {
                    _settings.Values.Remove(key);
                    _cache[key] = MissingSentinel;
                    return default;
                }
            }

            _cache[key] = MissingSentinel;
            return default;
        }

        public void Set<T>(string key, T value)
        {
            if (value == null)
            {
                _settings.Values.Remove(key);
                _cache[key] = MissingSentinel;
            }
            else
            {
                _settings.Values[key] = JsonSerializer.Serialize(value, GetTypeInfo<T>());
                _cache[key] = value;
            }
        }

        public bool Contains(string key)
        {
            if (_cache.TryGetValue(key, out object cached))
            {
                return !ReferenceEquals(cached, MissingSentinel);
            }
            return _settings.Values.ContainsKey(key);
        }

        public void Clear()
        {
            _settings.Values.Clear();
            _cache.Clear();
        }

        public void ResetToDefaults()
        {
            Clear();
            EnsureDefaults();
        }

        private void EnsureDefaults()
        {
            SetDefault(SettingKeys.Uid, string.Empty);
            SetDefault(SettingKeys.Token, string.Empty);
            SetDefault(SettingKeys.UserName, string.Empty);
            SetDefault(SettingKeys.IsUseAPI2, true);
            SetDefault(SettingKeys.UpdateDate, new DateTime());
            SetDefault(SettingKeys.IsNoPicsMode, false);
            SetDefault(SettingKeys.IsUseCompositor, true);
            SetDefault(SettingKeys.CurrentLanguage, LanguageHelper.AutoLanguageCode);
            SetDefault(SettingKeys.SelectedAppTheme, ElementTheme.Default);
            SetDefault(SettingKeys.SemaphoreSlimCount, Environment.ProcessorCount);
            SetDefault(SettingKeys.IsDisplayOriginPicture, false);
        }

        private void SetDefault<T>(string key, T value)
        {
            if (!Contains(key))
            {
                Set(key, value);
            }
        }
    }
}
