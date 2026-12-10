using CoolapkUWP.Models.Images;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Threading;
using System.Threading.Tasks;
using Windows.Storage;

namespace CoolapkUWP.Services
{
    public interface IImageCacheService
    {
        BitmapImage NoPic { get; }
        void SetDecodeSemaphore(int initialCount);
        Task<BitmapImage> GetImageAsync(ImageType type, string url, bool isForce = false, int decodePixelWidth = 0, bool bypassCache = false, CancellationToken cancellationToken = default);
        Task<StorageFile> GetImageFileAsync(ImageType type, string url);
        Task<BitmapImage> GetBitmapAsync(Uri uri, int decodePixelWidth, bool bypassCache = false, CancellationToken cancellationToken = default);
        Task<StorageFile> GetFileFromCacheAsync(Uri uri);
        Task RemoveAsync(Uri[] uris);
        Task ClearAsync();
    }
}
