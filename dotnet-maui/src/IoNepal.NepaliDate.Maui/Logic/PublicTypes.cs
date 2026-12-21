// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// Public types of the MAUI pickers that do not depend on MAUI (enums, event data, dialog result, XAML converters).
// Plain C#: also compiled into the logic test app (tests/MauiPickerLogicTests).
using System;
using System.ComponentModel;
using System.Globalization;
using IoNepal.NepaliDate.Pickers;

namespace IoNepal.NepaliDate.Maui
{
    /// <summary>Single date or a start–end range.</summary>
    public enum NepaliSelectionMode
    {
        /// <summary>One date (<c>SelectedDate</c>).</summary>
        Single,
        /// <summary>A range (<c>RangeStart</c> … <c>RangeEnd</c>, end ≥ start).</summary>
        Range,
    }

    /// <summary>Built-in colour presets. Any colour property set on a control wins over the preset.</summary>
    public enum NepaliPickerTheme
    {
        /// <summary>Light or dark, following the app theme (<c>Application.RequestedTheme</c>, like AppThemeBinding).</summary>
        System,
        /// <summary>The light colours.</summary>
        Light,
        /// <summary>The dark colours.</summary>
        Dark,
    }

    /// <summary>Event data of <c>DateSelected</c>: the old and the new single value.</summary>
    public sealed class NepaliDateChangedEventArgs : EventArgs
    {
        /// <summary>Creates the event data.</summary>
        public NepaliDateChangedEventArgs(NepaliDate? oldDate, NepaliDate? newDate) { OldDate = oldDate; NewDate = newDate; }
        /// <summary>The value before the change.</summary>
        public NepaliDate? OldDate { get; }
        /// <summary>The value now (null = cleared).</summary>
        public NepaliDate? NewDate { get; }
    }

    /// <summary>Event data of <c>RangeChanged</c>: the range now selected (either end may be missing while choosing).</summary>
    public sealed class NepaliRangeChangedEventArgs : EventArgs
    {
        /// <summary>Creates the event data.</summary>
        public NepaliRangeChangedEventArgs(NepaliDate? start, NepaliDate? end) { Start = start; End = end; }
        /// <summary>First day of the range.</summary>
        public NepaliDate? Start { get; }
        /// <summary>Last day of the range.</summary>
        public NepaliDate? End { get; }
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

    /// <summary>What a picker dialog returned: cancelled, or the chosen value / range (null values = cleared).</summary>
    public sealed class NepaliDatePickerResult
    {
        internal NepaliDatePickerResult(bool cancelled, NepaliDate? value, NepaliDate? rangeStart, NepaliDate? rangeEnd)
        {
            IsCancelled = cancelled;
            Value = value;
            RangeStart = rangeStart;
            RangeEnd = rangeEnd;
        }

        /// <summary>The result of Cancel, the back button or a tap outside the calendar.</summary>
        public static NepaliDatePickerResult Cancelled { get; } = new NepaliDatePickerResult(true, null, null, null);

        internal static NepaliDatePickerResult ForValue(NepaliDate? value) => new NepaliDatePickerResult(false, value, null, null);

        internal static NepaliDatePickerResult ForRange(NepaliDate? start, NepaliDate? end) => new NepaliDatePickerResult(false, null, start, end);

        /// <summary>True if the user closed the dialog without choosing.</summary>
        public bool IsCancelled { get; }
        /// <summary>The chosen date (single mode); null if cleared or cancelled.</summary>
        public NepaliDate? Value { get; }
        /// <summary>First day of the chosen range (range mode); null if cleared or cancelled.</summary>
        public NepaliDate? RangeStart { get; }
        /// <summary>Last day of the chosen range (range mode); null if cleared or cancelled.</summary>
        public NepaliDate? RangeEnd { get; }
    }

    /// <summary>
    /// Converts <see cref="NepaliDate"/> from XAML text: <c>2082-01-15</c>, <c>2082/1/15</c>, <c>15 Baisakh 2082</c>,
    /// Devanagari digits. Empty text gives null.
    /// </summary>
    public sealed class NepaliDateTypeConverter : TypeConverter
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

    /// <summary>Converts a weekday list (0 = Sunday … 6 = Saturday) from XAML text such as <c>"6"</c> or <c>"0,6"</c>.</summary>
    public sealed class WeekdayListTypeConverter : TypeConverter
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
}
