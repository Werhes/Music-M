using System;
using System.Threading.Tasks;
using VkNet.Extensions.DependencyInjection;

namespace VK_UI3.VKs.Ext;

/// <summary>
/// Stub captcha solver до порта CaptchaEnter / ContentDialog на Avalonia.
/// </summary>
public class CaptchaSolverService : IAsyncCaptchaSolver
{
    private readonly IServiceProvider _serviceProvider;

    public CaptchaSolverService(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public ValueTask<string?> SolveAsync(string url, string? redirectUri = null)
    {
        System.Diagnostics.Debug.WriteLine($"[CaptchaSolver] Stub SolveAsync: {url}");
        return ValueTask.FromResult<string?>(null);
    }

    public ValueTask SolveFailedAsync()
    {
        return ValueTask.CompletedTask;
    }
}
