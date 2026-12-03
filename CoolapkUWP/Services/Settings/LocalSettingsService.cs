using CoolapkUWP.Data;
using CoolapkUWP.Helpers;
using Microsoft.UI.Xaml;
using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Windows.Storage;

namespace CoolapkUWP.Services
{
    public sealed class LocalSettingsService : ISettingsService
    {
        private readonly ApplicationDataContainer _settings;
        private readonly JsonSerializerOptions _options = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = true,
            TypeInfoResolver = JsonContext.Default
        };

        public LocalSettingsService()
        {
            _settings = ApplicationData.Current.LocalSettings;
            EnsureDefaults();
        }

        public T Get<T>(string key)
        {
            if (_settings.Values.TryGetValue(key, out object value) && value is string str)
            {
                return JsonSerializer.Deserialize<T>(str, _options);
            }
            return default;
        }

        public void Set<T>(string key, T value)
        {
            if (value == null)
            {
                _settings.Values.Remove(key);
            }
            else
            {
                _settings.Values[key] = JsonSerializer.Serialize(value, _options);
            }
        }

        public bool Contains(string key) => _settings.Values.ContainsKey(key);

        public void Clear() => _settings.Values.Clear();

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
