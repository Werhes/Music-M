using System;
using Avalonia.Threading;

namespace VK_UI3.Compat
{
    /// <summary>
    /// Приоритеты очереди диспетчера.
    /// Минимальная замена Microsoft.UI.Dispatching.DispatcherQueuePriority из WinUI.
    /// </summary>
    public enum DispatcherQueuePriority
    {
        Low = 0,
        Normal = 1,
        High = 2,
    }

    /// <summary>
    /// Минимальная замена Microsoft.UI.Dispatching.DispatcherQueue из WinUI.
    /// Оборачивает Avalonia Dispatcher (обычно Dispatcher.UIThread).
    /// </summary>
    public sealed class DispatcherQueue
    {
        private static DispatcherQueue _currentThreadQueue;

        /// <summary>
        /// Возвращает очередь для текущего (UI) потока.
        /// </summary>
        public static DispatcherQueue GetForCurrentThread()
        {
            return _currentThreadQueue ?? (_currentThreadQueue = new DispatcherQueue(Dispatcher.UIThread));
        }

        public DispatcherQueue() : this(Dispatcher.UIThread)
        {
        }

        public DispatcherQueue(Dispatcher dispatcher)
        {
            Dispatcher = dispatcher ?? Dispatcher.UIThread;
        }

        /// <summary>Underlying Avalonia dispatcher.</summary>
        public Dispatcher Dispatcher { get; }

        /// <summary>True, если вызов идёт из UI-потока.</summary>
        public bool HasThreadAccess
        {
            get { return Dispatcher.CheckAccess(); }
        }

        public bool TryEnqueue(Action callback)
        {
            if (callback == null) return false;
            Dispatcher.Post(callback);
            return true;
        }

        public bool TryEnqueue(DispatcherQueuePriority priority, Action callback)
        {
            // Приоритет в Avalonia-очереди не моделируется — выполняется как обычная задача.
            return TryEnqueue(callback);
        }

        /// <summary>
        /// Позволяет передавать Dispatcher.UIThread туда, где ожидается DispatcherQueue.
        /// </summary>
        public static implicit operator DispatcherQueue(Dispatcher dispatcher)
        {
            return new DispatcherQueue(dispatcher);
        }
    }
}
