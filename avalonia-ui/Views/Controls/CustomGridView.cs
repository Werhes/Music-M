using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace VK_UI3.Views.Controls
{
    /// <summary>
    /// Замена WinUI GridView с горизонтальной/вертикальной прокруткой,
    /// подгрузкой контента по достижении края и кнопками прокрутки.
    /// </summary>
    public class CustomGridView : ItemsControl
    {
        public static readonly StyledProperty<ScrollBarVisibility> HorizontalScrollBarVisibilityProperty =
            AvaloniaProperty.Register<CustomGridView, ScrollBarVisibility>(
                nameof(HorizontalScrollBarVisibility), ScrollBarVisibility.Auto);

        public static readonly StyledProperty<ScrollBarVisibility> VerticalScrollBarVisibilityProperty =
            AvaloniaProperty.Register<CustomGridView, ScrollBarVisibility>(
                nameof(VerticalScrollBarVisibility), ScrollBarVisibility.Disabled);

        public ScrollBarVisibility HorizontalScrollBarVisibility
        {
            get => GetValue(HorizontalScrollBarVisibilityProperty);
            set => SetValue(HorizontalScrollBarVisibilityProperty, value);
        }

        public ScrollBarVisibility VerticalScrollBarVisibility
        {
            get => GetValue(VerticalScrollBarVisibilityProperty);
            set => SetValue(VerticalScrollBarVisibilityProperty, value);
        }

        public event EventHandler loadMore;
        public event EventHandler RightChange;
        public event EventHandler LeftChange;

        public bool disableLoadMode { get; set; }

        private ScrollViewer _scrollViewer;
        private bool _lockVertical;
        private bool _lockHorizontal;
        private readonly object _lock = new();

        private bool _showLeft;
        private bool _showRight;

        public bool showLeft
        {
            get => _showLeft;
            set
            {
                if (_showLeft == value) return;
                _showLeft = value;
                LeftChange?.Invoke(this, EventArgs.Empty);
            }
        }

        public bool showRight
        {
            get => _showRight;
            set
            {
                if (_showRight == value) return;
                _showRight = value;
                RightChange?.Invoke(this, EventArgs.Empty);
            }
        }

        public bool ShowRightChecker
        {
            get
            {
                if (_scrollViewer == null) return false;
                var isAtRight = _scrollViewer.Offset.X >= _scrollViewer.Extent.Width - _scrollViewer.Viewport.Width - 10;
                showRight = !isAtRight;
                return !isAtRight;
            }
        }

        public bool ShowLeftChecker
        {
            get
            {
                if (_scrollViewer == null) return false;
                var isAtLeft = _scrollViewer.Offset.X <= 0;
                showLeft = !isAtLeft;
                return !isAtLeft;
            }
        }

        public ScrollViewer scrollViewer => _scrollViewer;

        protected override Type StyleKeyOverride => typeof(CustomGridView);

        public CustomGridView()
        {
            Focusable = false;
        }

        protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
        {
            base.OnApplyTemplate(e);

            if (_scrollViewer != null)
                _scrollViewer.ScrollChanged -= ScrollViewer_ScrollChanged;

            _scrollViewer = e.NameScope.Find<ScrollViewer>("PART_ScrollViewer");
            if (_scrollViewer == null)
                _scrollViewer = this.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();

            if (_scrollViewer != null)
            {
                _scrollViewer.HorizontalScrollBarVisibility = HorizontalScrollBarVisibility;
                _scrollViewer.VerticalScrollBarVisibility = VerticalScrollBarVisibility;
                _scrollViewer.ScrollChanged += ScrollViewer_ScrollChanged;
            }
        }

        protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
        {
            base.OnDetachedFromVisualTree(e);
            if (_scrollViewer != null)
                _scrollViewer.ScrollChanged -= ScrollViewer_ScrollChanged;
        }

        private void ScrollViewer_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (_scrollViewer == null || disableLoadMode)
                return;

            if (VerticalScrollBarVisibility != ScrollBarVisibility.Disabled)
            {
                var isAtBottom = _scrollViewer.Offset.Y >=
                                 _scrollViewer.Extent.Height - _scrollViewer.Viewport.Height - 50;

                if (isAtBottom)
                {
                    lock (_lock)
                    {
                        if (loadMore != null && !_lockVertical)
                        {
                            _lockVertical = true;
                            loadMore.Invoke(this, EventArgs.Empty);
                        }
                    }
                }
                else
                {
                    _lockVertical = false;
                }
            }

            if (HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled)
            {
                var isAtRight = _scrollViewer.Offset.X >=
                                _scrollViewer.Extent.Width - _scrollViewer.Viewport.Width - 50;

                if (isAtRight)
                {
                    lock (_lock)
                    {
                        if (loadMore != null && !_lockHorizontal)
                        {
                            _lockHorizontal = true;
                            loadMore.Invoke(this, EventArgs.Empty);
                        }
                    }
                }
                else
                {
                    _lockHorizontal = false;
                }

                _ = ShowLeftChecker;
                _ = ShowRightChecker;
            }
        }

        public bool CheckIfAllContentIsVisible()
        {
            if (_scrollViewer == null || disableLoadMode)
                return false;

            bool allContentVisible = false;

            if (HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled)
            {
                allContentVisible = _scrollViewer.Viewport.Width >= _scrollViewer.Extent.Width - 2;
            }

            if (VerticalScrollBarVisibility != ScrollBarVisibility.Disabled)
            {
                if (HorizontalScrollBarVisibility != ScrollBarVisibility.Disabled)
                {
                    allContentVisible = allContentVisible &&
                                        (_scrollViewer.Viewport.Height >= _scrollViewer.Extent.Height - 2);
                }
                else
                {
                    allContentVisible = _scrollViewer.Viewport.Height >= _scrollViewer.Extent.Height - 2;
                }
            }

            return allContentVisible;
        }

        public void ScrollRight()
        {
            if (_scrollViewer == null) return;
            var delta = Math.Max(_scrollViewer.Viewport.Width - 60, 100);
            _scrollViewer.Offset = _scrollViewer.Offset.WithX(_scrollViewer.Offset.X + delta);
        }

        public void ScrollLeft()
        {
            if (_scrollViewer == null) return;
            var delta = Math.Max(_scrollViewer.Viewport.Width - 60, 100);
            _scrollViewer.Offset = _scrollViewer.Offset.WithX(Math.Max(0, _scrollViewer.Offset.X - delta));
        }

        public static ScrollViewer FindScrollViewer(Visual visual)
            => visual?.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
    }
}
