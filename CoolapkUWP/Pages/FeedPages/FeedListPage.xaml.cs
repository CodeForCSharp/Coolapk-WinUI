using CoolapkUWP.Services;
using CoolapkUWP.Helpers;
using CoolapkUWP.Helpers.Controls;
using CoolapkUWP.Models;
using CoolapkUWP.Models.Images;
using CoolapkUWP.Models.Pages;
using CoolapkUWP.Pages.BrowserPages;
using CoolapkUWP.ViewModels;
using CoolapkUWP.ViewModels.BrowserPages;
using CoolapkUWP.ViewModels.DataSource;
using CoolapkUWP.ViewModels.FeedPages;
using CommunityToolkit.WinUI;
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;

// https://go.microsoft.com/fwlink/?LinkId=234238 上介绍了“空白页”项模板

namespace CoolapkUWP.Pages.FeedPages
{
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class FeedListPage : Page, INotifyPropertyChanged
    {
        private FeedListViewModel _provider;
        public FeedListViewModel Provider
        {
            get => _provider;
            private set
            {
                if (_provider != value)
                {
                    _provider = value;
                    RaisePropertyChangedEvent();
                    RaisePropertyChangedEvent(nameof(IsProduct));
                    RaisePropertyChangedEvent(nameof(IsTopic));
                    RaisePropertyChangedEvent(nameof(UseFlatLayout));
                    RaisePropertyChangedEvent(nameof(TabHeight));
                    RaisePropertyChangedEvent(nameof(ListPadding));
                }
            }
        }

        public bool IsProduct => Provider is FeedListViewModel.ProductViewModel;

        public bool IsTopic => Provider is FeedListViewModel.TagViewModel;

        public bool UseFlatLayout => IsProduct || IsTopic;

        public double TabHeight => IsTopic ? 40 : (IsProduct ? 48 : 42);

        public Thickness ListPadding => UseFlatLayout ? new Thickness(0, 0, 0, 4) : new Thickness(12, 0, 12, 4);

        public static CornerRadius LeftControlCornerRadius
        {
            get
            {
                var r = (CornerRadius)Application.Current.Resources["ControlCornerRadius"];
                return new CornerRadius(r.TopLeft, 0, 0, r.BottomLeft);
            }
        }

        public static CornerRadius RightControlCornerRadius
        {
            get
            {
                var r = (CornerRadius)Application.Current.Resources["ControlCornerRadius"];
                return new CornerRadius(0, r.TopRight, r.BottomRight, 0);
            }
        }

        public FeedListPage() => InitializeComponent();

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            if (e.Parameter is FeedListViewModel ViewModel
                && Provider?.IsEqual(ViewModel) != true)
            {
                Provider = ViewModel;
                AttachLoadMoreHandlers(Provider);
                if (Resources["FeedItemStyleSelector"] is FeedItemStyleSelector itemStyle)
                {
                    itemStyle.UseFlatLayout = UseFlatLayout;
                    itemStyle.IsTopic = IsTopic;
                }
                if (e.NavigationMode == NavigationMode.Back && ViewModel.HasLoaded)
                {
                    if (Provider.ItemSource != null && Provider.ItemSource.Count > 0)
                    {
                        ListView.ShyHeaderSelectedIndex = Provider.SelectedTabIndex;
                    }
                }
                else
                {
                    await Refresh(true);
                }
                DataTemplateSelector selector = Resources["DetailTemplateSelector"] as DataTemplateSelector;
                DetailControl.ContentTemplate = selector?.SelectTemplate(DetailControl.Content);
            }
            else if (Provider != null)
            {
                AttachLoadMoreHandlers(Provider);
            }
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            DetachLoadMoreHandlers(Provider);
            if (Provider != null && ListView.ShyHeaderSelectedIndex >= 0)
            {
                Provider.SelectedTabIndex = ListView.ShyHeaderSelectedIndex;
            }
            base.OnNavigatedFrom(e);
        }

        private async Task Refresh(bool reset = false)
        {
            object previousSource = ListView.ItemsSource;
            DetachLoadMoreHandlers(Provider);
            await Provider.Refresh(reset);
            AttachLoadMoreHandlers(Provider);
            if (reset && Provider.ItemSource != null && Provider.ItemSource.Count > 0)
            {
                ListView.ShyHeaderSelectedIndex = Provider.SelectedTabIndex;
            }
            if (ListView.ItemsSource is EntityItemSource entities
                && (ReferenceEquals(entities, previousSource) || (!entities.HasLoaded && !entities.IsLoading)))
            {
                _ = entities.Refresh(reset);
            }
        }

        private static void AttachLoadMoreHandlers(FeedListViewModel provider)
        {
            if (provider?.ItemSource == null) { return; }
            foreach (FeedTabItem tab in provider.ItemSource)
            {
                if (tab?.ItemSource is not EntityItemSource source) { continue; }
                source.LoadMoreStarted -= AppServices.ShellStatus.ShowProgressBar;
                source.LoadMoreCompleted -= AppServices.ShellStatus.HideProgressBar;
                source.LoadMoreStarted += AppServices.ShellStatus.ShowProgressBar;
                source.LoadMoreCompleted += AppServices.ShellStatus.HideProgressBar;
            }
        }

        private static void DetachLoadMoreHandlers(FeedListViewModel provider)
        {
            if (provider?.ItemSource == null) { return; }
            foreach (FeedTabItem tab in provider.ItemSource)
            {
                if (tab?.ItemSource is not EntityItemSource source) { continue; }
                source.LoadMoreStarted -= AppServices.ShellStatus.ShowProgressBar;
                source.LoadMoreCompleted -= AppServices.ShellStatus.HideProgressBar;
            }
        }

        private void FlipView_SizeChanged(object sender, SizeChangedEventArgs e) => (sender as FrameworkElement).MaxHeight = e.NewSize.Width / 2;

        private void FlipView_Loaded(object sender, RoutedEventArgs e)
        {
            FrameworkElement element = sender as FrameworkElement;
            if (AppServices.Settings.Get<bool>(SettingKeys.IsNoPicsMode))
            {
                if (element.Parent is FrameworkElement parent)
                { parent.Visibility = Visibility.Collapsed; }
            }
            else
            {
                FlipViewHelper.EnableAutoPlay(element as FlipView);
            }
        }

        private void Button_Loaded(object sender, RoutedEventArgs e)
        {
            FrameworkElement element = sender as FrameworkElement;
            ContentPresenter content = element.FindDescendant<ContentPresenter>();
            if (content != null)
            {
                switch (element.Name)
                {
                    case "OnlyOwnerButton":
                        content.CornerRadius = new CornerRadius(4, 0, 0, 4);
                        break;
                    case "SeeAllButton":
                        content.CornerRadius = new CornerRadius(0, 4, 4, 0);
                        break;
                    default:
                        break;
                }
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            FrameworkElement element = sender as FrameworkElement;
            switch (element.Name)
            {
                case "FansButton":
                    _ = this.NavigateAsync(typeof(AdaptivePage), AdaptiveViewModel.GetUserListProvider(Provider.ID, false, Provider.Title));
                    break;
                case "LikeButton":
                    _ = FeedActionsService.ChangeLikeAsync(element.Tag as ICanLike);
                    break;
                case "ReportButton":
                    _ = this.NavigateAsync(typeof(BrowserPage), new BrowserViewModel(element.Tag.ToString()));
                    break;
                case "FollowButton":
                    _ = FeedActionsService.ChangeFollowAsync(element.Tag as ICanFollow);
                    break;
                case "FollowsButton":
                    _ = this.NavigateAsync(typeof(AdaptivePage), AdaptiveViewModel.GetUserListProvider(Provider.ID, true, Provider.Title));
                    break;
                case "MessageButton":
                    _ = this.NavigateAsync(typeof(BrowserPage), new BrowserViewModel(element.Tag.ToString()));
                    break;
                default:
                    break;
            }
        }

        private void AppBarButton_Click(object sender, RoutedEventArgs e)
        {
            ImageActions.HandleAppBarButtonClick(sender as FrameworkElement);
        }

        private async void Image_DragStarting(UIElement sender, DragStartingEventArgs args)
        {
            args.DragUI.SetContentFromDataPackage();
            args.Data.RequestedOperation = DataPackageOperation.Copy;
            await ImageActions.GetImageDataPackageAsync(args.Data, (sender as FrameworkElement).Tag as ImageModel, "拖拽图片");
        }

        private void On_Tapped(object sender, TappedRoutedEventArgs e)
        {
            FrameworkElement element = sender as FrameworkElement;
            if (element.Tag is ImageModel image)
            {
                _ = element.ShowImageAsync(image);
            }
            else if (element.Tag is string url)
            {
                _ = this.OpenLinkAsync(url);
            }
        }

        private void TopicBanner_Loaded(object sender, RoutedEventArgs e)
            => _ = ApplyTopicBannerColorAsync(sender as Border);

        private void TopicBanner_DataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
            => _ = ApplyTopicBannerColorAsync(sender as Border);

        private static async Task ApplyTopicBannerColorAsync(Border border)
        {
            if (border?.DataContext is not TopicDetail detail) { return; }

            string uri = detail.Logo?.Uri;
            if (string.IsNullOrEmpty(uri)) { return; }

            Color? color = await ImageColorHelper.GetDominantColorAsync(uri);
            if (color is Color c && border.IsLoaded && (border.DataContext as TopicDetail)?.Logo?.Uri == uri)
            {
                border.Background = CreateTopicBannerBrush(c);
            }
        }

        private static Brush CreateTopicBannerBrush(Color c)
        {
            // 压暗过亮的主色调并垫高极暗色调，保证白色文字与半透明评分卡始终清晰。
            double lum = (c.R * 299 + c.G * 587 + c.B * 114) / 1000.0;
            if (lum > 115)
            {
                double scale = 115.0 / lum;
                c = Color.FromArgb(255, (byte)(c.R * scale), (byte)(c.G * scale), (byte)(c.B * scale));
            }
            else if (lum < 36)
            {
                int boost = 36 - (int)lum;
                c = Color.FromArgb(255, (byte)Math.Min(255, c.R + boost), (byte)Math.Min(255, c.G + boost), (byte)Math.Min(255, c.B + boost));
            }

            Color bottom = Color.FromArgb(
                255,
                (byte)(c.R * 0.85),
                (byte)(c.G * 0.85),
                (byte)(c.B * 0.85));

            return new LinearGradientBrush
            {
                StartPoint = new Windows.Foundation.Point(0, 0),
                EndPoint = new Windows.Foundation.Point(0, 1),
                GradientStops =
                {
                    new GradientStop { Color = c, Offset = 0 },
                    new GradientStop { Color = bottom, Offset = 1 }
                }
            };
        }

        private void TopicCreatorButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.Tag is string url && !string.IsNullOrEmpty(url))
            {
                _ = this.OpenLinkAsync(url);
            }
        }

        private void TopicRateButton_Click(object sender, RoutedEventArgs e)
            => AppServices.ShellStatus.ShowMessage("暂不支持在此直接打分");

        private void RefreshButton_Click(object sender, RoutedEventArgs e) => _ = Refresh(true);

        private async void ListView_RefreshRequested(object sender, EventArgs e) => await Refresh(true);

        public event PropertyChangedEventHandler PropertyChanged;

        private void RaisePropertyChangedEvent([System.Runtime.CompilerServices.CallerMemberName] string name = null)
        {
            if (name != null) { PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name)); }
        }
    }

    public sealed partial class FeedItemStyleSelector : StyleSelector
    {
        public Style Card { get; set; }

        public Style ProductCard { get; set; }

        public Style TopicCard { get; set; }

        public Style Flat { get; set; }

        public bool UseFlatLayout { get; set; }

        public bool IsTopic { get; set; }

        protected override Style SelectStyleCore(object item, DependencyObject container)
        {
            if (UseFlatLayout && item is SortSelectCardModel) { return Flat ?? Card; }
            if (IsTopic) { return TopicCard ?? ProductCard ?? Card; }
            return UseFlatLayout ? ProductCard ?? Card : Card;
        }
    }
}
