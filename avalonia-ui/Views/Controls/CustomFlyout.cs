using System.Linq;
using Avalonia.Controls;

namespace VK_UI3.Views.Controls
{
    /// <summary>
    /// MenuFlyout, который не открывается, если в нём нет видимых пунктов.
    /// </summary>
    public class CustomFlyout : MenuFlyout
    {
        public CustomFlyout()
        {
            Opening += CustomFlyout_Opening;
        }

        private void CustomFlyout_Opening(object sender, System.EventArgs e)
        {
            bool hasVisibleItems = Items.OfType<MenuItem>().Any(item => item.IsVisible);

            if (!hasVisibleItems)
            {
                Hide();
            }
        }
    }
}
