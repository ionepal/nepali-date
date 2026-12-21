// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using IoNepal.NepaliDate.Pickers;

namespace IoNepal.NepaliDate.WinForms
{
    /// <summary>Single date or a start–end range.</summary>
    public enum NepaliPickerMode
    {
        /// <summary>One date (<c>Value</c>).</summary>
        Single,
        /// <summary>A range (<c>SelectedRangeStart</c> … <c>SelectedRangeEnd</c>, end ≥ start).</summary>
        Range,
    }

    /// <summary>Built-in colour presets. Every colour can still be changed one by one.</summary>
    public enum NepaliPickerTheme
    {
        /// <summary>Light colours (default).</summary>
        Light,
        /// <summary>Dark colours.</summary>
        Dark,
    }

    /// <summary>What a <c>DayDecorator</c> returns for a day: a small label, a dot, colours and a tooltip (holidays, events).</summary>
    public sealed class NepaliDayDecoration
    {
        /// <summary>Very short text drawn in the corner of the day (e.g. "★" or a festival initial).</summary>
        public string? Label { get; set; }
        /// <summary>Colour of a dot under the day number; <see cref="Color.Empty"/> = no dot.</summary>
        public Color DotColor { get; set; } = Color.Empty;
        /// <summary>Colour of the day number; <see cref="Color.Empty"/> = normal colour.</summary>
        public Color TextColor { get; set; } = Color.Empty;
        /// <summary>Background of the day; <see cref="Color.Empty"/> = none.</summary>
        public Color BackColor { get; set; } = Color.Empty;
        /// <summary>Tooltip, also added to the day's accessible name (e.g. "Dashain").</summary>
        public string? Tooltip { get; set; }
    }

    /// <summary>Event data of <c>MonthChanged</c>: the BS year and month now shown.</summary>
    public sealed class NepaliMonthChangedEventArgs : EventArgs
    {
        /// <summary>Creates the event data.</summary>
        public NepaliMonthChangedEventArgs(int year, int month) { Year = year; Month = month; }
        /// <summary>BS year.</summary>
        public int Year { get; }
        /// <summary>BS month, 1 = Baisakh.</summary>
        public int Month { get; }
    }

    /// <summary>Converts a <see cref="NepaliDate"/> (or <c>NepaliDate?</c>) to and from <c>yyyy-MM-dd</c> for the designer.</summary>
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

    /// <summary>Offers en, ne and hi in the designer.</summary>
    public sealed class PickerLanguageConverter : StringConverter
    {
        /// <inheritdoc/>
        public override bool GetStandardValuesSupported(ITypeDescriptorContext? context) => true;
        /// <inheritdoc/>
        public override bool GetStandardValuesExclusive(ITypeDescriptorContext? context) => true;
        /// <inheritdoc/>
        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext? context) =>
            new StandardValuesCollection(new[] { "en", "ne", "hi" });
    }

    /// <summary>Colour slots of the theme.</summary>
    internal enum ThemeColor { Primary, OnPrimary, Background, Surface, Text, MutedText, Weekend, Disabled, Range, TodayBorder, Border, Count }

    internal static class ThemePresets
    {
        // Same colours as the web picker (Nepal flag blue and crimson).
        private static readonly Color[] Light =
        {
            C(0x003893), C(0xFFFFFF), C(0xFFFFFF), C(0xF3F5FA), C(0x1C2230), C(0x7C8598),
            C(0xC8102E), C(0xC4C9D3), C(0xDCE6FB), C(0x003893), C(0xDDE2EA),
        };

        private static readonly Color[] Dark =
        {
            C(0x7EA6FF), C(0x0B1220), C(0x1B1F27), C(0x252B36), C(0xE7EAF0), C(0x8D96A8),
            C(0xFF7A8A), C(0x4B5262), C(0x2A3D66), C(0x7EA6FF), C(0x363D4A),
        };

        private static Color C(int rgb) => Color.FromArgb(255, (rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);

        public static Color Get(NepaliPickerTheme theme, ThemeColor slot) => (theme == NepaliPickerTheme.Dark ? Dark : Light)[(int)slot];
    }

    /// <summary>All settings of one picker, shared by a drop-down field and the calendar in its popup.</summary>
    internal sealed class PickerSettings
    {
        public readonly PickerOptions Options = new PickerOptions();
        public NepaliPickerTheme Theme = NepaliPickerTheme.Light;
        public readonly Color[] Overrides = new Color[(int)ThemeColor.Count];
        public int BorderRadius = 10;
        public int CellSize = 40;
        public bool ShowShadow = true;
        public Func<NepaliDate, NepaliDayDecoration?>? DayDecorator;

        /// <summary>Raised after any setting changes (layout = sizes may change).</summary>
        public event Action<bool>? Changed;

        public void Raise(bool layout) => Changed?.Invoke(layout);

        public Color Color(ThemeColor slot)
        {
            var c = Overrides[(int)slot];
            if (!c.IsEmpty) return c;
            if (slot == ThemeColor.TodayBorder && !Overrides[(int)ThemeColor.Primary].IsEmpty) return Overrides[(int)ThemeColor.Primary];
            return ThemePresets.Get(Theme, slot);
        }

        public NepaliDayDecoration? Decoration(NepaliDate date)
        {
            if (DayDecorator == null) return null;
            try { return DayDecorator(date); } catch (Exception) { return null; }
        }
    }
}
