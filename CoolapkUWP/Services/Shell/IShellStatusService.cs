using System.Net.Http;

namespace CoolapkUWP.Services
{
    public interface IShellStatusService
    {
        bool IsShowingProgressBar { get; }
        void AttachTarget(IShellStatusTarget target);
        void DetachTarget(IShellStatusTarget target);
        void ShowMessage(string message);
        void ShowHttpExceptionMessage(HttpRequestException exception);
        void ShowProgressBar();
        void ShowProgressBar(double value);
        void PausedProgressBar();
        void ErrorProgressBar();
        void HideProgressBar();
    }
}
