using System;
using System.Collections.Generic;
using Avalonia.Controls;

namespace VK_UI3.Helpers.Navigation
{
    public interface IWithParameter
    {
        void SetParameter(object parameter);
    }

    /// <summary>
    /// Frame → ContentControl navigation helper (see PORTING.md).
    /// </summary>
    public static class NavHost
    {
        private static readonly Dictionary<ContentControl, Stack<object>> BackStacks = new();

        public static void Navigate(this ContentControl host, Type viewType, object? param = null)
        {
            if (host.Content != null)
            {
                if (!BackStacks.TryGetValue(host, out var stack))
                {
                    stack = new Stack<object>();
                    BackStacks[host] = stack;
                }

                stack.Push(host.Content);
            }

            var page = (Control)Activator.CreateInstance(viewType)!;
            if (param != null && page is IWithParameter withParam)
                withParam.SetParameter(param);

            host.Content = page;
        }

        public static bool CanGoBack(this ContentControl host) =>
            BackStacks.TryGetValue(host, out var stack) && stack.Count > 0;

        public static void GoBack(this ContentControl host)
        {
            if (!BackStacks.TryGetValue(host, out var stack) || stack.Count == 0)
                return;

            host.Content = stack.Pop();
        }

        public static void ClearBackStack(this ContentControl host)
        {
            if (BackStacks.TryGetValue(host, out var stack))
                stack.Clear();
        }
    }
}
