using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MusicX.Core.Services;
using MusicX.Services;
using MusicX.Services.Player;
using MusicX.Services.Player.Sources;
using VK_UI3.Services.Player;
using NLog;
using StatSlyLib.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using VK_UI3.DB;
using VK_UI3.DownloadTrack;
using VK_UI3.Helpers;
using VK_UI3.Services;
using VK_UI3.ViewModels.Controls;
using VK_UI3.VKs.Ext;
using VkNet.Abstractions;
using VkNet.AudioBypassService.Abstractions;
using VkNet.AudioBypassService.Extensions;
using VkNet.AudioBypassService.Models.Auth;
using VkNet.Extensions.DependencyInjection;
using Windows.Win32;

namespace VK_UI3
{
    /// <summary>
    /// Provides application-specific behavior to supplement the default Application class.
    /// </summary>
    public partial class App : Application
    {


        public static readonly IHost _host = Host.CreateDefaultBuilder()
        .ConfigureAppConfiguration(c =>
        {
            c.SetBasePath(AppContext.BaseDirectory);
        })
        .ConfigureServices(services =>
        {
            services.AddAudioBypass();
            services.AddVkNet();

            services.AddSingleton<IVkTokenStore, RegistryTokenStore>();
            services.AddSingleton<IDeviceIdStore, RegistryTokenStore>();
            services.AddSingleton<IExchangeTokenStore, RegistryTokenStore>();
            services.AddSingleton(LogManager.Setup().GetLogger("Common"));
            services.AddSingleton<IAsyncCaptchaSolver, CaptchaSolverService>();
            services.AddSingleton<TokenChecker>();

            services.AddSingleton<VkService>();
            services.AddSingleton(s => new BackendConnectionService(s.GetRequiredService<Logger>(), StaticService.Version));
            services.AddSingleton<ListenTogetherService>();
            services.AddSingleton<UserRadioService>();
            services.AddSingleton<ListenTogetherControlViewModel>();
            services.AddSingleton<ListenTogetherStats>();
            services.AddSingleton<BoomService>();
            services.AddSingleton<ITrackMediaSource, VkMediaSource>();

            services.AddSingleton<GeniusService>();

            services.AddTransient<VkBridgeService>();

            FFMediaToolkit.FFmpegLoader.FFmpegPath = new CheckFFmpeg().GetFFmpegDirectory() + "\\";

            services.AddSingleton<ICustomSectionsService, CustomSectionsService>();
            services.AddSingleton<IWhatListeningService, WhatListeningService>();

            var container = StaticService.Container = services.BuildServiceProvider();

            if (AccountsDB.activeAccount.Token == null)
            {
                Task.Run(
                    async () =>
                    {
                        await container.GetRequiredService<IVkApiAuthAsync>()
                                          .AuthorizeAsync(new AndroidApiAuthParams());
                    }
             );
            }
        })
        .Build();

        public App()
        {
            thisApp = this;
        }

        private Mutex _mutex = null;
        private const int SW_RESTORE = 9;

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        public override void OnFrameworkInitializationCompleted()
        {
            statSlyRun();

            const string mutexName = "VKMWerhesApps";
            bool createdNew;

            setThemeApp();

            _mutex = null;
            Process current = Process.GetCurrentProcess();
            bool close = false;

            foreach (Process process in Process.GetProcessesByName(current.ProcessName))
            {
                Windows.Win32.Foundation.BOOL EnumWindowCallback(Windows.Win32.Foundation.HWND hwnd, Windows.Win32.Foundation.LPARAM lParam)
                {
                    uint processId;
                    GetWindowThreadProcessId(hwnd, out processId);

                    if (processId == process.Id)
                    {
                        int length = PInvoke.GetWindowTextLength(hwnd);
                        if (length > 0)
                        {
                            char[] buffer = new char[length + 1];
                            unsafe
                            {
                                fixed (char* pBuffer = buffer)
                                {
                                    int copiedChars = PInvoke.GetWindowText(hwnd, (Windows.Win32.Foundation.PWSTR)pBuffer, buffer.Length);
                                    if (copiedChars > 0)
                                    {
                                        string windowTitle = new string(buffer, 0, copiedChars);

                                        if (windowTitle.Contains("Music M"))
                                        {
                                            if (PInvoke.IsWindowVisible(hwnd))
                                            {
                                                if (PInvoke.IsIconic(hwnd))
                                                {
                                                    PInvoke.ShowWindow(hwnd, Windows.Win32.UI.WindowsAndMessaging.SHOW_WINDOW_CMD.SW_RESTORE);
                                                }
                                                PInvoke.SetForegroundWindow(hwnd);
                                            }
                                            else
                                            {
                                                PInvoke.ShowWindow(hwnd, Windows.Win32.UI.WindowsAndMessaging.SHOW_WINDOW_CMD.SW_SHOWDEFAULT);
                                                PInvoke.SetForegroundWindow(hwnd);
                                            }
                                            close = true;
                                        }
                                    }
                                }
                            }
                        }
                    }
                    return true;
                }

                PInvoke.EnumWindows(EnumWindowCallback, (Windows.Win32.Foundation.LPARAM)0);
            }
            if (close)
            {
                Environment.Exit(0);
                return;
            }

            _host.Start();

            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                try
                {
                    var exception = args.ExceptionObject as Exception;
                    var report = ErrorReportHelper.BuildFullReport(exception, "AppDomain.UnhandledException");

                    ErrorReportHelper.ShowErrorDialogAndWait(report);
                }
                catch
                {
                }
                finally
                {
                    Environment.Exit(1);
                }
            };

            CacheSettingsManager.ApplyAllCacheSettings();

            if (CacheSettingsManager.IsAutoClearImageCacheOnStart())
            {
                CacheSettingsManager.ClearImageCache();
            }

            if (ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
            {
                var splashWindow = new Views.SplashWindow();
                splashWindow.Show();

                m_window = new MainWindow();
                m_window.Closed += M_window_Closed;

                desktop.MainWindow = m_window;
                m_window.Show();

                splashWindow.Close();

                // Закрываем splash после активации основного окна
                _ = Task.Run(async () =>
                {
                    await Task.Delay(100);
                });
            }

            base.OnFrameworkInitializationCompleted();
        }

        private async Task statSlyRun()
        {
            try
            {
                var setting = DB.SettingsTable.GetSetting("UserUniqID");
                string UserUniqID;
                var assemblyVersion = Assembly.GetExecutingAssembly().GetName().Version;
                var version = $"{assemblyVersion.Major}.{assemblyVersion.Minor}.{assemblyVersion.Build}.{assemblyVersion.Revision}";
                if (setting == null)
                {
                    UserUniqID = Helpers.SmallHelpers.GenerateRandomString(100);
                    DB.SettingsTable.SetSetting("UserUniqID", UserUniqID);

                    EventParams eventParams = new EventParams("userID", UserUniqID);

                    Event @event = new Event("First Run", DateTime.Now, eventParams: new List<EventParams>() {
                        new EventParams("userID", UserUniqID),
                        new EventParams("versionAPP", version),

                        new EventParams("OSArchitecture", RuntimeInformation.OSArchitecture.ToString()),
                        new EventParams("AppArchitecture", RuntimeInformation.ProcessArchitecture.ToString())
                    });

                    _ = new VKMStatSly().SendEvent(@event);
                }
                else
                {
                    UserUniqID = setting.settingValue;
                }

                {
                    var listParams = new List<EventParams>
                    {
                        new EventParams("userID", UserUniqID),
                        new EventParams("Accounts Count", AccountsDB.GetAllAccounts().Count),
                        new EventParams("versionAPP", version),
                        new EventParams("OSArchitecture", RuntimeInformation.OSArchitecture.ToString()),
                        new EventParams("AppArchitecture", RuntimeInformation.ProcessArchitecture.ToString())
                    };

                    if (AccountsDB.GetAllAccounts().Count > 0)
                    {
                        var account = AccountsDB.GetActiveAccount();
                        listParams.Add(new EventParams("ActiveAccount", account.GetHash()));
                    }

                    Event @event = new Event("Run App", DateTime.Now, eventParams: listParams);
                    _ = new VKMStatSly().SendEvent(@event);

                    setting = DB.SettingsTable.GetSetting("FirstRunDate");

                    DateOnly nowDate = DateOnly.FromDateTime(DateTime.Now);

                    if (setting != null &&
                        DateOnly.Parse(setting.settingValue) == nowDate)
                    {
                        return;
                    }

                    @event = new Event("FirstRunDay", DateTime.Now, eventParams: listParams);

                    try
                    {
                        await (new VKMStatSly().SendEvent(@event));
                        DB.SettingsTable.SetSetting("FirstRunDate", nowDate.ToString());
                    }
                    catch
                    {
                    }
                }
            }
            catch (Exception e)
            {
            }
        }

        private static App thisApp;

        public static void setThemeApp()
        {
        }

        private void M_window_Closed(object sender, EventArgs args)
        {
            if (_mutex != null)
            {
                _mutex.ReleaseMutex();
                _mutex = null;
            }
        }

        /// <summary>
        /// Отправляет статистику об исключении в StatSly с полной информацией.
        /// </summary>
        private static void SendExceptionStat(Exception exception, object sender, string report)
        {
            try
            {
                var setting = DB.SettingsTable.GetSetting("UserUniqID");
                string UserUniqID;
                if (setting == null)
                {
                    UserUniqID = Helpers.SmallHelpers.GenerateRandomString(100);
                    DB.SettingsTable.SetSetting("UserUniqID", UserUniqID);
                }
                else
                {
                    UserUniqID = setting.settingValue;
                }

                var assemblyVersion = Assembly.GetExecutingAssembly().GetName().Version;
                var version = $"{assemblyVersion.Major}.{assemblyVersion.Minor}.{assemblyVersion.Build}.{assemblyVersion.Revision}";

                var stackTrace = new StackTrace(exception, true);
                var frames = stackTrace.GetFrames();

                int lineNumber = 0;
                int columnNumber = 0;

                if (frames != null && frames.Length > 0)
                {
                    var firstFrame = frames[0];
                    var method = firstFrame.GetMethod();

                    lineNumber = firstFrame.GetFileLineNumber();
                    columnNumber = firstFrame.GetFileColumnNumber();
                }

                var listParams = new List<EventParams>
                {
                    new EventParams("userID", UserUniqID),
                    new EventParams("versionAPP", version),
                    new EventParams("sender", sender?.GetType().FullName ?? "null"),

                    new EventParams("exception_type", exception.GetType().FullName),
                    new EventParams("exception_message", exception.Message ?? "null"),
                    new EventParams("exception_source", exception.Source ?? "null"),
                    new EventParams("exception_hresult", $"0x{exception.HResult:X8}"),
                    new EventParams("exception_targetsite", exception.TargetSite?.ToString() ?? "null"),

                    new EventParams("report", report),
                    new EventParams("error_line", lineNumber.ToString()),
                    new EventParams("error_column", columnNumber.ToString()),

                    new EventParams("stack_trace", exception.StackTrace ?? "null"),

                    new EventParams("has_inner_exception", (exception.InnerException != null).ToString()),
                };

                Event @event = new Event("Exception", DateTime.Now, eventParams: listParams);

                var task = new VKMStatSly().SendEvent(@event);
                task.Wait(TimeSpan.FromSeconds(5));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"SendExceptionStat error: {ex.Message}");
            }
        }

        public static Window m_window;
    }
}
