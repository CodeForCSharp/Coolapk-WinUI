using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Pages.BrowserPages;
using CoolapkUWP.Pages.FeedPages;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.BrowserPages;
using CoolapkUWP.ViewModels.FeedPages;
using System;
using System.Windows.Input;

namespace CoolapkUWP.Controls.DataTemplates
{
    public abstract class TemplateCommandBase : ICommand
    {
        public event EventHandler CanExecuteChanged { add { } remove { } }

        public bool CanExecute(object parameter) => true;

        public abstract void Execute(object parameter);

        protected static void DisableCopy(object target)
        {
            if (target is ICanCopy copyable)
            {
                copyable.IsCopyEnabled = false;
            }
        }
    }

    public sealed partial class CopyTextCommand : TemplateCommandBase
    {
        public override void Execute(object parameter)
        {
            if (parameter is string text && !string.IsNullOrEmpty(text))
            {
                ClipboardHelper.SetText(text);
            }
        }
    }

    public sealed partial class OpenLinkCommand : TemplateCommandBase
    {
        public override void Execute(object parameter)
        {
            if (parameter is string url && !string.IsNullOrEmpty(url))
            {
                _ = AppServices.Navigation.OpenLinkAsync(App.MainPage, url);
            }
        }
    }

    public sealed partial class OpenBrowserCommand : TemplateCommandBase
    {
        public override void Execute(object parameter)
        {
            if (parameter is string url && !string.IsNullOrEmpty(url))
            {
                _ = AppServices.Navigation.NavigateAsync(App.MainPage, typeof(BrowserPage), new BrowserViewModel(url));
            }
        }
    }

    public sealed partial class LikeFeedCommand : TemplateCommandBase
    {
        public override void Execute(object parameter)
        {
            DisableCopy(parameter);
            if (parameter is ICanLike likeable)
            {
                _ = FeedActionsService.ChangeLikeAsync(likeable);
            }
        }
    }

    public sealed partial class FollowEntityCommand : TemplateCommandBase
    {
        public override void Execute(object parameter)
        {
            if (parameter is ICanFollow followable)
            {
                _ = FeedActionsService.ChangeFollowAsync(followable);
            }
        }
    }

    public sealed partial class ReplyFeedCommand : TemplateCommandBase
    {
        public override void Execute(object parameter)
        {
            DisableCopy(parameter);
            if (parameter is FeedModelBase feed)
            {
                CreateFeedControl.ShowReply(App.MainPage, feed.ID, CreateFeedType.Reply);
            }
            else if (parameter is FeedReplyModel reply)
            {
                CreateFeedControl.ShowReply(App.MainPage, reply.ID, CreateFeedType.ReplyReply);
            }
        }
    }

    public sealed partial class ShowRepliesCommand : TemplateCommandBase
    {
        public override void Execute(object parameter)
        {
            if (parameter is FeedReplyModel reply)
            {
                _ = AppServices.Navigation.NavigateAsync(
                    App.MainPage,
                    typeof(AdaptivePage),
                    AdaptiveViewModel.GetReplyListProvider(reply.ID.ToString(), reply));
            }
        }
    }

    public sealed partial class DisableCopyCommand : TemplateCommandBase
    {
        public override void Execute(object parameter) => DisableCopy(parameter);
    }
}
