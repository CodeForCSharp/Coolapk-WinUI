using CommunityToolkit.Mvvm.ComponentModel;
using CoolapkUWP.Models;
using CoolapkUWP.Services;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.ViewModels.FeedPages
{
    public partial class TopicColumnTab : ObservableObject
    {
        public string Title { get; }
        public string Url { get; }

        [ObservableProperty]
        public partial bool IsSelected { get; set; }

        public Brush ItemBackground => IsSelected
            ? (Brush)Application.Current.Resources["ProductCardBackgroundBrush"]
            : new SolidColorBrush(Colors.Transparent);

        public Brush ItemForeground => (Brush)Application.Current.Resources[IsSelected
            ? "CoolapkAccentBrush"
            : "TextFillColorSecondaryBrush"];

        public TopicColumnTab(string title, string url)
        {
            Title = title;
            Url = url;
        }

        partial void OnIsSelectedChanged(bool value)
        {
            OnPropertyChanged(nameof(ItemBackground));
            OnPropertyChanged(nameof(ItemForeground));
        }
    }

    /// <summary>
    /// 话题分类栏 ViewModel：加载左侧专题分类目录及右侧对应分类的话题网格，支持分页加载。
    /// </summary>
    public partial class TopicColumnsViewModel : ObservableObject
    {
        private int _loadSeq;
        private int _currentPage = 1;
        private bool _hasMore = true;
        private string _firstItem;
        private string _lastItem;

        public ObservableCollection<TopicColumnTab> Columns { get; } = new ObservableCollection<TopicColumnTab>();
        public ObservableCollection<TopicModel> Topics { get; } = new ObservableCollection<TopicModel>();

        [ObservableProperty]
        public partial int SelectedColumnIndex { get; set; } = -1;

        [ObservableProperty]
        public partial bool IsLoading { get; set; }

        public bool HasMore => _hasMore;

        public bool ShowEmpty => !IsLoading && Topics.Count == 0 && SelectedColumnIndex >= 0;

        public bool ShowInitialLoading => IsLoading && Topics.Count == 0;

        public async Task LoadColumnsAsync()
        {
            (bool isSucceed, JsonNode result) = await AppServices.Discovery.GetIndexPageAsync("/page/dataList?url=V11_VERTICAL_TOPIC", 1);
            if (!isSucceed || result is not JsonArray array) { return; }

            Columns.Clear();

            foreach (JsonNode node in array)
            {
                JsonObject obj = node.AsObject();
                if ((string)obj["entityTemplate"] != "verticalColumnsFullPageCard") { continue; }
                if (obj["entities"] is not JsonArray entities) { continue; }

                foreach (JsonNode entity in entities)
                {
                    JsonObject col = entity.AsObject();
                    string title = (string)col["title"];
                    string url = (string)col["url"];
                    if (!string.IsNullOrEmpty(title) && !string.IsNullOrEmpty(url))
                    {
                        Columns.Add(new TopicColumnTab(title, url));
                    }
                }
            }

            if (Columns.Count > 0)
            {
                await SelectColumnAsync(0);
            }
        }

        public async Task SelectColumnAsync(int index)
        {
            if (index < 0 || index >= Columns.Count) { return; }

            SelectedColumnIndex = index;
            for (int i = 0; i < Columns.Count; i++)
            {
                Columns[i].IsSelected = i == index;
            }

            int seq = Interlocked.Increment(ref _loadSeq);
            _currentPage = 1;
            _hasMore = true;
            _firstItem = null;
            _lastItem = null;
            Topics.Clear();
            OnPropertyChanged(nameof(ShowEmpty));
            OnPropertyChanged(nameof(ShowInitialLoading));

            await LoadPageAsync(Columns[index], 1, seq);
        }

        public async Task LoadMoreAsync()
        {
            if (IsLoading || !_hasMore || SelectedColumnIndex < 0 || SelectedColumnIndex >= Columns.Count)
            {
                return;
            }

            int seq = _loadSeq;
            await LoadPageAsync(Columns[SelectedColumnIndex], _currentPage + 1, seq);
        }

        private async Task LoadPageAsync(TopicColumnTab tab, int page, int seq)
        {
            IsLoading = true;
            OnPropertyChanged(nameof(ShowEmpty));
            OnPropertyChanged(nameof(ShowInitialLoading));
            try
            {
                Uri uri = CoolapkEndpoints.Discovery.ResolveListUri(
                    tab.Url,
                    tab.Title,
                    page: page,
                    firstItem: _firstItem,
                    lastItem: _lastItem,
                    preferDataList: true);

                (bool isSucceed, JsonNode result) = await AppServices.RequestClient.GetDataAsync(uri);
                if (seq != _loadSeq) { return; }

                if (!isSucceed || result is not JsonArray array || array.Count == 0)
                {
                    _hasMore = false;
                    return;
                }

                if (string.IsNullOrEmpty(_firstItem))
                {
                    _firstItem = CoolapkRequestClient.GetId(array[0], "entityId");
                }
                _lastItem = CoolapkRequestClient.GetId(array[^1], "entityId");

                int added = 0;
                foreach (JsonNode node in array)
                {
                    if (node is not JsonObject obj) { continue; }
                    added += CollectTopics(obj);
                }

                _currentPage = page;
                if (added == 0)
                {
                    _hasMore = false;
                }
            }
            finally
            {
                if (seq == _loadSeq)
                {
                    IsLoading = false;
                    OnPropertyChanged(nameof(ShowEmpty));
                    OnPropertyChanged(nameof(ShowInitialLoading));
                }
            }
        }

        private int CollectTopics(JsonObject obj)
        {
            int count = 0;
            string entityType = (string)obj["entityType"];
            if (string.Equals(entityType, "topic", StringComparison.OrdinalIgnoreCase))
            {
                Topics.Add(TopicModel.FromJson(obj));
                return 1;
            }

            if (obj["entities"] is JsonArray nested)
            {
                foreach (JsonNode child in nested)
                {
                    if (child is JsonObject childObj
                        && string.Equals((string)childObj["entityType"], "topic", StringComparison.OrdinalIgnoreCase))
                    {
                        Topics.Add(TopicModel.FromJson(childObj));
                        count++;
                    }
                }
            }

            return count;
        }
    }
}
