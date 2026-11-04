using Avalonia;
using System;

namespace VK_UI3
{
    internal class Program
    {
        // Avalonia configuration, don't remove; also used by visual designer.
        [STAThread]
        public static void Main(string[] args) => BuildAvaloniaApp()
            .StartWithClassicDesktopLifetime(args);

        public static AppBuilder BuildAvaloniaApp()
            => AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .LogToTrace();
    }
}
