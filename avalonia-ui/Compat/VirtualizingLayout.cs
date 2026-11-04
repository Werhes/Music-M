using System;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;

namespace VK_UI3.Compat
{
    /// <summary>
    /// Минимальная замена Microsoft.UI.Xaml.Controls.LayoutContext (WinUI).
    /// </summary>
    public class LayoutContext
    {
        /// <summary>Произвольное состояние раскладки (как в WinUI).</summary>
        public object LayoutState { get; set; }
    }

    /// <summary>
    /// Минимальная замена Microsoft.UI.Xaml.Controls.VirtualizingLayoutContext (WinUI).
    /// Виртуализация не реализована: элементы не создаются автоматически.
    /// </summary>
    public class VirtualizingLayoutContext : LayoutContext
    {
        /// <summary>Количество элементов (задаётся адаптером).</summary>
        public int ItemCount { get; set; }

        /// <summary>Область реализации (по умолчанию пустая).</summary>
        public Rect RealizationRect { get; set; }

        /// <summary>Возвращает элемент для индекса (в заглушке — null; адаптер может переопределить).</summary>
        public virtual Control GetOrCreateElementAt(int index)
        {
            return null;
        }

        /// <summary>Возвращает элемент в пул переиспользования (заглушка).</summary>
        public virtual void RecycleElement(Control element)
        {
        }
    }

    /// <summary>
    /// Минимальная замена Microsoft.UI.Xaml.Controls.VirtualizingLayout (WinUI).
    /// Алгоритмы раскладки наследников сохранены, но без привязки к ItemsRepeater.
    /// </summary>
    public abstract class VirtualizingLayout : AvaloniaObject
    {
        /// <summary>Помечает раскладку как требующую пересчёта (заглушка).</summary>
        public void InvalidateMeasure()
        {
        }

        protected virtual void InitializeForContextCore(VirtualizingLayoutContext context)
        {
        }

        protected virtual void UninitializeForContextCore(VirtualizingLayoutContext context)
        {
        }

        protected virtual void OnItemsChangedCore(VirtualizingLayoutContext context, object source, NotifyCollectionChangedEventArgs args)
        {
        }

        protected abstract Size MeasureOverride(VirtualizingLayoutContext context, Size availableSize);

        protected abstract Size ArrangeOverride(VirtualizingLayoutContext context, Size finalSize);
    }
}
