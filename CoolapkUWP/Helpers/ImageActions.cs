using CoolapkUWP.Helpers;
using CoolapkUWP.Models.Images;
using CoolapkUWP.Services;
using CommunityToolkit.WinUI;
using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.ApplicationModel.Resources;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;
using Windows.Foundation;
using Microsoft.UI.Xaml;

namespace CoolapkUWP.Helpers
{
    internal static class ImageActions
    {
        private static readonly Regex FileNameRegex = new Regex(@"[^/]+(?!.*/)");

        /// <summary>
        /// 根据按钮 Name 分发图片操作（复制/保存/分享/刷新/查看原图/预览）。
        /// </summary>
        public static void HandleAppBarButtonClick(FrameworkElement element)
        {
            ImageModel image = element.Tag as ImageModel;
            string name = element.Name ?? string.Empty;
            if (name.EndsWith("CopyButton", StringComparison.Ordinal))
            {
                _ = CopyPicAsync(image);
            }
            else if (name.EndsWith("SaveButton", StringComparison.Ordinal))
            {
                _ = SavePicAsync(image);
            }
            else if (name.EndsWith("ShareButton", StringComparison.Ordinal))
            {
                _ = SharePicAsync(image);
            }
            else if (name.EndsWith("RefreshButton", StringComparison.Ordinal))
            {
                image.Refresh();
            }
            else if (name.EndsWith("ShowImageButton", StringComparison.Ordinal))
            {
                _ = element.ShowImageAsync(image);
            }
            else if (name.EndsWith("OriginButton", StringComparison.Ordinal))
            {
                image.Type = ImageType.OriginImage;
            }
        }

        public static async Task<StorageFile> GetOriginImageFileAsync(ImageModel image)
        {
            StorageFile file = await AppServices.ImageCache.GetImageFileAsync(ImageType.OriginImage, image.Uri);
            if (file == null)
            {
                AppServices.ShellStatus.ShowMessage(ResourceLoader.GetForViewIndependentUse().GetString("ImageLoadError"));
            }
            return file;
        }

        public static async Task CopyPicAsync(ImageModel image)
        {
            DataPackage dataPackage = await GetImageDataPackageAsync(image, "复制图片");
            if (dataPackage != null) { Clipboard.SetContentWithOptions(dataPackage, null); }
        }

        private static DataTransferManager ShareManager;
        private static TypedEventHandler<DataTransferManager, DataRequestedEventArgs> ShareHandler;

        public static async Task SharePicAsync(ImageModel image)
        {
            DataPackage dataPackage = await GetImageDataPackageAsync(image, "分享图片");
            if (dataPackage == null) { return; }

            DataTransferManager manager = DataTransferManager.GetForCurrentView();
            if (ShareManager != null && ShareHandler != null)
            {
                ShareManager.DataRequested -= ShareHandler;
                ShareHandler = null;
            }

            TypedEventHandler<DataTransferManager, DataRequestedEventArgs> handler = null;
            handler = (_, args) =>
            {
                args.Request.Data = dataPackage;
                manager.DataRequested -= handler;
                if (ShareHandler == handler) { ShareHandler = null; }
            };
            ShareHandler = handler;
            ShareManager = manager;
            manager.DataRequested += handler;
            DataTransferManager.ShowShareUI();
        }

        public static async Task SavePicAsync(ImageModel image, string fileName = null)
        {
            StorageFile imageFile = await GetOriginImageFileAsync(image);
            if (imageFile == null) { return; }

            fileName ??= GetTitle(image.Uri);
            int dot = fileName.LastIndexOf('.');
            string baseName = dot > 0 ? fileName.Substring(0, dot) : fileName;
            FileSavePicker fileSavePicker = new FileSavePicker
            {
                SuggestedStartLocation = PickerLocationId.PicturesLibrary,
                SuggestedFileName = baseName
            };
            ((IInitializeWithWindow)(object)fileSavePicker).Initialize(App.WindowHandle);

            string fileex = dot >= 0 ? fileName.Substring(dot + 1) : "png";
            int index = fileex.IndexOfAny(new char[] { '?', '%', '&' });
            fileex = fileex.Substring(0, index == -1 ? fileex.Length : index);
            if (string.IsNullOrEmpty(fileex)) { fileex = "png"; }
            fileSavePicker.FileTypeChoices.Add($"{fileex}文件", new string[] { "." + fileex });

            StorageFile file = await fileSavePicker.PickSaveFileAsync();
            if (file != null)
            {
                using (Stream folderStream = await file.OpenStreamForWriteAsync())
                using (IRandomAccessStreamWithContentType randomAccessStream = await imageFile.OpenReadAsync())
                using (Stream imageStream = randomAccessStream.AsStreamForRead())
                {
                    await imageStream.CopyToAsync(folderStream);
                }
            }
        }

        public static async Task<DataPackage> GetImageDataPackageAsync(ImageModel image, string title, string description = null)
        {
            StorageFile file = await GetOriginImageFileAsync(image);
            if (file == null) { return null; }
            RandomAccessStreamReference bitmap = RandomAccessStreamReference.CreateFromFile(file);

            DataPackage dataPackage = new DataPackage();
            dataPackage.SetBitmap(bitmap);
            dataPackage.Properties.Title = title;
            dataPackage.Properties.Description = description ?? GetTitle(image.Uri);
            return dataPackage;
        }

        public static async Task GetImageDataPackageAsync(DataPackage dataPackage, ImageModel image, string title, string description = null)
        {
            StorageFile file = await GetOriginImageFileAsync(image);
            if (file == null) { return; }
            RandomAccessStreamReference bitmap = RandomAccessStreamReference.CreateFromFile(file);

            dataPackage.SetBitmap(bitmap);
            dataPackage.Properties.Title = title;
            dataPackage.Properties.Description = description ?? GetTitle(image.Uri);
            dataPackage.SetStorageItems(new IStorageItem[] { file });
        }

        private static string GetTitle(string url)
        {
            return FileNameRegex.IsMatch(url) ? FileNameRegex.Match(url).Value : "图片";
        }
    }
}
