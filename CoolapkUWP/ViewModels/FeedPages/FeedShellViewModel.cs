using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public abstract partial class FeedShellViewModel : ObservableObject, IViewModel
    {
        private EntityItemSource _earlyTab;

        protected string ID { get; set; }

        [ObservableProperty]
        public partial string Title { get; protected set; }

        [ObservableProperty]
        public partial FeedDetailModel FeedDetail { get; protected set; }

        [ObservableProperty]
        public partial List<FeedTabItem> ItemSource { get; protected set; }

        public bool HasLoaded => FeedDetail != null && ItemSource != null;

        protected FeedShellViewModel(string id)
        {
            if (string.IsNullOrEmpty(id)) { throw new ArgumentException(nameof(id)); }
            ID = id;
        }

        protected abstract EntityItemSource BuildTabs(List<FeedTabItem> tabs);

        protected EntityItemSource AddTab(List<FeedTabItem> tabs, string header, EntityItemSource source)
        {
            source.LoadMoreStarted -= AppServices.ShellStatus.ShowProgressBar;
            source.LoadMoreCompleted -= AppServices.ShellStatus.HideProgressBar;
            source.LoadMoreStarted += AppServices.ShellStatus.ShowProgressBar;
            source.LoadMoreCompleted += AppServices.ShellStatus.HideProgressBar;
            tabs.Add(new FeedTabItem { Header = header, ItemSource = source });
            return source;
        }

        protected virtual EntityItemSource CreateEarlyTab() => null;

        protected EntityItemSource TakeEarlyTab()
        {
            EntityItemSource tab = _earlyTab;
            _earlyTab = null;
            return tab;
        }

        protected virtual async Task<FeedDetailModel> GetFeedDetailAsync(string id)
        {
            (bool isSucceed, JsonNode result) = await AppServices.Feeds.GetDetailAsync(id);
            if (!isSucceed) { return null; }

            JsonObject detail = result.AsObject();
            return detail != null ? FeedDetailModel.FromJson(detail) : null;
        }

        public virtual async Task Refresh(bool reset = false)
        {
            if (FeedDetail == null || reset)
            {
                EntityItemSource early = CreateEarlyTab();
                Task earlyTask = Task.CompletedTask;
                if (early != null)
                {
                    early.LoadMoreStarted += AppServices.ShellStatus.ShowProgressBar;
                    early.LoadMoreCompleted += AppServices.ShellStatus.HideProgressBar;
                    earlyTask = early.Refresh(true);
                }
                _earlyTab = early;

                FeedDetail = await GetFeedDetailAsync(ID);
                if (FeedDetail == null) { return; }
                Title = FeedDetail.Title;
                List<FeedTabItem> tabs = new List<FeedTabItem>();
                EntityItemSource firstTab = BuildTabs(tabs);
                ItemSource = tabs;
                if (firstTab == null) { return; }
                if (firstTab == early) { await earlyTask; }
                else { await firstTab.Refresh(reset); }
            }
            else
            {
                EntityItemSource source = ItemSource?.FirstOrDefault()?.ItemSource as EntityItemSource;
                if (source != null) { await source.Refresh(reset); }
            }
        }

        bool IViewModel.IsEqual(IViewModel other) => other is FeedShellViewModel model && IsEqual(model);

        public bool IsEqual(FeedShellViewModel other) => ID == other.ID;
    }
}
