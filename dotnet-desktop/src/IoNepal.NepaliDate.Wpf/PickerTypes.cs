// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using IoNepal.NepaliDate.Pickers;

namespace IoNepal.NepaliDate.Wpf
{
    /// <summary>Single date or a start–end range.</summary>
    public enum NepaliPickerMode
    {
        /// <summary>One date (<c>Value</c>).</summary>
        Single,
        /// <summary>A range (<c>SelectedRangeStart</c> … <c>SelectedRangeEnd</c>, end ≥ start).</summary>
        Range,
    }

    /// <summary>What a calendar shows: days of a month, the month list or the year list.</summary>
    public enum NepaliCalendarView
    {
        /// <summary>The days of a month.</summary>
        Days,
        /// <summary>The 12 months of a year.</summary>
        Months,
        /// <summary>A page of 20 years.</summary>
        Years,
    }

    /// <summary>Built-in colour presets (resource dictionaries).</summary>
    public enum NepaliPickerTheme
    {
        /// <summary>The default light colours.</summary>
        Light,
        /// <summary>Dark colours.</summary>
        Dark,
    }

    /// <summary>What a <c>DayDecorator</c> returns for a day: a small label, a dot, colours and a tooltip (holidays, events).</summary>
    public sealed class NepaliDayDecoration
    {
        /// <summary>Very short text drawn in the corner of the day.</summary>
        public string? Label { get; set; }
        /// <summary>Brush of a dot under the day number; null = no dot.</summary>
        public Brush? DotBrush { get; set; }
        /// <summary>Brush of the day number; null = normal.</summary>
        public Brush? Foreground { get; set; }
        /// <summary>Background of the day; null = none.</summary>
        public Brush? Background { get; set; }
        /// <summary>Tooltip, also added to the day's accessible name.</summary>
        public string? Tooltip { get; set; }
    }

    /// <summary>Handler of <c>MonthChanged</c>.</summary>
    public delegate void NepaliMonthChangedEventHandler(object sender, NepaliMonthChangedEventArgs e);

    /// <summary>Event data of <c>MonthChanged</c>: the BS year and month now shown.</summary>
    public sealed class NepaliMonthChangedEventArgs : RoutedEventArgs
    {
        /// <summary>Creates the event data.</summary>
        public NepaliMonthChangedEventArgs(RoutedEvent routedEvent, int year, int month) : base(routedEvent) { Year = year; Month = month; }
        /// <summary>BS year.</summary>
        public int Year { get; }
        /// <summary>BS month, 1 = Baisakh.</summary>
        public int Month { get; }

        /// <inheritdoc/>
        protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget) =>
            ((NepaliMonthChangedEventHandler)genericHandler)(genericTarget, this);
    }

    /// <summary>Converts <see cref="NepaliDate"/> to and from <c>yyyy-MM-dd</c> (XAML and the designer).</summary>
    public sealed class NepaliDateConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
            sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        /// <inheritdoc/>
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
            destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            if (value is string s)
            {
                if (string.IsNullOrWhiteSpace(s)) return null;
                var d = PickerCore.ParseDate(s);
                if (d == null) throw new FormatException("Not a BS date (use yyyy-MM-dd): " + s);
                return d.Value;
            }
            return base.ConvertFrom(context, culture, value);
        }

        /// <inheritdoc/>
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            if (destinationType == typeof(string)) return value is NepaliDate d ? d.ToString() : "";
            return base.ConvertTo(context, culture, value, destinationType);
        }
    }

    /// <summary>Converts a weekday list (0 = Sunday … 6 = Saturday) to and from text such as <c>"6"</c> or <c>"0,6"</c>.</summary>
    public sealed class WeekdayListConverter : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
            sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        /// <inheritdoc/>
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
            destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            value is string s ? PickerCore.ParseWeekdays(s) : base.ConvertFrom(context, culture, value);

        /// <inheritdoc/>
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
            destinationType == typeof(string) ? PickerCore.WeekdaysToString(value as int[]) : base.ConvertTo(context, culture, value, destinationType);
    }

    /// <summary>
    /// Resource keys of the pickers' look. Put resources with these keys in your application, window or control
    /// resources (or merge <c>Themes/Dark.xaml</c>) to restyle every calendar and date field.
    /// </summary>
    /// <example><code>&lt;SolidColorBrush x:Key="{x:Static np:NepaliCalendarResources.PrimaryBrushKey}" Color="#0A7"/&gt;</code></example>
    public static class NepaliCalendarResources
    {
        private static ComponentResourceKey K(string id) => new ComponentResourceKey(typeof(NepaliCalendarResources), id);

        /// <summary>Selection, today ring and buttons (Brush).</summary>
        public static ComponentResourceKey PrimaryBrushKey { get; } = K("PrimaryBrush");
        /// <summary>Text on the primary colour (Brush).</summary>
        public static ComponentResourceKey OnPrimaryBrushKey { get; } = K("OnPrimaryBrush");
        /// <summary>Background (Brush).</summary>
        public static ComponentResourceKey BackgroundBrushKey { get; } = K("BackgroundBrush");
        /// <summary>Header background (Brush).</summary>
        public static ComponentResourceKey SurfaceBrushKey { get; } = K("SurfaceBrush");
        /// <summary>Text (Brush).</summary>
        public static ComponentResourceKey TextBrushKey { get; } = K("TextBrush");
        /// <summary>Other months, AD numbers, weekday headers (Brush).</summary>
        public static ComponentResourceKey MutedTextBrushKey { get; } = K("MutedTextBrush");
        /// <summary>Weekend days (Brush).</summary>
        public static ComponentResourceKey WeekendBrushKey { get; } = K("WeekendBrush");
        /// <summary>Days that cannot be chosen (Brush).</summary>
        public static ComponentResourceKey DisabledBrushKey { get; } = K("DisabledBrush");
        /// <summary>Days inside a range (Brush).</summary>
        public static ComponentResourceKey RangeBrushKey { get; } = K("RangeBrush");
        /// <summary>Ring around today (Brush).</summary>
        public static ComponentResourceKey TodayBorderBrushKey { get; } = K("TodayBorderBrush");
        /// <summary>Outer border (Brush).</summary>
        public static ComponentResourceKey BorderBrushKey { get; } = K("BorderBrush");
        /// <summary>Hovered day or button (Brush).</summary>
        public static ComponentResourceKey HoverBrushKey { get; } = K("HoverBrush");
        /// <summary>Outer corner radius (CornerRadius).</summary>
        public static ComponentResourceKey CornerRadiusKey { get; } = K("CornerRadius");
        /// <summary>Header corner radius, normally only the top corners (CornerRadius).</summary>
        public static ComponentResourceKey HeaderCornerRadiusKey { get; } = K("HeaderCornerRadius");
        /// <summary>Corner radius of a day (CornerRadius).</summary>
        public static ComponentResourceKey DayCornerRadiusKey { get; } = K("DayCornerRadius");
        /// <summary>Size of a day cell (Double, default 40).</summary>
        public static ComponentResourceKey CellSizeKey { get; } = K("CellSize");
        /// <summary>Outer border thickness (Thickness).</summary>
        public static ComponentResourceKey BorderThicknessKey { get; } = K("BorderThickness");
        /// <summary>Shadow of the drop-down calendar (Effect; elevation).</summary>
        public static ComponentResourceKey ShadowEffectKey { get; } = K("ShadowEffect");
        /// <summary>Font family (FontFamily).</summary>
        public static ComponentResourceKey FontFamilyKey { get; } = K("FontFamily");
        /// <summary>Font size (Double).</summary>
        public static ComponentResourceKey FontSizeKey { get; } = K("FontSize");
    }

    /// <summary>The Light and Dark resource dictionaries, and an attached property that applies one to an element.</summary>
    public static class NepaliPickerThemes
    {
        /// <summary>A new copy of the light colours.</summary>
        public static ResourceDictionary Light() => Load("Light");

        /// <summary>A new copy of the dark colours.</summary>
        public static ResourceDictionary Dark() => Load("Dark");

        private static ResourceDictionary Load(string name) =>
            (ResourceDictionary)Application.LoadComponent(new Uri("/IoNepal.NepaliDate.Wpf;component/Themes/" + name + ".xaml", UriKind.Relative));

        /// <summary>Applies a preset to an element and everything inside it: <c>np:NepaliPickerThemes.Theme="Dark"</c>.</summary>
        public static readonly DependencyProperty ThemeProperty = DependencyProperty.RegisterAttached(
            "Theme", typeof(NepaliPickerTheme), typeof(NepaliPickerThemes),
            new PropertyMetadata(NepaliPickerTheme.Light, OnThemeChanged));

        /// <summary>Gets the attached theme.</summary>
        public static NepaliPickerTheme GetTheme(DependencyObject element) => (NepaliPickerTheme)element.GetValue(ThemeProperty);

        /// <summary>Sets the attached theme.</summary>
        public static void SetTheme(DependencyObject element, NepaliPickerTheme value) => element.SetValue(ThemeProperty, value);

        private static readonly DependencyProperty AppliedProperty = DependencyProperty.RegisterAttached(
            "AppliedThemeDictionary", typeof(ResourceDictionary), typeof(NepaliPickerThemes), new PropertyMetadata(null));

        private static void OnThemeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not FrameworkElement fe) return;
            if (fe.GetValue(AppliedProperty) is ResourceDictionary old) fe.Resources.MergedDictionaries.Remove(old);
            var dict = (NepaliPickerTheme)e.NewValue == NepaliPickerTheme.Dark ? Dark() : Light();
            fe.Resources.MergedDictionaries.Add(dict);
            fe.SetValue(AppliedProperty, dict);
        }
    }
}
