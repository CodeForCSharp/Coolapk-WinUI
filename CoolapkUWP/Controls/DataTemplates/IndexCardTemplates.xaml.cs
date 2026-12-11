using CoolapkUWP.Helpers;
using CoolapkUWP.Helpers.Controls;
using CoolapkUWP.Models;
using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Models.Images;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

//https://go.microsoft.com/fwlink/?LinkId=234236 上介绍了"用户控件"项模板

namespace CoolapkUWP.Controls.DataTemplates
{
    public sealed partial class IndexCardTemplates : ResourceDictionary
    {
        public IndexCardTemplates() => InitializeComponent();

        public static CornerRadius BottomOverlayCornerRadius
        {
            get
            {
                var r = (CornerRadius)Application.Current.Resources["OverlayCornerRadius"];
                return new CornerRadius(0, 0, r.BottomRight, r.BottomLeft);
            }
        }

        private void FlipView_SizeChanged(object sender, SizeChangedEventArgs e)
            => (sender as FrameworkElement).MaxHeight = e.NewSize.Width * 240 / 1080;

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

        private void Grid_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter || e.Key == Windows.System.VirtualKey.Space)
            {
                FrameworkElement element = sender as FrameworkElement;
                AppServices.Navigation.HandleCardTap(element, element.Tag);
            }
        }

        private void Grid_Tapped(object sender, TappedRoutedEventArgs e)
        {
            if (e != null && !UIHelper.IsOriginSource(sender, e.OriginalSource)) { return; }
            if (e != null) { e.Handled = true; }
            FrameworkElement element = sender as FrameworkElement;
            AppServices.Navigation.HandleCardTap(element, element.Tag);
        }

        private void RatingPic_Tapped(object sender, TappedRoutedEventArgs e)
        {
            if (e != null) { e.Handled = true; }
            if (sender is FrameworkElement element && element.Tag is ImageModel image)
            {
                _ = element.ShowImageAsync(image);
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            FrameworkElement element = sender as FrameworkElement;
            AppServices.Navigation.HandleCardTap(element, element.Tag);
        }

        private void RatingCard_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter || e.Key == Windows.System.VirtualKey.Space)
            {
                if (sender is FrameworkElement element)
                {
                    AppServices.Navigation.HandleCardTap(element, element.Tag);
                }
                e.Handled = true;
            }
        }

        private void RatingCard_Tapped(object sender, TappedRoutedEventArgs e)
        {
            if (sender is not FrameworkElement element) { return; }
            if ((element.DataContext as SourceFeedModel)?.IsCopyEnabled == true) { return; }
            if (!UIHelper.IsOriginSource(sender, e.OriginalSource)) { return; }

            object target = element.Tag ?? element.DataContext;
            if (AppServices.Navigation.HandleCardTap(element, target))
            {
                e.Handled = true;
            }
        }

        private void RatingTargetRow_Tapped(object sender, TappedRoutedEventArgs e)
        {
            if (sender is FrameworkElement element
                && element.Tag is SourceFeedModel feed
                && !string.IsNullOrEmpty(feed.TargetRowUrl))
            {
                e.Handled = true;
                AppServices.Navigation.HandleCardTap(element, feed.TargetRowUrl);
            }
        }

        private void SortOptionButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.Tag is SortSelectOptionModel option)
            {
                SortSelectCardModel card = option.Parent;
                if (card != null && card.SelectedIndex == option.Index)
                {
                    return;
                }

                if (card != null)
                {
                    card.SelectedIndex = option.Index;
                }

                EntityItemSource source = FindOwningEntitySource(element);
                if (source != null)
                {
                    _ = source.SwitchSortAsync(card, option);
                    return;
                }

                AppServices.Navigation.HandleCardTap(element, option);
            }
        }

        private static EntityItemSource FindOwningEntitySource(DependencyObject element)
        {
            DependencyObject current = element;
            while (current != null)
            {
                if (current is ItemsControl itemsControl && itemsControl.ItemsSource is EntityItemSource source)
                {
                    return source;
                }
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        private void SelectorLinkButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.Tag is SelectorLinkModel link)
            {
                if (link.Parent is SelectorLinkCardModel card)
                {
                    card.SelectedIndex = link.Index;
                }
                AppServices.Navigation.HandleCardTap(element, link);
            }
        }

        private async void ColorfulItem_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is not Border { Tag: string uri } border || string.IsNullOrEmpty(uri)) { return; }

            Color? color = await ImageColorHelper.GetDominantColorAsync(uri);
            if (color is Color c && border.Tag is string current && current == uri)
            {
                border.Background = new SolidColorBrush(Color.FromArgb(0x8C, c.R, c.G, c.B));
            }
        }

        private async void ImageTextCaption_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is not Border { Tag: string uri } border || string.IsNullOrEmpty(uri)) { return; }

            Color? color = await ImageColorHelper.GetDominantColorAsync(uri);
            if (color is Color c && border.Tag is string current && current == uri)
            {
                double luminance = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
                double factor = luminance > 0.42 ? 0.42 / luminance : 1.0;
                byte r = (byte)Math.Clamp((int)(c.R * factor), 36, 150);
                byte g = (byte)Math.Clamp((int)(c.G * factor), 36, 150);
                byte b = (byte)Math.Clamp((int)(c.B * factor), 36, 150);
                border.Background = new SolidColorBrush(Color.FromArgb(0xFF, r, g, b));
            }
        }
    }
}
