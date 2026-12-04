using CommunityToolkit.Mvvm.ComponentModel;
using CoolapkUWP.Data;
using CoolapkUWP.Data.Dtos;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Models.Pages;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using CoolapkUWP.ViewModels.FeedPages;
using CoolapkUWP.ViewModels.Providers;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Windows.ApplicationModel.Resources;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

// https://go.microsoft.com/fwlink/?LinkId=234238 上介绍了"空白页"项模板

namespace CoolapkUWP.Pages.FeedPages
{
    /// <summary>
    /// 可用于自身或导航至 Frame 内部的空白页。
    /// </summary>
    public sealed partial class NotificationsPage : PivotPageBase
    {
        private readonly Dictionary<string, NotificationTabHeader> _tabHeaders = new();

        public NotificationsModel NotificationsModel => AppServices.NotificationPolling.Model;

        public NotificationsPage()
        {
            InitializeComponent();
            InitializeTabHeaders();
            NotificationsModel.PropertyChanged += NotificationsModel_PropertyChanged;
        }

        private void InitializeTabHeaders()
        {
            ResourceLoader loader = ResourceLoader.GetForViewIndependentUse("NotificationsPage");
            foreach (PivotItem item in Pivot.Items.OfType<PivotItem>())
            {
                string tag = item.Tag?.ToString() ?? string.Empty;
                if (string.IsNullOrEmpty(tag)) { continue; }
                NotificationTabHeader header = new(loader.GetString($"{tag}/Text"), GetBadgeCount(tag));
                _tabHeaders[tag] = header;
                item.Header = header;
            }
        }

        private void NotificationsModel_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            foreach (KeyValuePair<string, NotificationTabHeader> pair in _tabHeaders)
            {
                pair.Value.Count = GetBadgeCount(pair.Key);
            }
        }

        private int GetBadgeCount(string tag) => tag switch
        {
            "CommentMe" => NotificationsModel.CommentMeNum,
            "AtMe" => NotificationsModel.AtMeNum,
            "AtCommentMe" => NotificationsModel.AtCommentMeNum,
            "FeedLike" => NotificationsModel.FeedLikeNum,
            "Follow" => NotificationsModel.FollowNum,
            "Message" => NotificationsModel.MessageNum,
            _ => 0
        };

        protected override Pivot PivotControl => Pivot;

        protected override ObservableCollection<PivotItem> GetMainItems() => null;

        protected override void OnPivotLoaded() => _ = AppServices.NotificationPolling.RefreshAsync();

        protected override void NavigateToPage(PivotItem item, Frame frame)
        {
            switch (item.Tag.ToString())
            {
                case "CommentMe":
                    frame.Navigate(typeof(AdaptivePage), new AdaptiveViewModel(
                        new CoolapkListProvider(
                            (p, firstItem, lastItem) => CoolapkEndpoints.Notification.List("list", p, firstItem, lastItem),
                            a => a.Select(o => NotificationModelFactory.CreateSimple(o.AsObject())),
                            "id")));
                    break;
                case "AtMe":
                    frame.Navigate(typeof(AdaptivePage), new AdaptiveViewModel(
                        new CoolapkListProvider(
                            (p, firstItem, lastItem) => CoolapkEndpoints.Notification.List("atMeList", p, firstItem, lastItem),
                            a => DtoJson.DeserializeList<FeedDto>(a).Select(d => new FeedModel(d)),
                            "id")));
                    break;
                case "AtCommentMe":
                    frame.Navigate(typeof(AdaptivePage), new AdaptiveViewModel(
                        new CoolapkListProvider(
                            (p, firstItem, lastItem) => CoolapkEndpoints.Notification.List("atCommentMeList", p, firstItem, lastItem),
                            a => a.Select(o => NotificationModelFactory.CreateAtCommentMe(o.AsObject())),
                            "id")));
                    break;
                case "FeedLike":
                    frame.Navigate(typeof(AdaptivePage), new AdaptiveViewModel(
                        new CoolapkListProvider(
                            (p, firstItem, lastItem) => CoolapkEndpoints.Notification.List("feedLikeList", p, firstItem, lastItem),
                            a => a.Select(o => NotificationModelFactory.CreateLike(o.AsObject())),
                            "id")));
                    break;
                case "Follow":
                    frame.Navigate(typeof(AdaptivePage), new AdaptiveViewModel(
                        new CoolapkListProvider(
                            (p, firstItem, lastItem) => CoolapkEndpoints.Notification.List("contactsFollowList", p, firstItem, lastItem),
                            a => a.Select(o => NotificationModelFactory.CreateSimple(o.AsObject())),
                            "id")));
                    break;
                case "Message":
                    frame.Navigate(typeof(AdaptivePage), new AdaptiveViewModel(
                        new CoolapkListProvider(
                            (p, firstItem, lastItem) => CoolapkEndpoints.Notification.Chats(p, firstItem, lastItem),
                            a => a.Select(o => NotificationModelFactory.CreateMessage(o.AsObject())),
                            "id")));
                    break;
                default:
                    break;
            }
        }

        private async Task Refresh(bool reset = false)
        {
            await AppServices.NotificationPolling.RefreshAsync();
            if (refresh != null)
            {
                await refresh(reset);
            }
        }

        protected override void RefreshButton_Click(object sender, RoutedEventArgs e) => _ = Refresh(true);
    }

    public sealed partial class NotificationTabHeader : ObservableObject
    {
        public string Title { get; }

        [ObservableProperty]
        public partial int Count { get; set; }

        public NotificationTabHeader(string title, int count)
        {
            Title = title ?? string.Empty;
            Count = count;
        }
    }
}
