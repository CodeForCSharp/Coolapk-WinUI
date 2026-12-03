using CommunityToolkit.Mvvm.ComponentModel;
using CoolapkUWP.Services;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace CoolapkUWP.ViewModels.FeedPages
{
    /// <summary>
    /// 话题分类栏 ViewModel：加载专题分类目录并提供选中项地址解析。
    /// </summary>
    public partial class TopicColumnsViewModel : ObservableObject
    {
        private readonly List<(string Title, string Url)> _columns = new List<(string Title, string Url)>();

        public ObservableCollection<string> ColumnTitles { get; } = new ObservableCollection<string>();

        [ObservableProperty]
        public partial int SelectedColumnIndex { get; set; } = -1;

        public async Task LoadColumnsAsync()
        {
            (bool isSucceed, JsonNode result) = await AppServices.Discovery.GetIndexPageAsync("/page/dataList?url=V11_VERTICAL_TOPIC", 1);
            if (!isSucceed || result is not JsonArray array) { return; }

            _columns.Clear();
            ColumnTitles.Clear();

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
                        _columns.Add((title, url));
                        ColumnTitles.Add(title);
                    }
                }
            }

            if (_columns.Count > 0)
            {
                SelectedColumnIndex = 0;
            }
        }

        public string GetColumnUrl(int index)
            => index >= 0 && index < _columns.Count ? _columns[index].Url : null;
    }
}
