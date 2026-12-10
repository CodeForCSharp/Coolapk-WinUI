using CoolapkUWP.Models;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using CoolapkUWP.ViewModels.FeedPages;
using CommunityToolkit.WinUI;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

// https://go.microsoft.com/fwlink/?LinkId=234238 上介绍了“空白页”项模板

namespace CoolapkUWP.Pages.FeedPages
{
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class AdaptivePage : Page, INotifyPropertyChanged
    {
        private AdaptiveViewModel _provider;
        public AdaptiveViewModel Provider
        {
            get => _provider;
            private set
            {
                if (_provider != value)
                {
                    _provider = value;
                    RaisePropertyChangedEvent();
                }
            }
        }

        public AdaptivePage() => InitializeComponent();

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            if (e.Parameter is AdaptiveViewModel ViewModel
                && Provider?.IsEqual(ViewModel) != true)
            {
                DetachLoadMoreHandlers(Provider);
                Provider = ViewModel;
                AttachLoadMoreHandlers(Provider);
                if (e.NavigationMode != NavigationMode.Back || (!ViewModel.HasLoaded && !ViewModel.HasTabs))
                {
                    await Refresh(true);
                }
            }
            else if (Provider != null)
            {
                AttachLoadMoreHandlers(Provider);
            }
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            base.OnNavigatedFrom(e);
            DetachLoadMoreHandlers(Provider);
        }

        private static void AttachLoadMoreHandlers(AdaptiveViewModel provider)
        {
            if (provider?.ItemSource == null) { return; }
            provider.ItemSource.LoadMoreStarted -= AppServices.ShellStatus.ShowProgressBar;
            provider.ItemSource.LoadMoreCompleted -= AppServices.ShellStatus.HideProgressBar;
            provider.ItemSource.LoadMoreStarted += AppServices.ShellStatus.ShowProgressBar;
            provider.ItemSource.LoadMoreCompleted += AppServices.ShellStatus.HideProgressBar;
        }

        private static void DetachLoadMoreHandlers(AdaptiveViewModel provider)
        {
            if (provider?.ItemSource == null) { return; }
            provider.ItemSource.LoadMoreStarted -= AppServices.ShellStatus.ShowProgressBar;
            provider.ItemSource.LoadMoreCompleted -= AppServices.ShellStatus.HideProgressBar;
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            Page page = this.FindAscendant<Page>();
            Provider.IsShowTitle = page is MainPage;
        }

        public async Task Refresh(bool reset = false)
        {
            if (Provider.HasTabs && ShyHeaderListView.ItemsSource is EntityItemSource source)
            {
                await source.Refresh(reset);
            }
            else
            {
                await Provider.Refresh(reset);
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        private void RaisePropertyChangedEvent([System.Runtime.CompilerServices.CallerMemberName] string name = null)
        {
            if (name != null) { PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name)); }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e) => _ = Refresh(true);

        private async void RefreshContainer_RefreshRequested(RefreshContainer sender, RefreshRequestedEventArgs args) => await Refresh(true);
    }

    public sealed partial class AdaptiveItemStyleSelector : StyleSelector
    {
        public Style Card { get; set; }
        public Style Flat { get; set; }

        protected override Style SelectStyleCore(object item, DependencyObject container)
        {
            if (item is IndexPageMessageCardModel { IsTextCard: true, ShowEntities: false }
                || item is IndexPageOperationCardModel { OperationType: OperationType.Refresh })
            {
                return Flat ?? Card;
            }

            return Card;
        }
    }
}
