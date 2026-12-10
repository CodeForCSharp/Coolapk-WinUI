using CoolapkUWP.Models.Feeds;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;

namespace CoolapkUWP.Controls.DataTemplates
{
    public sealed partial class RelationRowsTemplates : ResourceDictionary
    {
        public RelationRowsTemplates() => InitializeComponent();

        private void VoteOptionButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement { Tag: VoteItem option })
            {
                option.Parent?.ToggleVoteOption(option);
            }
        }

        private void VoteInteractive_Tapped(object sender, TappedRoutedEventArgs e)
        {
            e.Handled = true;
        }
    }
}
