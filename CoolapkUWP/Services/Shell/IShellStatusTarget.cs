using Microsoft.UI.Dispatching;

namespace CoolapkUWP.Services
{
    /// <summary>
    /// 主窗口壳层的状态展示目标（消息与底部进度条），由 MainPage 实现并注册到 ShellStatusService。
    /// </summary>
    public interface IShellStatusTarget
    {
        DispatcherQueue DispatcherQueue { get; }
        void ShowProgressBar();
        void ShowProgressBar(double value);
        void PausedProgressBar();
        void ErrorProgressBar();
        void HideProgressBar();
        void ShowMessage(string message = null);
    }
}
