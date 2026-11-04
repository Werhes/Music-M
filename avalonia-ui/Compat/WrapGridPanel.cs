using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace VK_UI3.Compat
{
    /// <summary>
    /// Замена WinUI ItemsWrapGrid: раскладывает элементы сеткой с ограничением
    /// количества строк (Orientation=Vertical) или столбцов (Orientation=Horizontal).
    /// </summary>
    public class WrapGridPanel : Panel
    {
        public static readonly StyledProperty<int> MaximumRowsOrColumnsProperty =
            AvaloniaProperty.Register<WrapGridPanel, int>(nameof(MaximumRowsOrColumns), 1);

        public static readonly StyledProperty<Orientation> OrientationProperty =
            AvaloniaProperty.Register<WrapGridPanel, Orientation>(nameof(Orientation), Orientation.Vertical);

        public int MaximumRowsOrColumns
        {
            get => GetValue(MaximumRowsOrColumnsProperty);
            set => SetValue(MaximumRowsOrColumnsProperty, value);
        }

        public Orientation Orientation
        {
            get => GetValue(OrientationProperty);
            set => SetValue(OrientationProperty, value);
        }

        static WrapGridPanel()
        {
            AffectsMeasure<WrapGridPanel>(MaximumRowsOrColumnsProperty, OrientationProperty);
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var children = Children;
            if (children.Count == 0)
                return default;

            foreach (var child in children)
                child.Measure(availableSize);

            double itemWidth = children.Max(c => c.DesiredSize.Width);
            double itemHeight = children.Max(c => c.DesiredSize.Height);

            int limit = Math.Max(1, MaximumRowsOrColumns);
            int rows, columns;

            if (Orientation == Orientation.Vertical)
            {
                rows = Math.Min(limit, children.Count);
                columns = (int)Math.Ceiling(children.Count / (double)rows);
            }
            else
            {
                columns = Math.Min(limit, children.Count);
                rows = (int)Math.Ceiling(children.Count / (double)columns);
            }

            return new Size(columns * itemWidth, rows * itemHeight);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var children = Children;
            if (children.Count == 0)
                return finalSize;

            double itemWidth = children.Max(c => c.DesiredSize.Width);
            double itemHeight = children.Max(c => c.DesiredSize.Height);

            if (itemWidth <= 0) itemWidth = finalSize.Width;
            if (itemHeight <= 0) itemHeight = finalSize.Height;

            int limit = Math.Max(1, MaximumRowsOrColumns);

            int rows, columns;
            if (Orientation == Orientation.Vertical)
            {
                rows = Math.Min(limit, children.Count);
                columns = (int)Math.Ceiling(children.Count / (double)rows);
            }
            else
            {
                columns = Math.Min(limit, children.Count);
                rows = (int)Math.Ceiling(children.Count / (double)columns);
            }

            for (int i = 0; i < children.Count; i++)
            {
                int row, column;
                if (Orientation == Orientation.Vertical)
                {
                    row = i % rows;
                    column = i / rows;
                }
                else
                {
                    column = i % columns;
                    row = i / columns;
                }

                children[i].Arrange(new Rect(column * itemWidth, row * itemHeight, itemWidth, itemHeight));
            }

            return new Size(columns * itemWidth, rows * itemHeight);
        }
    }
}
