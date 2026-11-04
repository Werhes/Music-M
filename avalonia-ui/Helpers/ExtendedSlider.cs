using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace VK_UI3.Helpers
{
    public class ExtendedSlider : Slider
    {




    
        public ExtendedSlider()
        {
            this.AttachedToVisualTree += ExtendedSlider_Loaded;

            // Найдите Thumb в шаблоне слайдера
            //  var oldThumb = FindChild<Microsoft.UI.Xaml.Controls.Primitives.Thumb>(this);
            //  var newThumb = new Microsoft.UI.Xaml.Controls.Primitives.Thumb();
            //   thumb = FindChild<Microsoft.UI.Xaml.Controls.Primitives.Thumb>(this);
            // Копировать все доступные свойства


            //   var toolTip = ToolTipService.GetToolTip(thumb) as ToolTip;
            //   toolTip.Content = ThumbToolTipValueConverter.Convert(SecondValue, null, null, null);
            //   ToolTipService.SetToolTip(thumb, toolTip);



        }



        private T FindChild<T>(Visual parent) where T : Visual
        {
            foreach (var child in parent.GetVisualChildren())
            {
                if (child is T match)
                    return match;
                else
                {
                    var childOfChild = FindChild<T>(child);
                    if (childOfChild != null)
                        return childOfChild;
                }
            }
            return null;
        }



        private void OnValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            // Обновите SecondValue при изменении значения слайдера

        }



        private void ExtendedSlider_Loaded(object sender, VisualTreeAttachmentEventArgs e)
        {
            var slider = sender as ExtendedSlider;

        }
    }
}
