using CommunityToolkit.Mvvm.ComponentModel;
using CoolapkUWP.Helpers;
using CoolapkUWP.Models;
using CoolapkUWP.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.ViewModels.FeedPages
{
    /// <summary>
    /// 数码库页面 ViewModel：负责加载产品分类与所选分类下的设备列表。
    /// </summary>
    public partial class DigitalLibraryViewModel : ObservableObject
    {
        private readonly List<(string Title, string Url)> _categories = new List<(string Title, string Url)>();
        private int _loadSeq;

        public ObservableCollection<string> CategoryTitles { get; } = new ObservableCollection<string>();
        public ObservableCollection<ProductModel> Devices { get; } = new ObservableCollection<ProductModel>();

        [ObservableProperty]
        public partial int SelectedCategoryIndex { get; set; } = -1;

        public async Task LoadCategoriesAsync()
        {
            (bool isSucceed, JsonNode result) = await AppServices.Discovery.GetIndexPageAsync("/page/dataList?url=/product/categoryList", 1);
            if (!isSucceed || result is not JsonArray array) { return; }

            _categories.Clear();
            CategoryTitles.Clear();

            foreach (JsonNode node in array)
            {
                JsonObject obj = node.AsObject();
                string title = (string)obj["title"];
                string url = (string)obj["url"];
                if (!string.IsNullOrEmpty(title) && !string.IsNullOrEmpty(url))
                {
                    _categories.Add((title, url));
                    CategoryTitles.Add(title);
                }
            }

            if (_categories.Count > 0)
            {
                SelectedCategoryIndex = 0;
            }
        }

        public async Task LoadDevicesForCategoryAsync(int index)
        {
            if (index < 0 || index >= _categories.Count) { return; }
            int seq = Interlocked.Increment(ref _loadSeq);

            string categoryUrl = _categories[index].Url;
            string inner = categoryUrl.StartsWith("/page?url=", StringComparison.Ordinal)
                ? categoryUrl.Substring("/page?url=".Length)
                : categoryUrl;

            string normalized = UriHelper.NormalizePageUri(inner);
            (bool isSucceed, JsonNode result) = await AppServices.Discovery.GetIndexPageAsync(normalized, 1);
            if (!isSucceed || result is not JsonArray array || seq != _loadSeq) { return; }

            Devices.Clear();
            foreach (JsonNode node in array)
            {
                JsonObject obj = node.AsObject();
                if ((string)obj["entityType"] == "product")
                {
                    Devices.Add(ProductModel.FromJson(obj));
                }
            }
        }
    }
}
