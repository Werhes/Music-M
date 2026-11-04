using Avalonia.Media.Imaging;
using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using VK_UI3.DB;
using VK_UI3.Services;

namespace VK_UI3.Helpers.Animations
{
    public class ImageCacheManager
    {
        private readonly string _cacheFolderPath;
        private readonly DispatcherQueue _dispatcherQueue;
        private const int ClearFileThresholdMinutes = 5;

        public ImageCacheManager(string cacheFolderName, DispatcherQueue dispatcherQueue)
        {
            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            _cacheFolderPath = Path.Combine(appDataPath, "VKMMKZ", cacheFolderName);
            _dispatcherQueue = dispatcherQueue;

            if (!Directory.Exists(_cacheFolderPath))
            {
                Directory.CreateDirectory(_cacheFolderPath);
            }
        }

        public async Task<Bitmap> GetCachedImageAsync(Uri imageUri, bool setColorTheme = false)
        {
            if (imageUri == null)
                return null;

            if (!CacheSettingsManager.IsImageCacheEnabled())
                return null;

            if (imageUri.IsFile || File.Exists(imageUri.LocalPath))
            {
                return await LoadBitmapFromPathAsync(imageUri.IsFile ? imageUri.LocalPath : imageUri.ToString()).ConfigureAwait(false);
            }

            string cacheFilePath = GetCachedFilePath(imageUri);
            if (File.Exists(cacheFilePath))
            {
                return await LoadBitmapFromPathAsync(cacheFilePath).ConfigureAwait(false);
            }

            return null;
        }

        public async Task SaveImageToCacheAsync(Uri imageUri, byte[] imageData, bool setColorTheme = false)
        {
            if (imageUri == null || imageData == null || imageData.Length == 0)
                return;

            if (!CacheSettingsManager.IsImageCacheEnabled())
                return;

            string cacheFilePath = GetCachedFilePath(imageUri);
            await File.WriteAllBytesAsync(cacheFilePath, imageData).ConfigureAwait(false);

            _ = CheckAndDeleteOldFilesAsync();
        }

        private Task<Bitmap> LoadBitmapFromPathAsync(string path)
        {
            var tcs = new TaskCompletionSource<Bitmap>();

            _dispatcherQueue.TryEnqueue(() =>
            {
                try
                {
                    if (!File.Exists(path))
                    {
                        tcs.SetResult(null);
                        return;
                    }
                    tcs.SetResult(new Bitmap(path));
                }
                catch
                {
                    tcs.SetResult(null);
                }
            });

            return tcs.Task;
        }

        private string GetCachedFilePath(Uri imageUri)
        {
            string hash = ComputeSHA256Hash(imageUri.ToString());
            return Path.Combine(_cacheFolderPath, hash);
        }

        private async Task CheckAndDeleteOldFilesAsync()
        {
            await Task.Run(() =>
            {
                var lastClearSetting = SettingsTable.GetSetting("timeLastClear");
                if (lastClearSetting == null || !DateTime.TryParse(lastClearSetting.settingValue, out DateTime lastClearTime))
                {
                    SettingsTable.SetSetting("timeLastClear", DateTime.Now.ToString());
                    return;
                }

                if ((DateTime.Now - lastClearTime).TotalMinutes < ClearFileThresholdMinutes)
                    return;

                int cacheSizeMb = CacheSettingsManager.GetPhotoCacheSizeMb();
                long maxCacheSizeBytes = cacheSizeMb * 1024L * 1024L;
                if (!Directory.Exists(_cacheFolderPath))
                    return;

                DirectoryInfo directoryInfo = new DirectoryInfo(_cacheFolderPath);
                FileInfo[] files = directoryInfo.GetFiles();
                long currentCacheSize = files.Sum(f => f.Length);
                int maxFiles = CacheSettingsManager.GetImageCacheMaxFiles();

                if (currentCacheSize > maxCacheSizeBytes || files.Length > maxFiles)
                {
                    foreach (var file in files.OrderBy(f => f.CreationTime))
                    {
                        if ((DateTime.Now - file.CreationTime).TotalMinutes < ClearFileThresholdMinutes)
                            continue;

                        try
                        {
                            currentCacheSize -= file.Length;
                            file.Delete();
                        }
                        catch
                        {
                        }

                        if (currentCacheSize <= maxCacheSizeBytes && new DirectoryInfo(_cacheFolderPath).GetFiles().Length <= maxFiles)
                            break;
                    }
                }

                SettingsTable.SetSetting("timeLastClear", DateTime.Now.ToString());
            }).ConfigureAwait(false);
        }

        private string ComputeSHA256Hash(string rawData)
        {
            using (SHA256 sha256Hash = SHA256.Create())
            {
                byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(rawData));
                return BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();
            }
        }
    }
}
