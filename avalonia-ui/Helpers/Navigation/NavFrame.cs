using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using VK_UI3.Helpers.Navigation;
using VK_UI3.Views;
using static VK_UI3.Views.SectionView;

namespace VK_UI3.Helpers.Navigation
{
    /// <summary>
    /// Аргументы события навигации (замена WinUI NavigationEventArgs).
    /// </summary>
    public class NavFrameNavigatedEventArgs : EventArgs
    {
        public NavFrameEntry Entry { get; init; }
        public Type SourcePageType => Entry?.PageType;
        public object Parameter => Entry?.Parameter;
        public object Content => Entry?.Content;
        public bool IsBack { get; init; }
    }

    /// <summary>
    /// Запись в стеке навигации (аналог FramesKrotos из WinUI-версии).
    /// </summary>
    public class NavFrameEntry
    {
        public Control Content { get; set; }
        public Type PageType { get; set; }
        public object Parameter { get; set; }
        public SectionType sectionType { get; set; }
        public NavFrame Host { get; set; }
    }

    /// <summary>
    /// Контейнер навигации с историей и плавной сменой страниц.
    /// Заменяет WinUI Frame / KrotosNavigationFrame.NavigateFrame.
    /// </summary>
    public class NavFrame : ContentControl
    {
        private readonly List<NavFrameEntry> _backStack = new();

        public NavFrameEntry frameCurrent { get; private set; }
        public NavFrameEntry Current => frameCurrent;
        public bool CanGoBack => _backStack.Count > 0;
        public int BackStackDepth => _backStack.Count;

        /// <summary>Длительность анимации смены страницы (мс).</summary>
        public double TransitionDuration { get; set; } = 250;

        /// <summary>Отключить анимацию переходов.</summary>
        public bool DisableAnimations { get; set; }

        public event EventHandler<NavFrameNavigatedEventArgs> Navigated;

        /// <summary>
        /// Найти ближайший NavFrame, в котором находится элемент.
        /// </summary>
        public static NavFrame FindFrame(Visual element)
        {
            Visual current = element;
            while (current != null)
            {
                if (current is NavFrame frame)
                    return frame;

                current = current.GetVisualParent() ?? (current as Control)?.Parent as Visual;
            }

            return null;
        }

        public NavFrame()
        {
            HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Stretch;
            VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Stretch;
        }

        public void Navigate(Type sourcePageType)
            => Navigate(sourcePageType, null, null);

        public void Navigate(Type sourcePageType, object parameter)
            => Navigate(sourcePageType, parameter, null);

        /// <summary>
        /// Навигация на страницу. Третий параметр (transition info из WinUI) игнорируется,
        /// оставлен для совместимости с исходным кодом.
        /// </summary>
        public void Navigate(Type sourcePageType, object parameter, object infoOverride)
        {
            if (sourcePageType == null)
                return;

            var page = CreatePage(sourcePageType, parameter);
            if (page == null)
                return;

            if (frameCurrent != null)
            {
                _backStack.Add(frameCurrent);
            }

            var entry = new NavFrameEntry
            {
                Content = page,
                PageType = sourcePageType,
                Parameter = parameter,
                Host = this,
                sectionType = parameter is WaitParameters wp ? wp.sectionType : SectionType.None,
            };

            frameCurrent = entry;

            if (DisableAnimations)
            {
                Content = page;
            }
            else
            {
                _ = AnimateOutIn(page);
            }

            Navigated?.Invoke(this, new NavFrameNavigatedEventArgs { Entry = entry });
        }

        private async Task AnimateOutIn(Control page)
        {
            // Мгновенно показываем новую страницу и плавно проявляем её.
            Content = page;
            page.Opacity = 0;
            await AnimateOpacityAsync(page, 0, 1);
        }

        public void GoBack()
        {
            if (!CanGoBack)
                return;

            var previous = _backStack[^1];
            _backStack.RemoveAt(_backStack.Count - 1);

            var leaving = frameCurrent;
            frameCurrent = previous;

            Content = previous.Content;
            previous.Content.Opacity = 0;

            if (DisableAnimations)
            {
                previous.Content.Opacity = 1;
            }
            else
            {
                _ = AnimateOpacityAsync(previous.Content, 0, 1);
            }

            if (leaving != null)
                leaving.Host = null;

            Navigated?.Invoke(this, new NavFrameNavigatedEventArgs { Entry = previous, IsBack = true });
        }

        public void ClearBackStack()
        {
            _backStack.Clear();
        }

        /// <summary>Удалить все страницы, кроме текущей (сброс истории).</summary>
        public void Reset()
        {
            _backStack.Clear();
            Content = null;
            frameCurrent = null;
        }

        private static Control CreatePage(Type pageType, object parameter)
        {
            try
            {
                var page = (Control)Activator.CreateInstance(pageType);
                if (page == null)
                    return null;

                if (parameter != null)
                {
                    if (page is IWithParameter withParameter)
                    {
                        withParameter.SetParameter(parameter);
                    }
                    else
                    {
                        // Совместимость со старыми страницами: OnNavigatedTo(object) / SetParameter(object).
                        var onNavigatedTo = pageType.GetMethod("OnNavigatedTo", new[] { typeof(object) });
                        if (onNavigatedTo != null)
                        {
                            onNavigatedTo.Invoke(page, new[] { parameter });
                        }
                        else
                        {
                            var setParameter = pageType.GetMethod("SetParameter", new[] { typeof(object) });
                            setParameter?.Invoke(page, new[] { parameter });
                        }
                    }
                }

                return page;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"NavFrame: не удалось создать страницу {pageType}: {ex}");
                return new TextBlock
                {
                    Text = $"Не удалось открыть страницу: {pageType.Name}",
                    Margin = new Thickness(24),
                };
            }
        }

        private static async Task AnimateOpacityAsync(Control control, double from, double to)
        {
            var animation = new Animation
            {
                Duration = TimeSpan.FromMilliseconds(250),
                Easing = new CubicEaseOut(),
                FillMode = FillMode.Forward,
                Children =
                {
                    new KeyFrame { Cue = new Cue(0d), Setters = { new Setter(Visual.OpacityProperty, from) } },
                    new KeyFrame { Cue = new Cue(1d), Setters = { new Setter(Visual.OpacityProperty, to) } },
                },
            };

            try
            {
                await animation.RunAsync(control);
            }
            catch
            {
                control.Opacity = to;
            }
        }
    }

    public static class NavFrameExtensions
    {
        /// <summary>
        /// Получить NavFrame, в котором находится этот элемент (замена this.Frame в WinUI Page).
        /// </summary>
        public static NavFrame GetNavFrame(this Control control) => NavFrame.FindFrame(control);

        public static void NavigateTo(this Control control, Type pageType, object parameter = null)
        {
            control.GetNavFrame()?.Navigate(pageType, parameter);
        }

        public static void GoBack(this Control control)
        {
            control.GetNavFrame()?.GoBack();
        }
    }
}
