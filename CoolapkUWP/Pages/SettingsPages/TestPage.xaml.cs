using CoolapkUWP.Helpers;
using CoolapkUWP.Pages.BrowserPages;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.BrowserPages;
using System;
using System.Globalization;
using Windows.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace CoolapkUWP.Pages.SettingsPages
{
    public sealed partial class TestPage : Page
    {
        internal bool IsExtendsTitleBar
        {
            get => App.MainWindow.ExtendsContentIntoTitleBar;
            set
            {
                if (IsExtendsTitleBar != value)
                {
                    App.MainWindow.ExtendsContentIntoTitleBar = value;
                    ThemeHelper.UpdateSystemCaptionButtonColors();
                }
            }
        }

        internal bool IsUseAPI2
        {
            get => AppServices.Settings.Get<bool>(SettingKeys.IsUseAPI2);
            set
            {
                if (IsUseAPI2 != value)
                {
                    AppServices.Settings.Set(SettingKeys.IsUseAPI2, value);
                    AppServices.HttpClient.SetRequestHeaders();
                }
            }
        }

        internal bool IsUseCompositor
        {
            get => AppServices.Settings.Get<bool>(SettingKeys.IsUseCompositor);
            set => AppServices.Settings.Set(SettingKeys.IsUseCompositor, value);
        }

        internal double SemaphoreSlimCount
        {
            get => AppServices.Settings.Get<int>(SettingKeys.SemaphoreSlimCount);
            set
            {
                if (SemaphoreSlimCount != value)
                {
                    int result = (int)Math.Floor(value);
                    AppServices.Settings.Set(SettingKeys.SemaphoreSlimCount, result);
                    AppServices.HttpClient.SetSemaphoreSlim(result);
                    Controls.ImageEx.SetSemaphoreSlim(result);
                    AppServices.ImageCache.SetDecodeSemaphore(result);
                }
            }
        }

        private double progressValue = 0;
        internal double ProgressValue
        {
            get => progressValue;
            set
            {
                if (progressValue != value)
                {
                    AppServices.ShellStatus.ShowProgressBar(value);
                    progressValue = value;
                }
            }
        }

        private bool isShowProgressRing = false;
        internal bool IsShowProgressRing
        {
            get => isShowProgressRing;
            set
            {
                if (isShowProgressRing != value)
                {
                    if (value)
                        AppServices.ShellStatus.ShowProgressBar();
                    else
                        AppServices.ShellStatus.HideProgressBar();
                    isShowProgressRing = value;
                }
            }
        }

        public CornerRadius BottomCornerRadius
        {
            get
            {
                CornerRadius r = (CornerRadius)Application.Current.Resources["ControlCornerRadius"];
                return new CornerRadius(0, 0, r.BottomRight, r.BottomLeft);
            }
        }

        public TestPage() => InitializeComponent();

        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            switch ((sender as FrameworkElement).Tag.ToString())
            {
                case "OpenURL":
                    _ = this.OpenLinkAsync(URLTextBox.Text);
                    break;
                case "OpenBrowser":
                    _ = Frame.Navigate(typeof(BrowserPage), new BrowserViewModel(URLTextBox.Text));
                    break;
                case "GetURLContent":
                    GetURLContent();
                    break;
            }
        }

        private void ComboBox_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is ComboBox ComboBox && ComboBox.Tag?.ToString() == "Language")
            {
                string lang = AppServices.Settings.Get<string>(SettingKeys.CurrentLanguage);
                lang = lang == LanguageHelper.AutoLanguageCode ? LanguageHelper.GetCurrentLanguage() : lang;
                ComboBox.SelectedItem = new CultureInfo(lang);
            }
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox ComboBox && ComboBox.Tag?.ToString() == "Language")
            {
                if (ComboBox.SelectedItem is CultureInfo culture)
                {
                    if (culture.Name != LanguageHelper.GetCurrentLanguage())
                    {
                        ApplicationLanguages.PrimaryLanguageOverride = culture.Name;
                        AppServices.Settings.Set(SettingKeys.CurrentLanguage, culture.Name);
                    }
                    else
                    {
                        ApplicationLanguages.PrimaryLanguageOverride = string.Empty;
                        AppServices.Settings.Set(SettingKeys.CurrentLanguage, LanguageHelper.AutoLanguageCode);
                    }
                }
            }
        }

        private async void GetURLContent()
        {
            Uri uri = URLTextBox.Text.ValidateAndGetUri();
            ApiResult<string> apiResult = (await AppServices.RequestClient.GetStringAsync(uri, "XMLHttpRequest")).NotifyOnFailure();
            string result = apiResult.IsSuccess ? apiResult.Data : "网络错误";

            var dialog = new ContentDialog
            {
                Title = URLTextBox.Text,
                Content = new ScrollViewer
                {
                    Content = new TextBlock
                    {
                        Text = $"```json\n{result.ConvertJsonString()}\n```",
                        TextWrapping = TextWrapping.Wrap,
                        IsTextSelectionEnabled = true
                    },
                    VerticalScrollMode = ScrollMode.Enabled,
                    HorizontalScrollMode = ScrollMode.Enabled,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                },
                CloseButtonText = "好的",
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = this.Content.XamlRoot
            };
            _ = await dialog.ShowAsync();
        }
    }
}
