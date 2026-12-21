// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Hosting;

[assembly: XmlnsDefinition("http://ionepal.com/schemas/nepali-date", "IoNepal.NepaliDate.Maui")]

namespace IoNepal.NepaliDate.Maui
{
    /// <summary>Registration of the Nepali date pickers in <c>MauiProgram.CreateMauiApp</c>.</summary>
    public static class NepaliDatePickerHostingExtensions
    {
        /// <summary>
        /// Registers the Nepali date pickers. The controls are built from standard MAUI views, so nothing else is needed
        /// today (no fonts are bundled: the system fonts show Devanagari); call it so later versions can add handlers.
        /// </summary>
        public static MauiAppBuilder UseNepaliDatePicker(this MauiAppBuilder builder)
        {
            if (builder == null) throw new ArgumentNullException(nameof(builder));
            return builder;
        }
    }
}
