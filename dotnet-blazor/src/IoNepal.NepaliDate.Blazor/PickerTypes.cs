// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace IoNepal.NepaliDate.Blazor
{
    /// <summary>Single date or a start–end range.</summary>
    public enum NepaliPickerMode
    {
        /// <summary>One date (<c>Value</c>).</summary>
        Single,
        /// <summary>A range (<c>RangeStart</c> … <c>RangeEnd</c>, end ≥ start).</summary>
        Range,
    }

    /// <summary>Built-in colour presets. Every colour can still be changed with the <c>--np-*</c> CSS variables.</summary>
    public enum NepaliPickerTheme
    {
        /// <summary>Light colours (default).</summary>
        Light,
        /// <summary>Dark colours.</summary>
        Dark,
        /// <summary>Light or dark following the browser's <c>prefers-color-scheme</c>.</summary>
        Auto,
    }

    /// <summary>What a <c>DayDecorator</c> returns for a day: a small label, a dot, a CSS class or style and a tooltip (holidays, events).</summary>
    public sealed class NepaliDayDecoration
    {
        /// <summary>Very short text under the day number (e.g. "★" or a festival initial).</summary>
        public string? Label { get; set; }
        /// <summary>CSS colour of a dot on the day (e.g. <c>"#c8102e"</c>); <c>null</c> = no dot.</summary>
        public string? DotColor { get; set; }
        /// <summary>Extra CSS class names of the day cell (space separated; unsafe names are dropped).</summary>
        public string? CssClass { get; set; }
        /// <summary>Inline CSS of the day cell (e.g. <c>"color: #c8102e"</c>).</summary>
        public string? Style { get; set; }
        /// <summary>Tooltip, also added to the day's accessible name (e.g. "Dashain").</summary>
        public string? Tooltip { get; set; }
    }

    /// <summary>The BS year and month now shown (<c>MonthChanged</c>).</summary>
    public readonly struct NepaliMonthChangedEventArgs : IEquatable<NepaliMonthChangedEventArgs>
    {
        /// <summary>Creates the event data.</summary>
        public NepaliMonthChangedEventArgs(int year, int month) { Year = year; Month = month; }
        /// <summary>BS year.</summary>
        public int Year { get; }
        /// <summary>BS month, 1 = Baisakh.</summary>
        public int Month { get; }
        /// <inheritdoc/>
        public bool Equals(NepaliMonthChangedEventArgs other) => Year == other.Year && Month == other.Month;
        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is NepaliMonthChangedEventArgs o && Equals(o);
        /// <inheritdoc/>
        public override int GetHashCode() => Year * 13 + Month;
        /// <inheritdoc/>
        public override string ToString() => Year.ToString(CultureInfo.InvariantCulture) + "-" + Month.ToString("00", CultureInfo.InvariantCulture);
    }

    /// <summary>A selected range (<c>RangeChanged</c>). While choosing, <see cref="End"/> is <c>null</c>.</summary>
    public readonly struct NepaliDateRange : IEquatable<NepaliDateRange>
    {
        /// <summary>Creates a range; the two ends are put in order.</summary>
        public NepaliDateRange(NepaliDate? start, NepaliDate? end)
        {
            if (start != null && end != null && end.Value < start.Value) { Start = end; End = start; }
            else { Start = start; End = end; }
        }
        /// <summary>First day, or <c>null</c>.</summary>
        public NepaliDate? Start { get; }
        /// <summary>Last day (≥ <see cref="Start"/>), or <c>null</c>.</summary>
        public NepaliDate? End { get; }
        /// <summary>True when both ends are set.</summary>
        public bool IsComplete => Start != null && End != null;
        /// <inheritdoc/>
        public bool Equals(NepaliDateRange other) => Start == other.Start && End == other.End;
        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is NepaliDateRange o && Equals(o);
        /// <inheritdoc/>
        public override int GetHashCode() => (Start?.GetHashCode() ?? 0) * 397 ^ (End?.GetHashCode() ?? 0);
        /// <inheritdoc/>
        public override string ToString() => (Start?.ToString() ?? "") + "/" + (End?.ToString() ?? "");
    }

    /// <summary>
    /// Theme settings written as <c>--np-*</c> CSS variables on the picker (the same variables as the ionepal web picker).
    /// Every value is optional; numbers are pixels.
    /// </summary>
    public sealed class NepaliPickerThemeOptions
    {
        /// <summary><c>--np-primary</c>: selection, today ring, buttons.</summary>
        public string? PrimaryColor { get; set; }
        /// <summary><c>--np-on-primary</c>: text on the primary colour.</summary>
        public string? OnPrimaryColor { get; set; }
        /// <summary><c>--np-bg</c>: background.</summary>
        public string? BackgroundColor { get; set; }
        /// <summary><c>--np-surface</c>: header and button background.</summary>
        public string? SurfaceColor { get; set; }
        /// <summary><c>--np-text</c>: text.</summary>
        public string? TextColor { get; set; }
        /// <summary><c>--np-muted</c>: other months, AD numbers, weekday headers.</summary>
        public string? MutedTextColor { get; set; }
        /// <summary><c>--np-weekend</c>: weekend (holiday) days.</summary>
        public string? WeekendColor { get; set; }
        /// <summary><c>--np-disabled</c>: days that cannot be chosen.</summary>
        public string? DisabledColor { get; set; }
        /// <summary><c>--np-range</c>: days inside a range.</summary>
        public string? RangeColor { get; set; }
        /// <summary><c>--np-today-border</c>: ring around today.</summary>
        public string? TodayBorderColor { get; set; }
        /// <summary><c>--np-border</c>: borders.</summary>
        public string? BorderColor { get; set; }
        /// <summary><c>--np-radius</c> in pixels.</summary>
        public double? BorderRadius { get; set; }
        /// <summary><c>--np-cell-size</c> in pixels.</summary>
        public double? CellSize { get; set; }
        /// <summary><c>--np-font-family</c>.</summary>
        public string? FontFamily { get; set; }
        /// <summary><c>--np-font-size</c> in pixels.</summary>
        public double? FontSize { get; set; }
        /// <summary><c>--np-shadow</c>: CSS box-shadow of the popup (elevation).</summary>
        public string? Shadow { get; set; }

        /// <summary>The settings as CSS declarations (<c>--np-primary: #003893; …</c>); empty when nothing is set.</summary>
        public string ToCss()
        {
            var sb = new StringBuilder();
            void Add(string name, string? value)
            {
                if (string.IsNullOrWhiteSpace(value)) return;
                // A value must not end the declaration or the style attribute.
                string v = value!.Replace(";", "").Replace("{", "").Replace("}", "").Trim();
                if (v.Length > 0) sb.Append(name).Append(": ").Append(v).Append("; ");
            }
            string? Px(double? n) => n == null ? null : n.Value.ToString("0.###", CultureInfo.InvariantCulture) + "px";
            Add("--np-primary", PrimaryColor);
            Add("--np-on-primary", OnPrimaryColor);
            Add("--np-bg", BackgroundColor);
            Add("--np-surface", SurfaceColor);
            Add("--np-text", TextColor);
            Add("--np-muted", MutedTextColor);
            Add("--np-weekend", WeekendColor);
            Add("--np-disabled", DisabledColor);
            Add("--np-range", RangeColor);
            Add("--np-today-border", TodayBorderColor);
            Add("--np-border", BorderColor);
            Add("--np-radius", Px(BorderRadius));
            Add("--np-cell-size", Px(CellSize));
            Add("--np-font-family", FontFamily);
            Add("--np-font-size", Px(FontSize));
            Add("--np-shadow", Shadow);
            return sb.ToString().TrimEnd();
        }
    }

    /// <summary>
    /// Conversions for binding pickers to <see cref="DateTime"/> / <see cref="DateOnly"/> model properties (e.g. EF Core
    /// entities that store AD dates).
    /// </summary>
    /// <example>
    /// <code>
    /// [NotMapped] public NepaliDate? BirthDateBs { get => BirthDate.ToNepaliDate(); set => BirthDate = value.ToDateTime(); }
    /// </code>
    /// </example>
    public static class NepaliDateConversions
    {
        /// <summary>The BS date of an AD date (time of day ignored); <c>null</c> stays <c>null</c>.</summary>
        public static NepaliDate? ToNepaliDate(this DateTime? date) => date == null ? null : NepaliDate.FromAd(date.Value);

        /// <summary>The BS date of an AD date (time of day ignored).</summary>
        public static NepaliDate ToNepaliDate(this DateTime date) => NepaliDate.FromAd(date);

        /// <summary>The AD date (midnight, <see cref="DateTimeKind.Unspecified"/>); <c>null</c> stays <c>null</c>.</summary>
        public static DateTime? ToDateTime(this NepaliDate? date) => date?.ToDateTime();

        /// <summary>The BS date of an AD date; <c>null</c> stays <c>null</c>.</summary>
        public static NepaliDate? ToNepaliDate(this DateOnly? date) => date == null ? null : NepaliDate.FromAd(date.Value);

        /// <summary>The BS date of an AD date.</summary>
        public static NepaliDate ToNepaliDate(this DateOnly date) => NepaliDate.FromAd(date);

        /// <summary>The AD date; <c>null</c> stays <c>null</c>.</summary>
        public static DateOnly? ToDateOnly(this NepaliDate? date) => date?.ToDateOnly();
    }

    internal static class CssTokens
    {
        private static readonly Regex Safe = new Regex(@"^[A-Za-z_][\w-]*$", RegexOptions.CultureInvariant);

        /// <summary>The safe class names of a space separated list (as the web picker's classTokens).</summary>
        public static IEnumerable<string> Of(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) yield break;
            foreach (var t in value!.Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                if (Safe.IsMatch(t)) yield return t;
        }
    }
}
