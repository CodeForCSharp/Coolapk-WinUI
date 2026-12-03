using CoolapkUWP.ViewModels.DataSource;

namespace CoolapkUWP.ViewModels
{
    /// <summary>
    /// 纯数据化的列表标签描述（标题 + 对应数据源），避免 ViewModel 依赖 UI 控件类型。
    /// </summary>
    [WinRT.GeneratedBindableCustomProperty]
    public sealed partial class FeedTabItem
    {
        public string Header { get; set; }
        public EntityItemSource ItemSource { get; set; }
    }
}
