// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// The Entry inside the date field: the field draws the border, so the platform's own border/underline is removed.
// Only this type is changed (the mapping checks the type), never the app's other Entries.
using Microsoft.Maui.Controls;
using Microsoft.Maui.Handlers;

namespace IoNepal.NepaliDate.Maui
{
    internal sealed class BorderlessEntry : Entry
    {
        private static bool _mapped;

        public BorderlessEntry() => EnsureMapped();

        internal static void EnsureMapped()
        {
            if (_mapped) return;
            _mapped = true;
            EntryHandler.Mapper.AppendToMapping("IoNepalBorderlessEntry", (handler, view) =>
            {
                if (view is not BorderlessEntry) return;
#if ANDROID
                handler.PlatformView.Background = null;
                handler.PlatformView.SetPadding(0, handler.PlatformView.PaddingTop, 0, handler.PlatformView.PaddingBottom);
#elif IOS || MACCATALYST
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
#elif WINDOWS
                var box = handler.PlatformView;
                var none = new Microsoft.UI.Xaml.Thickness(0);
                var clear = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
                box.BorderThickness = none;
                box.Resources["TextControlBorderThemeThickness"] = none;
                box.Resources["TextControlBorderThemeThicknessFocused"] = none;
                box.Resources["TextControlBackgroundPointerOver"] = clear;
                box.Resources["TextControlBackgroundFocused"] = clear;
                box.Resources["TextControlBorderBrushFocused"] = clear;
                box.Resources["TextControlBorderBrushPointerOver"] = clear;
#endif
            });
        }
    }
}
