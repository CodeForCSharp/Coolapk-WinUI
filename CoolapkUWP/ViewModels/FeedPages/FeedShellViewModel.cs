using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Models.Feeds;
using CoolapkUWP.Models.Users;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using CoolapkUWP.ViewModels.Providers;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Text.Json.Nodes;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Windows.ApplicationModel.Resources;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public abstract partial class FeedShellViewModel : ObservableObject, IViewModel
    {
        protected string ID { get; set; }

        [ObservableProperty]
        public partial string Title { get; protected set; }

        [ObservableProperty]
        public partial FeedDetailModel FeedDetail { get; protected set; }

        [ObservableProperty]
        public partial List<FeedTabItem> ItemSource { get; protected set; }

        protected FeedShellViewModel(string id)
        {
            if (string.IsNullOrEmpty(id)) { throw new ArgumentException(nameof(id)); }
            ID = id;
        }

        protected virtual async Task<FeedDetailModel> GetFeedDetailAsync(string id)
        {
            (bool isSucceed, JsonNode result) = id.Contains("changeHistoryDetail") ? await AppServices.RequestClient.GetDataAsync(new Uri(UriHelper.BaseUri.ToString() + "v6/feed/" + id)) : await AppServices.RequestClient.GetDataAsync(UriHelper.GetUri(UriType.GetFeedDetail, id));
            if (!isSucceed) { return null; }

            JsonObject detail = result.AsObject();
            return detail != null ? FeedDetailModel.FromJson(detail) : null;
        }

        public abstract Task Refresh(bool reset = false);

        bool IViewModel.IsEqual(IViewModel other) => other is FeedShellViewModel model && IsEqual(model);

        public bool IsEqual(FeedShellViewModel other) => ID == other.ID;
    }

}
