using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Models.Pages;
using CoolapkUWP.Services;
using CoolapkUWP.ViewModels.DataSource;
using CoolapkUWP.ViewModels.Providers;
using System.Text.Json.Nodes;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public partial class ProfileFlyoutViewModel : DataSourceBase, IViewModel
    {
        private readonly CoolapkListProvider Provider;

        public string Title => throw new NotImplementedException();

        private bool isLogin;
        public bool IsLogin
        {
            get => isLogin;
            private set
            {
                if (isLogin != value)
                {
                    isLogin = value;
                    OnPropertyChanged(new PropertyChangedEventArgs(nameof(IsLogin)));
                }
            }
        }

        private ProfileDetailModel profileDetail;
        public ProfileDetailModel ProfileDetail
        {
            get => profileDetail;
            private set
            {
                if (profileDetail != value)
                {
                    profileDetail = value;
                    OnPropertyChanged(new PropertyChangedEventArgs(nameof(ProfileDetail)));
                }
            }
        }

        internal ProfileFlyoutViewModel()
        {
            Provider = new CoolapkListProvider(
                (_, __, ___) => UriHelper.GetUri(UriType.GetMyPageCard),
                GetEntities,
                "entityType");
        }

        public async Task Refresh(bool reset)
        {
            IsLogin = await AppServices.Auth.CheckLoginAsync();
            if (IsLogin)
            {
                ProfileDetail = await GetFeedDetailAsync(AppServices.Settings.Get<string>(SettingKeys.Uid));
                await Reset();
            }
            else
            {
                ProfileDetail = null;
                Clear();
            }
        }

        bool IViewModel.IsEqual(IViewModel other) => Equals(other);

        private static async Task<ProfileDetailModel> GetFeedDetailAsync(string id)
        {
            (bool isSucceed, JsonNode result) = await AppServices.RequestClient.GetDataAsync(UriHelper.GetUri(UriType.GetUserProfile, id));
            if (!isSucceed) { return null; }

            JsonObject detail = result.AsObject();
            return detail != null ? ProfileDetailModel.FromJson(detail) : null;
        }

        private IEnumerable<Entity> GetEntities(JsonArray array)
        {
            foreach (JsonNode node in array)
            {
                yield return GetEntity(node.AsObject());
            }
        }

        private static Entity GetEntity(JsonObject json)
        {
            switch ((string)json["entityType"])
            {
                case "entity_type_user_card_manager": return null;
                default:
                    if (json.TryGetPropertyValue("entityTemplate", out JsonNode entityTemplate))
                    {
                        switch ((string)entityTemplate)
                        {
                            case "imageTextGridCard":
                            case "imageSquareScrollCard":
                            case "iconScrollCard":
                            case "iconGridCard":
                            case "feedScrollCard":
                            case "imageTextScrollCard":
                            case "iconMiniLinkGridCard":
                            case "iconMiniGridCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.Others);
                            case "iconListCard":
                            case "textLinkListCard": return IndexPageHasEntitiesModel.FromJson(json, EntityType.TextLinks);
                            case "titleCard": return IndexPageOperationCardModel.FromJson(json, OperationType.ShowTitle);
                            default: return null;
                        }
                    }
                    else { return null; }
            }
        }

        protected override async Task<IList<Entity>> LoadItemsAsync(uint count)
        {
            List<Entity> Models = new List<Entity>();
            if (_currentPage <= 1)
            {
                await Provider.GetEntity(Models, _currentPage++);
            }
            return Models;
        }
    }
}
