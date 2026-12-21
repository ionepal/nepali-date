// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using Microsoft.Maui.Graphics;

namespace IoNepal.NepaliDate.Maui
{
    /// <summary>Settings of a popup opened with <see cref="NepaliDatePickerDialog"/> (the same as the controls' properties).</summary>
    public sealed class NepaliDatePickerOptions
    {
        /// <summary>The date selected when the popup opens.</summary>
        public NepaliDate? SelectedDate { get; set; }
        /// <summary>The range selected when the popup opens (range mode).</summary>
        public NepaliDate? RangeStart { get; set; }
        /// <summary>The range selected when the popup opens (range mode).</summary>
        public NepaliDate? RangeEnd { get; set; }
        /// <summary>Single date or range (ShowAsync and ShowRangeAsync set it themselves).</summary>
        public NepaliSelectionMode SelectionMode { get; set; } = NepaliSelectionMode.Single;
        /// <summary>"en", "ne" or "hi". Default "ne".</summary>
        public string Language { get; set; } = "ne";
        /// <summary>Devanagari digits; null = yes for ne/hi, no for en.</summary>
        public bool? DevanagariDigits { get; set; }
        /// <summary>First column of the week, 0 = Sunday.</summary>
        public int FirstDayOfWeek { get; set; }
        /// <summary>Weekdays in the holiday colour. Default { 6 }.</summary>
        public int[] WeekendDays { get; set; } = { 6 };
        /// <summary>First day that can be chosen.</summary>
        public NepaliDate? MinimumDate { get; set; }
        /// <summary>Last day that can be chosen.</summary>
        public NepaliDate? MaximumDate { get; set; }
        /// <summary>Days for which this returns true cannot be chosen.</summary>
        public Func<NepaliDate, bool>? IsDateDisabled { get; set; }
        /// <summary>Holiday and event decoration of a day.</summary>
        public Func<NepaliDate, NepaliDayDecoration?>? DayDecorator { get; set; }
        /// <summary>Small AD day numbers and the AD months in the title.</summary>
        public bool ShowAdDates { get; set; }
        /// <summary>Show days of the neighbouring months. Default true.</summary>
        public bool ShowOtherMonths { get; set; } = true;
        /// <summary>Today button. Default true.</summary>
        public bool ShowTodayButton { get; set; } = true;
        /// <summary>Clear button. Default false.</summary>
        public bool ShowClearButton { get; set; }
        /// <summary>Colour preset. Default System.</summary>
        public NepaliPickerTheme Theme { get; set; } = NepaliPickerTheme.System;
        /// <summary>Selection, today ring and buttons (null = theme).</summary>
        public Color? PrimaryColor { get; set; }
        /// <summary>Text on the primary colour (null = theme).</summary>
        public Color? OnPrimaryColor { get; set; }
        /// <summary>Calendar background (null = theme).</summary>
        public Color? SurfaceColor { get; set; }
        /// <summary>Header background (null = theme).</summary>
        public Color? HeaderColor { get; set; }
        /// <summary>Text (null = theme).</summary>
        public Color? TextColor { get; set; }
        /// <summary>Other months, AD numbers, weekday headers (null = theme).</summary>
        public Color? MutedTextColor { get; set; }
        /// <summary>Weekend days (null = theme).</summary>
        public Color? WeekendColor { get; set; }
        /// <summary>Days that cannot be chosen (null = theme).</summary>
        public Color? DisabledColor { get; set; }
        /// <summary>Band behind a range (null = theme).</summary>
        public Color? RangeColor { get; set; }
        /// <summary>Ring around today (null = primary).</summary>
        public Color? TodayBorderColor { get; set; }
        /// <summary>Border and footer line (null = theme).</summary>
        public Color? BorderColor { get; set; }
        /// <summary>Corner radius (null = 12).</summary>
        public double? CornerRadius { get; set; }
        /// <summary>Day cell size (null = 44).</summary>
        public double? CellSize { get; set; }
        /// <summary>Font family (null = system font).</summary>
        public string? FontFamily { get; set; }
        /// <summary>Base font size (null = 14).</summary>
        public double? FontSize { get; set; }

        internal void ApplyTo(NepaliCalendarView c)
        {
            c.SelectionMode = SelectionMode;
            c.Language = Language;
            c.DevanagariDigits = DevanagariDigits;
            c.FirstDayOfWeek = FirstDayOfWeek;
            c.WeekendDays = WeekendDays ?? Array.Empty<int>();
            c.MinimumDate = MinimumDate;
            c.MaximumDate = MaximumDate;
            c.IsDateDisabled = IsDateDisabled;
            c.DayDecorator = DayDecorator;
            c.ShowAdDates = ShowAdDates;
            c.ShowOtherMonths = ShowOtherMonths;
            c.ShowTodayButton = ShowTodayButton;
            c.ShowClearButton = ShowClearButton;
            c.Theme = Theme;
            if (PrimaryColor != null) c.PrimaryColor = PrimaryColor;
            if (OnPrimaryColor != null) c.OnPrimaryColor = OnPrimaryColor;
            if (SurfaceColor != null) c.SurfaceColor = SurfaceColor;
            if (HeaderColor != null) c.HeaderColor = HeaderColor;
            if (TextColor != null) c.TextColor = TextColor;
            if (MutedTextColor != null) c.MutedTextColor = MutedTextColor;
            if (WeekendColor != null) c.WeekendColor = WeekendColor;
            if (DisabledColor != null) c.DisabledColor = DisabledColor;
            if (RangeColor != null) c.RangeColor = RangeColor;
            if (TodayBorderColor != null) c.TodayBorderColor = TodayBorderColor;
            if (BorderColor != null) c.BorderColor = BorderColor;
            if (CornerRadius != null) c.CornerRadius = CornerRadius.Value;
            if (CellSize != null) c.CellSize = CellSize.Value;
            if (FontFamily != null) c.FontFamily = FontFamily;
            if (FontSize != null) c.FontSize = FontSize.Value;
            c.SelectedDate = SelectedDate;
            c.RangeStart = RangeStart;
            c.RangeEnd = RangeEnd;
        }
    }
}
