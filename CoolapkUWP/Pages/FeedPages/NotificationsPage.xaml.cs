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
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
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
        private NotificationsModel _notificationsModel = NotificationsModel.Instance;
        public NotificationsModel NotificationsModel
        {
            get => _notificationsModel;
            set
            {
                if (_notificationsModel != value)
                {
                    _notificationsModel = value;
                    RaisePropertyChangedEvent();
                }
            }
        }

        public NotificationsPage() => InitializeComponent();

        protected override Pivot PivotControl => Pivot;

        protected override ObservableCollection<PivotItem> GetMainItems() => null;

        protected override void OnPivotLoaded() => _ = NotificationsModel?.Update();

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
            await NotificationsModel?.Update();
            if (refresh != null)
            {
                await refresh(reset);
            }
        }

        protected override void RefreshButton_Click(object sender, RoutedEventArgs e) => _ = Refresh(true);
    }
}
