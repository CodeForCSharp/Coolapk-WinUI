using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Services;
using CommunityToolkit.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

//https://go.microsoft.com/fwlink/?LinkId=234236 上介绍了“用户控件”项模板

namespace CoolapkUWP.Controls.DataTemplates
{
    public sealed partial class OtherDataTemplates : ResourceDictionary
    {
        public OtherDataTemplates() => InitializeComponent();

        private void OnTapped(object sender, TappedRoutedEventArgs e)
        {
            FrameworkElement element = sender as FrameworkElement;
            if (element.FindAscendant("searchPivot") == null)
            {
                _ = element.OpenLinkAsync((sender as FrameworkElement).Tag as string);
            }
        }

        private void OnKeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter || e.Key == Windows.System.VirtualKey.Space)
            {
                OnTapped(sender, null);
            }
        }

        private void UserFollowButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { Tag: ICanFollow followable })
            {
                _ = FeedActionsService.ChangeFollowAsync(followable);
            }
        }

        private void UserFollowButton_Tapped(object sender, TappedRoutedEventArgs e) => e.Handled = true;
    }
}
