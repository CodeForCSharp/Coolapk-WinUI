using CoolapkUWP.Common;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Update;
using CoolapkUWP.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using CommunityToolkit.WinUI.Helpers;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Resources;
using Windows.Storage;
using Windows.System.Profile;
using Microsoft.UI.Xaml;

namespace CoolapkUWP.ViewModels.SettingsPages
{
    public enum UpdateNoticeLevel
    {
        Info,
        Success,
        Warning,
        Error,
    }

    public partial class SettingsViewModel : ObservableObject, IViewModel
    {
        public static SettingsViewModel Caches { get; set; }

        private readonly ResourceLoader _loader = ResourceLoader.GetForViewIndependentUse("SettingsPage");

        public string Title => _loader.GetString("Title");

        public static string DeviceFamily => AnalyticsInfo.VersionInfo.DeviceFamily.Replace('.', ' ');

        public static string ToolkitVersion => typeof(ThemeHelper).Assembly.GetName().Version?.ToString() ?? "1.0.0";

        public bool IsLogin
        {
            get => !string.IsNullOrEmpty(AppServices.Settings.Get<string>(SettingKeys.Uid));
            set => OnPropertyChanged();
        }

        public DateTime UpdateDate
        {
            get => AppServices.Settings.Get<DateTime>(SettingKeys.UpdateDate);
            set
            {
                if (UpdateDate != value)
                {
                    AppServices.Settings.Set(SettingKeys.UpdateDate, value);
                    OnPropertyChanged();
                }
            }
        }

        public int SelectedTheme
        {
            get => 2 - (int)ThemeHelper.ActualTheme;
            set
            {
                if (SelectedTheme != value)
                {
                    ThemeHelper.RootTheme = (ElementTheme)(2 - value);
                    OnPropertyChanged();
                }
            }
        }

        public bool IsNoPicsMode
        {
            get => AppServices.Settings.Get<bool>(SettingKeys.IsNoPicsMode);
            set
            {
                if (IsNoPicsMode != value)
                {
                    AppServices.Settings.Set(SettingKeys.IsNoPicsMode, value);
                    ThemeHelper.UISettingChanged?.Invoke(UISettingChangedType.NoPicChanged);
                    OnPropertyChanged();
                }
            }
        }

        public bool IsDisplayOriginPicture
        {
            get => AppServices.Settings.Get<bool>(SettingKeys.IsDisplayOriginPicture);
            set
            {
                if (IsDisplayOriginPicture != value)
                {
                    AppServices.Settings.Set(SettingKeys.IsDisplayOriginPicture, value);
                    OnPropertyChanged();
                }
            }
        }

        [ObservableProperty]
        public partial bool IsCleanCache { get; set; }

        [ObservableProperty]
        public partial bool CheckingUpdate { get; set; }

        [ObservableProperty]
        public partial string GotoUpdateTag { get; set; }

        [ObservableProperty]
        public partial bool HasUpdateAvailable { get; set; }

        [ObservableProperty]
        public partial bool UpdateStateIsOpen { get; set; }

        [ObservableProperty]
        public partial string UpdateStateMessage { get; set; }

        [ObservableProperty]
        public partial UpdateNoticeLevel UpdateStateLevel { get; set; }

        [ObservableProperty]
        public partial string UpdateStateTitle { get; set; }

        [ObservableProperty]
        public partial string AboutTextBlockText { get; set; }

        public string VersionTextBlockText
        {
            get
            {
                string ver = $"{Package.Current.Id.Version.Major}.{Package.Current.Id.Version.Minor}.{Package.Current.Id.Version.Build}";
                string name = ResourceLoader.GetForViewIndependentUse().GetString("AppName") ?? "酷安";
                _ = GetAboutTextBlockText();
                return $"{name} v{ver}";
            }
        }

        public SettingsViewModel()
        {
            Caches = this;
            AppServices.Auth.LoginChanged += (sender, args) => IsLogin = args;
        }

        private async Task GetAboutTextBlockText()
        {
            string langCode = LanguageHelper.GetPrimaryLanguage();
            Uri dataUri = new Uri($"ms-appx:///Assets/About/About.{langCode}.md");
            StorageFile file = await StorageFile.GetFileFromApplicationUriAsync(dataUri);
            if (file != null)
            {
                string markdown = await FileIO.ReadTextAsync(file);
                AboutTextBlockText = markdown;
            }
        }

        public async void CleanCache()
        {
            IsCleanCache = true;
            await AppServices.ImageCache.ClearAsync();
            IsCleanCache = false;
        }

        public async void CheckUpdate()
        {
            CheckingUpdate = true;
            UpdateInfo info = null;
            try
            {
                info = await UpdateHelper.CheckUpdateAsync("Coolapk-UWP", "Coolapk-UWP");
            }
            catch (Exception ex)
            {
                UpdateStateIsOpen = true;
                UpdateStateMessage = ex.Message;
                UpdateStateLevel = UpdateNoticeLevel.Error;
                HasUpdateAvailable = false;
                UpdateStateTitle = _loader.GetString("CheckFailed");
                AppServices.CreateLogger(nameof(SettingsViewModel)).LogError(ex, ex.ExceptionToMessage());
            }
            if (info != null)
            {
                if (info.IsExistNewVersion)
                {
                    UpdateStateIsOpen = true;
                    GotoUpdateTag = info.ReleaseUrl;
                    HasUpdateAvailable = true;
                    UpdateStateLevel = UpdateNoticeLevel.Warning;
                    UpdateStateTitle = _loader.GetString("FindUpdate");
                    UpdateStateMessage = $"{VersionTextBlockText} -> {info.TagName}";
                }
                else
                {
                    UpdateStateIsOpen = true;
                    HasUpdateAvailable = false;
                    UpdateStateLevel = UpdateNoticeLevel.Success;
                    UpdateStateTitle = _loader.GetString("UpToDate");
                }
            }
            UpdateDate = DateTime.Now;
            CheckingUpdate = false;
        }

        public Task Refresh(bool reset) => throw new NotImplementedException();

        bool IViewModel.IsEqual(IViewModel other) => Equals(other);
    }
}
