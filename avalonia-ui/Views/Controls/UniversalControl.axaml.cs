using System;
using System.Collections;
using System.Linq;
using System.Threading;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Styling;
using Avalonia.VisualTree;

namespace VK_UI3.Views.Controls
{
    public sealed partial class UniversalControl : UserControl
    {
        public static readonly StyledProperty<IEnumerable> ItemsSourceProperty =
            AvaloniaProperty.Register<UniversalControl, IEnumerable>(nameof(ItemsSource));

        public static readonly StyledProperty<bool> itsAllProperty =
            AvaloniaProperty.Register<UniversalControl, bool>(nameof(itsAll));

        public IEnumerable ItemsSource
        {
            get => GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        /// <summary>Все ли элементы уже загружены (для кнопок прокрутки).</summary>
        public bool itsAll
        {
            get => GetValue(itsAllProperty);
            set => SetValue(itsAllProperty, value);
        }

        public bool disableLoadMode
        {
            get => gridV.disableLoadMode;
            set => gridV.disableLoadMode = value;
        }

        public ScrollViewer scrollVi => gridV.scrollViewer;

        public CustomGridView gridView;

        public Action loadMore { get; set; } = NullAction;

        private static void NullAction()
        {
        }

        public ITemplate<Panel> ItemsPanelTemplate
        {
            get => gridV.ItemsPanel;
            set => gridV.ItemsPanel = value;
        }

        public IDataTemplate ItemTemplate
        {
            get => gridV.ItemTemplate;
            set => gridV.ItemTemplate = value;
        }

        public double incrementalLoadingThreshold { get; set; } = 0.5;

        public UniversalControl()
        {
            InitializeComponent();

            gridView = gridV;

            AttachedToVisualTree += UniversalControl_AttachedToVisualTree;
            DetachedFromVisualTree += UniversalControl_DetachedFromVisualTree;
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (gridV == null)
                return;

            if (change.Property == ItemsSourceProperty)
                gridV.ItemsSource = change.NewValue as IEnumerable;
        }

        private void UniversalControl_AttachedToVisualTree(object sender, VisualTreeAttachmentEventArgs e)
        {
            RefreshTemplate();

            gridV.LeftChange += LeftChange;
            gridV.RightChange += RightChange;

            if (gridV.CheckIfAllContentIsVisible() && !disableLoadMode)
                loadMore?.Invoke();
        }

        private void UniversalControl_DetachedFromVisualTree(object sender, VisualTreeAttachmentEventArgs e)
        {
            gridV.LeftChange -= LeftChange;
            gridV.RightChange -= RightChange;
            gridV.loadMore -= load;
        }

        public void RefreshTemplate()
        {
            if (ItemsPanelTemplate != null)
                gridV.ItemsPanel = ItemsPanelTemplate;
            if (ItemTemplate != null)
                gridV.ItemTemplate = ItemTemplate;

            gridV.loadMore -= load;
            gridV.loadMore += load;
        }

        private void load(object sender, EventArgs e)
        {
            if (loadMore != null && !disableLoadMode)
                loadMore.Invoke();
        }

        public bool CheckIfAllContentIsVisible()
        {
            return gridV.CheckIfAllContentIsVisible();
        }

        public void scrollToIndex(int index)
        {
            if (index < 0 || index >= gridV.ItemCount)
                return;

            var container = gridV.ContainerFromIndex(index);
            if (container == null)
                return;

            var position = container.TranslatePoint(new Point(0, 0), this);
            if (position == null)
                return;

            double itemLeft = position.Value.X;
            double itemRight = itemLeft + container.Bounds.Width;
            double viewportWidth = scrollVi?.Viewport.Width ?? 0;

            if (itemLeft < 0 || itemRight > viewportWidth)
            {
                double newOffset = itemLeft < 0
                    ? scrollVi.Offset.X + itemLeft - 40
                    : scrollVi.Offset.X + itemRight - viewportWidth;

                scrollVi.Offset = scrollVi.Offset.WithX(Math.Max(0, newOffset));
            }
        }

        public void scrollToIndexVertical(int index)
        {
            if (index < 0 || index >= gridV.ItemCount)
                return;

            var container = gridV.ContainerFromIndex(index);
            if (container == null)
                return;

            var position = container.TranslatePoint(new Point(0, 0), this);
            if (position == null)
                return;

            double itemTop = position.Value.Y;
            double itemBottom = itemTop + container.Bounds.Height;
            double viewportHeight = scrollVi?.Viewport.Height ?? 0;

            if (itemTop < 0 || itemBottom > viewportHeight)
            {
                double newOffset = itemTop < 0
                    ? scrollVi.Offset.Y + itemTop - 40
                    : scrollVi.Offset.Y + itemBottom - viewportHeight;

                scrollVi.Offset = scrollVi.Offset.WithY(Math.Max(0, newOffset));
            }
        }

        private void LeftChange(object sender, EventArgs e) => LeftCh();

        private void RightChange(object sender, EventArgs e) => RightCh();

        private void RightCh()
        {
            if (gridV.showRight)
            {
                RightGrid.IsVisible = true;
                _ = FadeToAsync(RightGrid, 1);
            }
            else if (itsAll)
            {
                _ = FadeToAsync(RightGrid, 0, () => RightGrid.IsVisible = false);
            }
        }

        private void LeftCh()
        {
            if (gridV.showLeft)
            {
                LeftGrid.IsVisible = true;
                _ = FadeToAsync(LeftGrid, 1);
            }
            else
            {
                _ = FadeToAsync(LeftGrid, 0, () => LeftGrid.IsVisible = false);
            }
        }

        private bool enterpoint;

        private void gridCh_PointerEntered(object sender, PointerEventArgs e)
        {
            enterpoint = true;
            _ = gridV.ShowLeftChecker;
            _ = gridV.ShowRightChecker;
            LeftCh();
            RightCh();
        }

        private void gridCh_PointerExited(object sender, PointerEventArgs e)
        {
            enterpoint = false;
            _ = FadeToAsync(LeftGrid, 0, () => LeftGrid.IsVisible = false);
            _ = FadeToAsync(RightGrid, 0, () => RightGrid.IsVisible = false);
        }

        private static async System.Threading.Tasks.Task FadeToAsync(Control control, double to, Action onCompleted = null)
        {
            var from = control.Opacity;
            var animation = new Animation
            {
                Duration = TimeSpan.FromMilliseconds(150),
                Easing = new LinearEasing(),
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

            onCompleted?.Invoke();
        }

        private void ScrollRight_Click(object sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            gridV.ScrollRight();
        }

        private void ScrollLeft_Click(object sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            gridV.ScrollLeft();
        }
    }
}
