using System.Threading.Tasks;
using Windows.Foundation;

namespace CoolapkUWP.Services
{
    public interface IAuthService
    {
        event TypedEventHandler<string, bool> LoginChanged;
        string CurrentUid { get; }
        bool IsLoggedIn { get; }
        Task<bool> LoginAsync();
        Task<bool> LoginAsync(string uid, string userName, string token);
        Task<bool> CheckLoginAsync();
        void Logout();
    }
}
