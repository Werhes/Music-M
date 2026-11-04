using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using VK_UI3.Services;

namespace VK_UI3.Helpers.Animations
{
    public class AnimationsChangeImage
    {
        private Uri _currentImageSource;
        private readonly object _element;
        private readonly DispatcherQueue _dispatcherQueue;
        private readonly ImageCacheManager _cacheManager;
        private readonly Action<Bitmap> _setImageSourceAction;

        private static SemaphoreSlim _downloadSemaphore;
        private static readonly ConcurrentDictionary<Uri, Task<Bitmap>> _activeDownloads = new();
        private static int _maxConcurrentDownloads = 10;
        private static bool _enableQueue = true;

        static AnimationsChangeImage()
        {
            _maxConcurrentDownloads = CacheSettingsManager.GetMaxConcurrentDownloads();
            _enableQueue = CacheSettingsManager.IsDownloadQueueEnabled();
            _downloadSemaphore = new SemaphoreSlim(_maxConcurrentDownloads, _maxConcurrentDownloads);
        }

        public static void SetMaxConcurrentDownloads(int maxDownloads)
        {
            if (maxDownloads < 1)
                maxDownloads = 1;
            if (_maxConcurrentDownloads != maxDownloads)
            {
                _maxConcurrentDownloads = maxDownloads;
                _downloadSemaphore.Dispose();
                _downloadSemaphore = new SemaphoreSlim(maxDownloads, maxDownloads);
            }
        }

        public static void EnableQueueSystem(bool enable)
        {
            _enableQueue = enable;
        }

        private Control AnimatableElement => _element as Control;

        public AnimationsChangeImage(Image imageControl, DispatcherQueue dispatcherQueue)
        {
            _element = imageControl;
            _dispatcherQueue = dispatcherQueue;
            _cacheManager = new ImageCacheManager("photosCache", dispatcherQueue);
            _setImageSourceAction = image => imageControl.Source = image;
        }

        public AnimationsChangeImage(ImageBrush imageBrushControl, DispatcherQueue dispatcherQueue)
        {
            _element = imageBrushControl;
            _dispatcherQueue = dispatcherQueue;
            _cacheManager = new ImageCacheManager("photosCache", dispatcherQueue);
            _setImageSourceAction = image => imageBrushControl.Source = image;
        }

        public void ChangeImageWithAnimation(string newImageSourceUrl, bool forceUpdate = false, bool setColorTheme = false)
        {
            if (string.IsNullOrEmpty(newImageSourceUrl) || newImageSourceUrl == "null")
            {
                _dispatcherQueue.TryEnqueue(() => HideAnimation(null));
                return;
            }

            ChangeImageWithAnimation(new Uri(newImageSourceUrl), forceUpdate, setColorTheme);
        }

        public async void ChangeImageWithAnimation(Uri newImageSource, bool forceUpdate = false, bool setColorTheme = false)
        {
            if (newImageSource == null)
            {
                _dispatcherQueue.TryEnqueue(() => HideAnimation(null));
                return;
            }

            if (_currentImageSource != null && _currentImageSource.Equals(newImageSource) && !forceUpdate)
                return;

            _currentImageSource = newImageSource;
            _dispatcherQueue.TryEnqueue(() => HideAnimation(null));

            if (IsLocalFile(newImageSource))
            {
                var localImage = await LoadLocalImage(newImageSource);
                if (localImage != null)
                    UpdateImage(localImage);
                return;
            }

            var cachedImage = await _cacheManager.GetCachedImageAsync(newImageSource, setColorTheme);
            if (cachedImage != null)
            {
                UpdateImage(cachedImage);
                return;
            }

            await ProcessImageDownload(newImageSource, setColorTheme);
        }

        private async Task ProcessImageDownload(Uri imageUri, bool setColorTheme)
        {
            if (IsLocalFile(imageUri))
            {
                var localImage = await LoadLocalImage(imageUri);
                if (localImage != null && _currentImageSource == imageUri)
                    UpdateImage(localImage);
                return;
            }

            if (_activeDownloads.TryGetValue(imageUri, out var existingDownload))
            {
                try
                {
                    var image = await existingDownload;
                    if (image != null && _currentImageSource == imageUri)
                        UpdateImage(image);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[AnimationsChangeImage] Existing download failed for {imageUri}: {ex.Message}");
                }
                return;
            }

            var downloadTask = DownloadAndSetImage(imageUri, setColorTheme);
            _activeDownloads.TryAdd(imageUri, downloadTask);

            try
            {
                await downloadTask;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AnimationsChangeImage] Download task failed for {imageUri}: {ex.Message}");
            }
            finally
            {
                _activeDownloads.TryRemove(imageUri, out _);
            }
        }

        private static readonly HttpClient _sharedHttpClient = new HttpClient(new SocketsHttpHandler
        {
            AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
            MaxConnectionsPerServer = 10,
            ConnectTimeout = TimeSpan.FromSeconds(15)
        })
        {
            Timeout = TimeSpan.FromMinutes(2),
            DefaultRequestHeaders =
            {
                { "User-Agent", "VK-Music/1.0" }
            }
        };

        private async Task<Bitmap> DownloadAndSetImage(Uri imageUri, bool setColorTheme)
        {
            if (IsLocalFile(imageUri))
                return await LoadLocalImage(imageUri);

            if (_enableQueue)
                await _downloadSemaphore.WaitAsync();

            try
            {
                const int maxRetries = 2;
                const int delayMs = 1000;
                byte[] buffer = null;

                for (int attempt = 0; attempt <= maxRetries; attempt++)
                {
                    try
                    {
                        buffer = await _sharedHttpClient.GetByteArrayAsync(imageUri);
                        break;
                    }
                    catch (Exception ex) when (attempt < maxRetries)
                    {
                        System.Diagnostics.Debug.WriteLine($"[AnimationsChangeImage] Download attempt {attempt + 1} failed for {imageUri}: {ex.Message}. Retrying...");
                        await Task.Delay(delayMs * (attempt + 1));
                    }
                }

                if (buffer == null || buffer.Length == 0)
                    return null;

                await _cacheManager.SaveImageToCacheAsync(imageUri, buffer, setColorTheme);
                var cachedImage = await _cacheManager.GetCachedImageAsync(imageUri, setColorTheme);

                if (cachedImage != null && _currentImageSource == imageUri)
                    _dispatcherQueue.TryEnqueue(() => ShowImage(cachedImage));

                return cachedImage;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AnimationsChangeImage] Download failed for {imageUri}: {ex.GetType().Name}: {ex.Message}");
                return null;
            }
            finally
            {
                if (_enableQueue)
                    _downloadSemaphore.Release();
            }
        }

        private bool IsLocalFile(Uri uri)
        {
            return uri.IsFile ||
                   uri.Scheme.Equals("file", StringComparison.OrdinalIgnoreCase) ||
                   !uri.IsAbsoluteUri ||
                   string.IsNullOrEmpty(uri.Host);
        }

        private Task<Bitmap> LoadLocalImage(Uri fileUri)
        {
            var tcs = new TaskCompletionSource<Bitmap>();

            _dispatcherQueue.TryEnqueue(() =>
            {
                try
                {
                    string filePath = fileUri.IsFile ? fileUri.LocalPath : fileUri.ToString();
                    if (!File.Exists(filePath))
                    {
                        tcs.SetResult(null);
                        return;
                    }
                    tcs.SetResult(new Bitmap(filePath));
                }
                catch
                {
                    tcs.SetResult(null);
                }
            });

            return tcs.Task;
        }

        private void UpdateImage(Bitmap image)
        {
            _dispatcherQueue.TryEnqueue(() =>
            {
                if (AnimatableElement == null || AnimatableElement.Opacity == 0 || _currentImageSource == null)
                {
                    if (AnimatableElement != null)
                        AnimatableElement.Opacity = 0;
                    ShowImage(image);
                }
                else
                {
                    HideAnimation(image);
                }
            });
        }

        private async void HideAnimation(Bitmap newImage)
        {
            await AnimateOpacityAsync(AnimatableElement, AnimatableElement?.Opacity ?? 1.0, 0.0, 250);
            if (newImage != null)
                ShowImage(newImage);
        }

        private async void ShowImage(Bitmap image)
        {
            _setImageSourceAction?.Invoke(image);
            if (AnimatableElement != null)
                await AnimateOpacityAsync(AnimatableElement, AnimatableElement.Opacity, 1.0, 500);
        }

        private static async Task AnimateOpacityAsync(Control control, double from, double to, double durationMs)
        {
            if (control == null)
                return;

            var animation = new Animation
            {
                Duration = TimeSpan.FromMilliseconds(durationMs),
                Easing = new LinearEasing(),
                Children =
                {
                    new KeyFrame
                    {
                        Cue = new Cue(0d),
                        Setters = { new Setter(Visual.OpacityProperty, from) }
                    },
                    new KeyFrame
                    {
                        Cue = new Cue(1d),
                        Setters = { new Setter(Visual.OpacityProperty, to) }
                    }
                }
            };
            await animation.RunAsync(control);
            control.Opacity = to;
        }
    }
}
