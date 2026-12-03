using CommunityToolkit.WinUI;
using Microsoft.UI.Dispatching;
using System.Collections.Concurrent;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace CoolapkUWP.Services
{
    /// <summary>
    /// 应用内状态栏服务（标题栏排队消息 + 底部进度条），替代直接访问 App.MainPage 的静态 Helper。
    /// </summary>
    public sealed class ShellStatusService : IShellStatusService
    {
        private const int MessageDurationMs = 3000;

        private readonly ConcurrentQueue<string> _messages = new ConcurrentQueue<string>();
        private int _isShowingMessage;
        private volatile IShellStatusTarget _target;

        public bool IsShowingProgressBar { get; private set; }

        public void AttachTarget(IShellStatusTarget target) => _target = target;

        public void DetachTarget(IShellStatusTarget target)
        {
            if (ReferenceEquals(_target, target))
            {
                _target = null;
            }
        }

        public void ShowMessage(string message)
        {
            _messages.Enqueue(message);
            if (Interlocked.Exchange(ref _isShowingMessage, 1) == 0)
            {
                DispatcherQueue dispatcher = _target?.DispatcherQueue;
                if (dispatcher != null)
                {
                    _ = dispatcher.EnqueueAsync(ShowMessagesCoreAsync);
                }
                else
                {
                    DrainMessages();
                    Interlocked.Exchange(ref _isShowingMessage, 0);
                }
            }
        }

        public void ShowHttpExceptionMessage(HttpRequestException exception)
        {
            if (exception == null) { return; }

            if (exception.Message.IndexOfAny(new[] { '0', '1', '2', '3', '4', '5', '6', '7', '8', '9' }) != -1)
            {
                ShowMessage($"服务器错误： {exception.Message.Replace("Response status code does not indicate success: ", string.Empty)}");
            }
            else if (exception.Message == "An error occurred while sending the request.")
            {
                ShowMessage("无法连接网络。");
            }
            else
            {
                ShowMessage($"请检查网络连接。 {exception.Message}");
            }
        }

        public void ShowProgressBar()
        {
            IShellStatusTarget target = _target;
            _ = target?.DispatcherQueue.EnqueueAsync(() =>
            {
                IsShowingProgressBar = true;
                target.ShowProgressBar();
            });
        }

        public void ShowProgressBar(double value)
        {
            IShellStatusTarget target = _target;
            _ = target?.DispatcherQueue.EnqueueAsync(() =>
            {
                IsShowingProgressBar = true;
                target.ShowProgressBar(value);
            });
        }

        public void PausedProgressBar()
        {
            IShellStatusTarget target = _target;
            _ = target?.DispatcherQueue.EnqueueAsync(() =>
            {
                IsShowingProgressBar = true;
                target.PausedProgressBar();
            });
        }

        public void ErrorProgressBar()
        {
            IShellStatusTarget target = _target;
            _ = target?.DispatcherQueue.EnqueueAsync(() =>
            {
                IsShowingProgressBar = true;
                target.ErrorProgressBar();
            });
        }

        public void HideProgressBar()
        {
            IShellStatusTarget target = _target;
            _ = target?.DispatcherQueue.EnqueueAsync(() =>
            {
                IsShowingProgressBar = false;
                target.HideProgressBar();
            });
        }

        private async Task ShowMessagesCoreAsync()
        {
            try
            {
                while (_messages.TryDequeue(out string current))
                {
                    IShellStatusTarget target = _target;
                    if (target != null && !string.IsNullOrEmpty(current))
                    {
                        string text = $"[{_messages.Count + 1}] {current.Replace("\n", " ")}";
                        target.ShowMessage(text);
                        await Task.Delay(MessageDurationMs);
                    }
                    if (_messages.IsEmpty)
                    {
                        _target?.ShowMessage();
                    }
                }
            }
            finally
            {
                Interlocked.Exchange(ref _isShowingMessage, 0);
            }

            if (!_messages.IsEmpty && Interlocked.CompareExchange(ref _isShowingMessage, 1, 0) == 0)
            {
                DispatcherQueue dispatcher = _target?.DispatcherQueue;
                if (dispatcher != null)
                {
                    _ = dispatcher.EnqueueAsync(ShowMessagesCoreAsync);
                }
                else
                {
                    DrainMessages();
                    Interlocked.Exchange(ref _isShowingMessage, 0);
                }
            }
        }

        private void DrainMessages()
        {
            while (_messages.TryDequeue(out _)) { }
        }
    }
}
