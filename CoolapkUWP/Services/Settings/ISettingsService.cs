namespace CoolapkUWP.Services
{
    public interface ISettingsService
    {
        T Get<T>(string key);
        void Set<T>(string key, T value);
        bool Contains(string key);
        void Clear();
        void ResetToDefaults();
    }
}
