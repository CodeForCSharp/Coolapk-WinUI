using CoolapkUWP.Controls;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Pages.BrowserPages;
using CoolapkUWP.Pages.FeedPages;
using CoolapkUWP.Pages.SettingsPages;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels;
using CoolapkUWP.ViewModels.BrowserPages;
using CoolapkUWP.ViewModels.FeedPages;
using CommunityToolkit.WinUI;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.Linq;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Resources;

namespace CoolapkUWP.Pages
{
    /// <summary>
    /// 主窗口壳层 Page：承载标题栏、NavigationView、双栏工作区与状态进度条。
    /// </summary>
    public sealed partial class MainPage : Page, IShellStatusTarget
    {
        private bool isLoaded;
        private readonly PaneSplitController _splitController;

        public MainViewModel ViewModel { get; } = new MainViewModel();

        private readonly List<(string Tag, Type Page)> _pages = new List<(string Tag, Type Page)>
        {
            ("Find", typeof(FindPage)),
            ("Home", typeof(IndexPage)),
            ("Digital", typeof(DigitalPage)),
            ("Settings", typeof(SettingsPage)),
            ("Notifications", typeof(NotificationsPage))
        };

        public MainPage()
        {
            InitializeComponent();
            AppServices.ShellStatus.AttachTarget(this);
            SearchBoxHolder.RegisterPropertyChangedCallback(Slot.IsStretchProperty, new DependencyPropertyChangedCallback(OnIsStretchProperty));
            NavigationView.RegisterPropertyChangedCallback(NavigationView.IsBackButtonVisibleProperty, new DependencyPropertyChangedCallback(OnIsBackButtonVisibleChanged));
            _splitController = new PaneSplitController(
                Workspace,
                Splitter,
                SplitterColumn,
                DetailColumn,
                DetailPane,
                DispatcherQueue,
                cursor => ProtectedCursor = cursor,
                UpdateBackButton);
            _splitController.Attach(DetailFrame);
        }

        /// <summary>按目标选择主栏或侧栏。侧栏打开时主栏保持不动。</summary>
        public Frame ResolveFrame(NavigationTarget target, Type pageType)
            => _splitController.ResolveFrame(target, pageType, NavigationViewFrame, DetailFrame);

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            AppServices.ShellStatus.AttachTarget(this);
            _splitController.Attach(DetailFrame);
            ViewModel.Activate(DispatcherQueue);
            AppTitleText.Text = ResourceLoader.GetForViewIndependentUse().GetString("AppName") ?? "酷安";
            if (!isLoaded)
            {
                NavigationView_Navigate("Home", new EntranceNavigationTransitionInfo());
                isLoaded = true;
            }
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            base.OnNavigatedFrom(e);
            AppTitleBar.SizeChanged -= AppTitleBar_SizeChanged;
            App.MainWindow.SetTitleBar(null);
            ViewModel.Deactivate();
            _splitController.Detach();
            AppServices.ShellStatus.DetachTarget(this);
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            _splitController.EnsureStartupSplitPane();
            if (App.MainWindow is not Window window) { return; }
            window.SetTitleBar(DragRegion);

            AppTitleBar.SizeChanged -= AppTitleBar_SizeChanged;
            AppTitleBar.SizeChanged += AppTitleBar_SizeChanged;
            UpdateAppTitle(window.AppWindow.TitleBar);
        }

        private void AppTitleBar_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateAppTitle(App.MainWindow?.AppWindow.TitleBar);

        public string GetAppTitleFromSystem => Package.Current.DisplayName;

        private void OnIsStretchProperty(DependencyObject sender, DependencyProperty dp)
        {
            if (sender is Slot)
            {
                UpdateAppTitleIcon();
            }
        }

        private void OnIsBackButtonVisibleChanged(DependencyObject sender, DependencyProperty dp)
        {
            UpdateLeftPaddingColumn();
            UpdateAppTitleIcon();
        }

        private void NavigationView_Navigate(string NavItemTag, NavigationTransitionInfo TransitionInfo, object vs = null)
        {
            Type _page = null;

            (string Tag, Type Page) item = _pages.FirstOrDefault(p => p.Tag.Equals(NavItemTag, StringComparison.Ordinal));
            _page = item.Page;
            Type PreNavPageType = NavigationViewFrame.CurrentSourcePageType;

            if (_page != null && !Equals(PreNavPageType, _page))
            {
                _ = NavigationViewFrame.Navigate(_page, vs, TransitionInfo);
            }
        }

        private void NavigationView_BackRequested(NavigationView sender, NavigationViewBackRequestedEventArgs args) => _ = TryGoBack();

        private void NavigationView_ItemInvoked(NavigationView sender, NavigationViewItemInvokedEventArgs args)
        {
            if (args.InvokedItemContainer != null)
            {
                string NavItemTag = args.InvokedItemContainer.Tag.ToString();
                NavigationView_Navigate(NavItemTag, args.RecommendedNavigationTransitionInfo);
            }
        }

        private bool TryGoBack()
        {
            if (!DispatcherQueue.HasThreadAccess)
            { return false; }

            // 侧栏有自己的返回栈，先退出当前这篇，再退主栏。
            if (PaneNavigation.CanGoBack())
            {
                PaneNavigation.GoBack();
                return true;
            }

            if (!NavigationViewFrame.CanGoBack)
            { return false; }

            if (NavigationView.IsPaneOpen &&
                (NavigationView.DisplayMode == NavigationViewDisplayMode.Compact ||
                 NavigationView.DisplayMode == NavigationViewDisplayMode.Minimal))
            { return false; }

            NavigationViewFrame.GoBack();
            return true;
        }

        private void UpdateBackButton()
        {
            bool detailHasContent = PaneNavigation.IsDetailOpen && DetailFrame.Content is not null and not DetailPlaceholderPage;
            bool canGoBack = NavigationViewFrame.CanGoBack || detailHasContent;
            NavigationView.IsBackEnabled = canGoBack;
            NavigationView.IsBackButtonVisible = canGoBack
                ? NavigationViewBackButtonVisible.Visible
                : NavigationViewBackButtonVisible.Collapsed;
            bool detailCanGoBack = PaneNavigation.CanGoBack();
            DetailBackButton.IsEnabled = detailCanGoBack;
            DetailBackButton.Visibility = detailCanGoBack ? Visibility.Visible : Visibility.Collapsed;
            // 占位页没有标题栏，不能因此把浮动的返回和关闭显出来。
            DetailCommands.Visibility = detailHasContent && !PaneNavigation.HasPageHeader(DetailFrame.Content as DependencyObject)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void On_DetailNavigated(object _, NavigationEventArgs e)
        {
            if (e.Content == null && !DetailFrame.CanGoBack)
            {
                PaneNavigation.SetOpen(false);
            }
            else if (e.Content is Page page)
            {
                page.Loaded += OnDetailPageLoaded;
            }
            UpdateBackButton();
        }

        private void OnDetailPageLoaded(object sender, RoutedEventArgs e)
        {
            if (sender is Page page) { page.Loaded -= OnDetailPageLoaded; }
            UpdateBackButton();
        }

        private void DetailBackButton_Click(object sender, RoutedEventArgs e) => PaneNavigation.GoBack();

        private void DetailCloseButton_Click(object sender, RoutedEventArgs e) => PaneNavigation.Close();

        private void On_Navigated(object _, NavigationEventArgs e)
        {
            // 切到首页、发现这类栏目时，侧栏里的上一条动态不再对应新列表，回到占位页。
            if (PaneNavigation.IsSection(e.SourcePageType) && PaneNavigation.IsDetailOpen)
            {
                PaneNavigation.ShowPlaceholder();
            }
            UpdateBackButton();
            if (NavigationViewFrame.SourcePageType != null)
            {
                (string Tag, Type Page) item = _pages.FirstOrDefault(p => p.Page == e.SourcePageType);
                if (item.Tag != null)
                {
                    NavigationViewItem SelectedItem = NavigationView.MenuItems
                        .OfType<NavigationViewItem>()
                        .FirstOrDefault(n => n.Tag.Equals(item.Tag))
                            ?? NavigationView.FooterMenuItems
                                .OfType<NavigationViewItem>()
                                .FirstOrDefault(n => n.Tag.Equals(item.Tag));
                    NavigationView.SelectedItem = SelectedItem;
                }
            }
            AppServices.ShellStatus.HideProgressBar();
        }

        private void NavigationViewControl_PaneClosing(NavigationView sender, NavigationViewPaneClosingEventArgs args) => UpdateLeftPaddingColumn();

        private void NavigationViewControl_PaneOpening(NavigationView sender, object args) => UpdateLeftPaddingColumn();

        private void UpdateLeftPaddingColumn()
        {
            LeftPaddingColumn.Width = NavigationView.PaneDisplayMode == NavigationViewPaneDisplayMode.Top
                ? NavigationView.IsBackButtonVisible != NavigationViewBackButtonVisible.Collapsed
                    ? new GridLength(48) : new GridLength(0)
                    : NavigationView.DisplayMode == NavigationViewDisplayMode.Minimal
                        ? NavigationView.IsPaneOpen ? new GridLength(72)
                        : NavigationView.IsPaneToggleButtonVisible
                            ? NavigationView.IsBackButtonVisible != NavigationViewBackButtonVisible.Collapsed
                            ? new GridLength(88) : new GridLength(48)
                                : NavigationView.IsBackButtonVisible != NavigationViewBackButtonVisible.Collapsed
                                ? new GridLength(48) : new GridLength(0)
                                    : NavigationView.IsBackButtonVisible != NavigationViewBackButtonVisible.Collapsed
                                    ? new GridLength(48) : new GridLength(0);
        }

        private void NavigationViewControl_DisplayModeChanged(NavigationView sender, NavigationViewDisplayModeChangedEventArgs args)
        {
            UpdateLeftPaddingColumn();
            UpdateAppTitleIcon();
        }

        private void UpdateAppTitleIcon()
        {
            AppTitleIcon.Margin = SearchBoxHolder.IsStretch
                && NavigationView.PaneDisplayMode != NavigationViewPaneDisplayMode.Top
                && NavigationView.DisplayMode != NavigationViewDisplayMode.Minimal
                    ? NavigationView.IsBackButtonVisible == NavigationViewBackButtonVisible.Visible
                        ? new Thickness(0, 0, 16, 0)
                        : new Thickness(28.5, 0, 28, 0)
                    : NavigationView.IsBackButtonVisible == NavigationViewBackButtonVisible.Visible
                        || (NavigationView.DisplayMode == NavigationViewDisplayMode.Minimal
                            && NavigationView.PaneDisplayMode != NavigationViewPaneDisplayMode.Top
                            && NavigationView.IsPaneToggleButtonVisible)
                        ? new Thickness(0, 0, 16, 0)
                        : new Thickness(16, 0, 16, 0);
        }

        private void UpdateAppTitle(Microsoft.UI.Windowing.AppWindowTitleBar titleBar)
        {
            if (titleBar is null) { return; }

            // 给系统的最小化/最大化/关闭按钮预留右上角空间。
            // RightInset 是物理像素，需除以缩放比例换算成 XAML 的逻辑像素。
            double scale = AppTitleBar.XamlRoot?.RasterizationScale ?? 1;
            if (scale <= 0) { scale = 1; }
            RightPaddingColumn.Width = new GridLength(titleBar.RightInset / scale);
        }

        private void MenuFlyoutItem_Click(object sender, RoutedEventArgs e)
        {
            switch ((sender as FrameworkElement).Tag.ToString())
            {
                case "Login":
                    _ = this.NavigateAsync(typeof(BrowserPage), new BrowserViewModel(UriHelper.LoginUri));
                    break;
                case "Logout":
                    ViewModel.Logout();
                    break;
                case "Settings":
                    NavigationView_Navigate("Settings", new EntranceNavigationTransitionInfo());
                    break;
                case "CreateFeed":
                    CreateFeedControl.ShowCreateFeed(this);
                    break;
            }
        }

        #region 搜索框

        private void AutoSuggestBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            if (args.Reason == AutoSuggestionBoxTextChangeReason.UserInput)
            {
                _ = ViewModel.UpdateSearchSuggestionsAsync(sender.Text);
            }
        }

        private void AutoSuggestBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
        {
            if (args.ChosenSuggestion is AppModel app)
            {
                _ = this.NavigateAsync(typeof(BrowserPage), new BrowserViewModel($"https://www.coolapk.com{app.Url}"));
            }
            else if (args.ChosenSuggestion is SearchWord word)
            {
                _ = this.NavigateAsync(typeof(SearchingPage), new SearchingViewModel(word.ToString(), word.Glyph == "\uE77B" ? 1 : -1));
            }
            else if (args.ChosenSuggestion is null && !string.IsNullOrEmpty(sender.Text))
            {
                _ = this.NavigateAsync(typeof(SearchingPage), new SearchingViewModel(sender.Text));
            }
        }

        #endregion

        #region 状态栏

        public void ShowProgressBar()
        {
            _ = DispatcherQueue.EnqueueAsync(() =>
            {
                ProgressBar.Visibility = Visibility.Visible;
                ProgressBar.IsIndeterminate = true;
                ProgressBar.ShowError = false;
                ProgressBar.ShowPaused = false;
            });
        }

        public void ShowProgressBar(double value)
        {
            _ = DispatcherQueue.EnqueueAsync(() =>
            {
                ProgressBar.Visibility = Visibility.Visible;
                ProgressBar.IsIndeterminate = false;
                ProgressBar.ShowError = false;
                ProgressBar.ShowPaused = false;
                ProgressBar.Value = value;
            });
        }

        public void PausedProgressBar()
        {
            _ = DispatcherQueue.EnqueueAsync(() =>
            {
                ProgressBar.Visibility = Visibility.Visible;
                ProgressBar.IsIndeterminate = true;
                ProgressBar.ShowError = false;
                ProgressBar.ShowPaused = true;
            });
        }

        public void ErrorProgressBar()
        {
            _ = DispatcherQueue.EnqueueAsync(() =>
            {
                ProgressBar.Visibility = Visibility.Visible;
                ProgressBar.IsIndeterminate = true;
                ProgressBar.ShowPaused = false;
                ProgressBar.ShowError = true;
            });
        }

        public void HideProgressBar()
        {
            _ = DispatcherQueue.EnqueueAsync(() =>
            {
                ProgressBar.Visibility = Visibility.Collapsed;
                ProgressBar.IsIndeterminate = false;
                ProgressBar.ShowError = false;
                ProgressBar.ShowPaused = false;
                ProgressBar.Value = 0;
            });
        }

        public void ShowMessage(string message = null)
        {
            _ = DispatcherQueue.EnqueueAsync(() =>
            {
                AppTitleText.Text = message ?? ResourceLoader.GetForViewIndependentUse().GetString("AppName") ?? "酷安";
                App.MainWindow.Title = message ?? string.Empty;
            });
        }

        #endregion
    }
}
