// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// The settings, theme, value and range properties shared by NepaliCalendarView and NepaliDatePicker
// (PICKER-SPEC §3 and §4), as bindable properties.
using System;
using System.ComponentModel;
using System.Windows.Input;
using IoNepal.NepaliDate.Pickers;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace IoNepal.NepaliDate.Maui
{
    /// <summary>
    /// Base of the Nepali date controls: every setting (language, digits, limits, weekend days, …), the theme colours
    /// and sizes, and the selected value or range. Not used directly.
    /// </summary>
    public abstract class NepaliPickerBase : ContentView
    {
        internal readonly PickerOptions Options = new PickerOptions();
        private bool _themeSubscribed;
        private int _rangeUpdate;
        internal bool SyncingValue;

        /// <summary>Creates the control.</summary>
        protected NepaliPickerBase()
        {
            Loaded += OnLoadedForTheme;
            Unloaded += OnUnloadedForTheme;
        }

        // ---------------------------------------------------------------- property helpers

        private static BindableProperty Setting<T>(string name, T defaultValue) =>
            BindableProperty.Create(name, typeof(T), typeof(NepaliPickerBase), defaultValue,
                propertyChanged: (b, o, n) => ((NepaliPickerBase)b).SettingsChanged());

        private static BindableProperty Look<T>(string name, T defaultValue) =>
            BindableProperty.Create(name, typeof(T), typeof(NepaliPickerBase), defaultValue,
                propertyChanged: (b, o, n) => ((NepaliPickerBase)b).OnThemeChanged());

        // ---------------------------------------------------------------- settings

        /// <summary>Single date or a range. Default Single.</summary>
        public static readonly BindableProperty SelectionModeProperty = Setting(nameof(SelectionMode), NepaliSelectionMode.Single);
        /// <summary>"en", "ne" or "hi" (month and weekday names, buttons, accessibility). Default "ne".</summary>
        public static readonly BindableProperty LanguageProperty = Setting<string>(nameof(Language), "ne");
        /// <summary>Devanagari digits; null = yes for ne/hi, no for en.</summary>
        public static readonly BindableProperty DevanagariDigitsProperty = Setting<bool?>(nameof(DevanagariDigits), null);
        /// <summary>First column of the week, 0 = Sunday … 6 = Saturday. Default 0.</summary>
        public static readonly BindableProperty FirstDayOfWeekProperty = Setting<int>(nameof(FirstDayOfWeek), 0);
        /// <summary>Weekdays shown in the holiday colour. Default { 6 } (Saturday).</summary>
        public static readonly BindableProperty WeekendDaysProperty = BindableProperty.Create(nameof(WeekendDays), typeof(int[]), typeof(NepaliPickerBase), null,
            propertyChanged: (b, o, n) => ((NepaliPickerBase)b).SettingsChanged(), defaultValueCreator: b => new[] { 6 });
        /// <summary>First day that can be chosen; null = the library minimum.</summary>
        public static readonly BindableProperty MinimumDateProperty = Setting<NepaliDate?>(nameof(MinimumDate), null);
        /// <summary>Last day that can be chosen; null = the library maximum.</summary>
        public static readonly BindableProperty MaximumDateProperty = Setting<NepaliDate?>(nameof(MaximumDate), null);
        /// <summary>Days for which this returns true cannot be chosen.</summary>
        public static readonly BindableProperty IsDateDisabledProperty = Setting<Func<NepaliDate, bool>?>(nameof(IsDateDisabled), null);
        /// <summary>Holiday and event decoration of a day (label, dot, colours, tooltip).</summary>
        public static readonly BindableProperty DayDecoratorProperty = Setting<Func<NepaliDate, NepaliDayDecoration?>?>(nameof(DayDecorator), null);
        /// <summary>Small AD day numbers and the AD months in the title. Default false.</summary>
        public static readonly BindableProperty ShowAdDatesProperty = Setting(nameof(ShowAdDates), false);
        /// <summary>Show (and allow choosing) days of the neighbouring months. Default true.</summary>
        public static readonly BindableProperty ShowOtherMonthsProperty = Setting(nameof(ShowOtherMonths), true);
        /// <summary>Today button in the footer. Default true.</summary>
        public static readonly BindableProperty ShowTodayButtonProperty = Setting(nameof(ShowTodayButton), true);
        /// <summary>Clear button in the footer. Default false.</summary>
        public static readonly BindableProperty ShowClearButtonProperty = Setting(nameof(ShowClearButton), false);

        // ---------------------------------------------------------------- theme

        /// <summary>Colour preset: System (follows the app's light/dark theme), Light or Dark. Default System.</summary>
        public static readonly BindableProperty ThemeProperty = Look(nameof(Theme), NepaliPickerTheme.System);
        /// <summary>Selection, today ring and buttons. null = from the theme.</summary>
        public static readonly BindableProperty PrimaryColorProperty = Look<Color?>(nameof(PrimaryColor), null);
        /// <summary>Text on the primary colour. null = from the theme.</summary>
        public static readonly BindableProperty OnPrimaryColorProperty = Look<Color?>(nameof(OnPrimaryColor), null);
        /// <summary>Background of the calendar and the field. null = from the theme.</summary>
        public static readonly BindableProperty SurfaceColorProperty = Look<Color?>(nameof(SurfaceColor), null);
        /// <summary>Background of the calendar header. null = from the theme.</summary>
        public static readonly BindableProperty HeaderColorProperty = Look<Color?>(nameof(HeaderColor), null);
        /// <summary>Text. null = from the theme.</summary>
        public static readonly BindableProperty TextColorProperty = Look<Color?>(nameof(TextColor), null);
        /// <summary>Other months, AD numbers, weekday headers, placeholder. null = from the theme.</summary>
        public static readonly BindableProperty MutedTextColorProperty = Look<Color?>(nameof(MutedTextColor), null);
        /// <summary>Weekend days and error text. null = from the theme.</summary>
        public static readonly BindableProperty WeekendColorProperty = Look<Color?>(nameof(WeekendColor), null);
        /// <summary>Days that cannot be chosen. null = from the theme.</summary>
        public static readonly BindableProperty DisabledColorProperty = Look<Color?>(nameof(DisabledColor), null);
        /// <summary>Band behind the days of a range. null = from the theme.</summary>
        public static readonly BindableProperty RangeColorProperty = Look<Color?>(nameof(RangeColor), null);
        /// <summary>Ring around today. null = the primary colour.</summary>
        public static readonly BindableProperty TodayBorderColorProperty = Look<Color?>(nameof(TodayBorderColor), null);
        /// <summary>Outer border and footer line. null = from the theme.</summary>
        public static readonly BindableProperty BorderColorProperty = Look<Color?>(nameof(BorderColor), null);
        /// <summary>Corner radius of the calendar card (the field uses two thirds of it). Default 12.</summary>
        public static readonly BindableProperty CornerRadiusProperty = Look(nameof(CornerRadius), Metrics.DefaultCornerRadius);
        /// <summary>Width and height of a day cell (the touch target). Default 44.</summary>
        public static readonly BindableProperty CellSizeProperty = Look(nameof(CellSize), Metrics.DefaultCellSize);
        /// <summary>Font family; null = the system font (which has Devanagari).</summary>
        public static readonly BindableProperty FontFamilyProperty = Look<string?>(nameof(FontFamily), null);
        /// <summary>Base font size. Default 14.</summary>
        public static readonly BindableProperty FontSizeProperty = Look(nameof(FontSize), Metrics.DefaultFontSize);

        // ---------------------------------------------------------------- values

        /// <summary>The selected date (single mode). Two-way by default.</summary>
        public static readonly BindableProperty SelectedDateProperty = BindableProperty.Create(nameof(SelectedDate), typeof(NepaliDate?), typeof(NepaliPickerBase), null,
            BindingMode.TwoWay, propertyChanged: (b, o, n) => ((NepaliPickerBase)b).OnSelectedDateChanged((NepaliDate?)o, (NepaliDate?)n));
        /// <summary>First day of the range (range mode). Two-way by default.</summary>
        public static readonly BindableProperty RangeStartProperty = BindableProperty.Create(nameof(RangeStart), typeof(NepaliDate?), typeof(NepaliPickerBase), null,
            BindingMode.TwoWay, propertyChanged: (b, o, n) => ((NepaliPickerBase)b).OnRangeBindableChanged());
        /// <summary>Last day of the range (range mode). Two-way by default.</summary>
        public static readonly BindableProperty RangeEndProperty = BindableProperty.Create(nameof(RangeEnd), typeof(NepaliDate?), typeof(NepaliPickerBase), null,
            BindingMode.TwoWay, propertyChanged: (b, o, n) => ((NepaliPickerBase)b).OnRangeBindableChanged());
        /// <summary>Executed with the new value (NepaliDate?) whenever SelectedDate changes (MVVM).</summary>
        public static readonly BindableProperty SelectedDateChangedCommandProperty = BindableProperty.Create(nameof(SelectedDateChangedCommand), typeof(ICommand), typeof(NepaliPickerBase), null);
        /// <summary>Executed with a <see cref="NepaliRangeChangedEventArgs"/> whenever the range changes (MVVM).</summary>
        public static readonly BindableProperty RangeChangedCommandProperty = BindableProperty.Create(nameof(RangeChangedCommand), typeof(ICommand), typeof(NepaliPickerBase), null);

        /// <summary>SelectedDate changed (by the user or by code).</summary>
        public event EventHandler<NepaliDateChangedEventArgs>? DateSelected;
        /// <summary>RangeStart or RangeEnd changed (by the user or by code).</summary>
        public event EventHandler<NepaliRangeChangedEventArgs>? RangeChanged;

        // ---------------------------------------------------------------- CLR properties

        /// <summary>Single date or a range.</summary>
        public NepaliSelectionMode SelectionMode { get => (NepaliSelectionMode)GetValue(SelectionModeProperty); set => SetValue(SelectionModeProperty, value); }
        /// <summary>"en", "ne" or "hi"; anything else is treated as "ne".</summary>
        public string Language { get => (string)GetValue(LanguageProperty); set => SetValue(LanguageProperty, value); }
        /// <summary>Devanagari digits; null = yes for ne/hi, no for en.</summary>
        public bool? DevanagariDigits { get => (bool?)GetValue(DevanagariDigitsProperty); set => SetValue(DevanagariDigitsProperty, value); }
        /// <summary>First column of the week, 0 = Sunday … 6 = Saturday.</summary>
        public int FirstDayOfWeek { get => (int)GetValue(FirstDayOfWeekProperty); set => SetValue(FirstDayOfWeekProperty, value); }
        /// <summary>Weekdays shown in the holiday colour; in XAML "6" or "0,6".</summary>
        [TypeConverter(typeof(WeekdayListTypeConverter))]
        public int[] WeekendDays { get => (int[])GetValue(WeekendDaysProperty); set => SetValue(WeekendDaysProperty, value); }
        /// <summary>First day that can be chosen; in XAML "2082-01-01".</summary>
        [TypeConverter(typeof(NepaliDateTypeConverter))]
        public NepaliDate? MinimumDate { get => (NepaliDate?)GetValue(MinimumDateProperty); set => SetValue(MinimumDateProperty, value); }
        /// <summary>Last day that can be chosen; in XAML "2083-12-30".</summary>
        [TypeConverter(typeof(NepaliDateTypeConverter))]
        public NepaliDate? MaximumDate { get => (NepaliDate?)GetValue(MaximumDateProperty); set => SetValue(MaximumDateProperty, value); }
        /// <summary>Days for which this returns true cannot be chosen (an exception counts as true).</summary>
        public Func<NepaliDate, bool>? IsDateDisabled { get => (Func<NepaliDate, bool>?)GetValue(IsDateDisabledProperty); set => SetValue(IsDateDisabledProperty, value); }
        /// <summary>Holiday and event decoration of a day; return null for none.</summary>
        public Func<NepaliDate, NepaliDayDecoration?>? DayDecorator { get => (Func<NepaliDate, NepaliDayDecoration?>?)GetValue(DayDecoratorProperty); set => SetValue(DayDecoratorProperty, value); }
        /// <summary>Small AD day numbers and the AD months in the title.</summary>
        public bool ShowAdDates { get => (bool)GetValue(ShowAdDatesProperty); set => SetValue(ShowAdDatesProperty, value); }
        /// <summary>Show (and allow choosing) days of the neighbouring months.</summary>
        public bool ShowOtherMonths { get => (bool)GetValue(ShowOtherMonthsProperty); set => SetValue(ShowOtherMonthsProperty, value); }
        /// <summary>Today button in the footer.</summary>
        public bool ShowTodayButton { get => (bool)GetValue(ShowTodayButtonProperty); set => SetValue(ShowTodayButtonProperty, value); }
        /// <summary>Clear button in the footer.</summary>
        public bool ShowClearButton { get => (bool)GetValue(ShowClearButtonProperty); set => SetValue(ShowClearButtonProperty, value); }

        /// <summary>Colour preset: System, Light or Dark.</summary>
        public NepaliPickerTheme Theme { get => (NepaliPickerTheme)GetValue(ThemeProperty); set => SetValue(ThemeProperty, value); }
        /// <summary>Selection, today ring and buttons.</summary>
        public Color? PrimaryColor { get => (Color?)GetValue(PrimaryColorProperty); set => SetValue(PrimaryColorProperty, value); }
        /// <summary>Text on the primary colour.</summary>
        public Color? OnPrimaryColor { get => (Color?)GetValue(OnPrimaryColorProperty); set => SetValue(OnPrimaryColorProperty, value); }
        /// <summary>Background of the calendar and the field (named so to keep VisualElement.BackgroundColor free).</summary>
        public Color? SurfaceColor { get => (Color?)GetValue(SurfaceColorProperty); set => SetValue(SurfaceColorProperty, value); }
        /// <summary>Background of the calendar header.</summary>
        public Color? HeaderColor { get => (Color?)GetValue(HeaderColorProperty); set => SetValue(HeaderColorProperty, value); }
        /// <summary>Text.</summary>
        public Color? TextColor { get => (Color?)GetValue(TextColorProperty); set => SetValue(TextColorProperty, value); }
        /// <summary>Other months, AD numbers, weekday headers, placeholder.</summary>
        public Color? MutedTextColor { get => (Color?)GetValue(MutedTextColorProperty); set => SetValue(MutedTextColorProperty, value); }
        /// <summary>Weekend days and error text.</summary>
        public Color? WeekendColor { get => (Color?)GetValue(WeekendColorProperty); set => SetValue(WeekendColorProperty, value); }
        /// <summary>Days that cannot be chosen.</summary>
        public Color? DisabledColor { get => (Color?)GetValue(DisabledColorProperty); set => SetValue(DisabledColorProperty, value); }
        /// <summary>Band behind the days of a range.</summary>
        public Color? RangeColor { get => (Color?)GetValue(RangeColorProperty); set => SetValue(RangeColorProperty, value); }
        /// <summary>Ring around today (default: the primary colour).</summary>
        public Color? TodayBorderColor { get => (Color?)GetValue(TodayBorderColorProperty); set => SetValue(TodayBorderColorProperty, value); }
        /// <summary>Outer border and footer line.</summary>
        public Color? BorderColor { get => (Color?)GetValue(BorderColorProperty); set => SetValue(BorderColorProperty, value); }
        /// <summary>Corner radius of the calendar card.</summary>
        public double CornerRadius { get => (double)GetValue(CornerRadiusProperty); set => SetValue(CornerRadiusProperty, value); }
        /// <summary>Width and height of a day cell (touch target); at least 24.</summary>
        public double CellSize { get => (double)GetValue(CellSizeProperty); set => SetValue(CellSizeProperty, value); }
        /// <summary>Font family; null = the system font.</summary>
        public string? FontFamily { get => (string?)GetValue(FontFamilyProperty); set => SetValue(FontFamilyProperty, value); }
        /// <summary>Base font size.</summary>
        public double FontSize { get => (double)GetValue(FontSizeProperty); set => SetValue(FontSizeProperty, value); }

        /// <summary>The selected date (single mode); in XAML "2082-01-15".</summary>
        [TypeConverter(typeof(NepaliDateTypeConverter))]
        public NepaliDate? SelectedDate { get => (NepaliDate?)GetValue(SelectedDateProperty); set => SetValue(SelectedDateProperty, value); }
        /// <summary>First day of the range (range mode).</summary>
        [TypeConverter(typeof(NepaliDateTypeConverter))]
        public NepaliDate? RangeStart { get => (NepaliDate?)GetValue(RangeStartProperty); set => SetValue(RangeStartProperty, value); }
        /// <summary>Last day of the range (range mode).</summary>
        [TypeConverter(typeof(NepaliDateTypeConverter))]
        public NepaliDate? RangeEnd { get => (NepaliDate?)GetValue(RangeEndProperty); set => SetValue(RangeEndProperty, value); }
        /// <summary>Executed with the new value whenever SelectedDate changes.</summary>
        public ICommand? SelectedDateChangedCommand { get => (ICommand?)GetValue(SelectedDateChangedCommandProperty); set => SetValue(SelectedDateChangedCommandProperty, value); }
        /// <summary>Executed with a <see cref="NepaliRangeChangedEventArgs"/> whenever the range changes.</summary>
        public ICommand? RangeChangedCommand { get => (ICommand?)GetValue(RangeChangedCommandProperty); set => SetValue(RangeChangedCommandProperty, value); }

        // ---------------------------------------------------------------- settings → options

        private void SettingsChanged()
        {
            var o = Options;
            o.RangeMode = SelectionMode == NepaliSelectionMode.Range;
            o.Language = Language;
            o.DevanagariDigits = DevanagariDigits;
            o.FirstDayOfWeek = FirstDayOfWeek;
            o.WeekendDays = WeekendDays ?? Array.Empty<int>();
            o.MinDate = MinimumDate;
            o.MaxDate = MaximumDate;
            o.IsDateDisabled = IsDateDisabled;
            o.ShowAdDates = ShowAdDates;
            o.ShowOtherMonths = ShowOtherMonths;
            o.ShowTodayButton = ShowTodayButton;
            o.ShowClearButton = ShowClearButton;
            OnSettingsChanged();
        }

        /// <summary>A setting changed (Options is already updated).</summary>
        internal virtual void OnSettingsChanged() { }

        /// <summary>A theme property or the app theme changed.</summary>
        internal virtual void OnThemeChanged() { }

        // ---------------------------------------------------------------- theme

        /// <summary>Every colour and size, from the properties or else the preset of the current theme.</summary>
        internal ResolvedTheme ResolveTheme()
        {
            bool appDark = Application.Current != null && Application.Current.RequestedTheme == AppTheme.Dark;
            var p = ThemePalette.For(Theme, appDark);
            var primary = PrimaryColor ?? Color.FromArgb(p.Primary);
            return new ResolvedTheme(
                primary,
                OnPrimaryColor ?? Color.FromArgb(p.OnPrimary),
                SurfaceColor ?? Color.FromArgb(p.Surface),
                HeaderColor ?? Color.FromArgb(p.Header),
                TextColor ?? Color.FromArgb(p.Text),
                MutedTextColor ?? Color.FromArgb(p.Muted),
                WeekendColor ?? Color.FromArgb(p.Weekend),
                DisabledColor ?? Color.FromArgb(p.Disabled),
                RangeColor ?? Color.FromArgb(p.Range),
                TodayBorderColor ?? primary,
                BorderColor ?? Color.FromArgb(p.Border),
                Metrics.Radius(CornerRadius),
                Metrics.Cell(CellSize),
                FontFamily,
                Metrics.Font(FontSize));
        }

        private void OnLoadedForTheme(object? sender, EventArgs e)
        {
            var app = Application.Current;
            if (app != null && !_themeSubscribed)
            {
                app.RequestedThemeChanged += OnAppThemeChanged;
                _themeSubscribed = true;
            }
            OnThemeChanged();
        }

        private void OnUnloadedForTheme(object? sender, EventArgs e)
        {
            var app = Application.Current;
            if (app != null && _themeSubscribed) app.RequestedThemeChanged -= OnAppThemeChanged;
            _themeSubscribed = false;
        }

        private void OnAppThemeChanged(object? sender, AppThemeChangedEventArgs e) => OnThemeChanged();

        // ---------------------------------------------------------------- value and range

        private void OnSelectedDateChanged(NepaliDate? oldValue, NepaliDate? newValue)
        {
            OnValuePropertyChanged();
            DateSelected?.Invoke(this, new NepaliDateChangedEventArgs(oldValue, newValue));
            var cmd = SelectedDateChangedCommand;
            if (cmd != null && cmd.CanExecute(newValue)) cmd.Execute(newValue);
        }

        /// <summary>SelectedDate changed; <see cref="SyncingValue"/> is true when the control itself set it.</summary>
        internal virtual void OnValuePropertyChanged() { }

        private void OnRangeBindableChanged()
        {
            if (_rangeUpdate == 0) OnRangePropertyChanged();
        }

        /// <summary>RangeStart or RangeEnd was set from outside (code or binding).</summary>
        internal virtual void OnRangePropertyChanged() => RaiseRangeChanged();

        /// <summary>Sets both ends at once (one RangeChanged).</summary>
        internal void SetRangeValues(NepaliDate? start, NepaliDate? end)
        {
            if (RangeStart == start && RangeEnd == end) return;
            _rangeUpdate++;
            try
            {
                RangeStart = start;
                RangeEnd = end;
            }
            finally { _rangeUpdate--; }
            OnRangeValuesApplied();
            RaiseRangeChanged();
        }

        /// <summary>Both ends were set by the control.</summary>
        internal virtual void OnRangeValuesApplied() { }

        internal void RaiseRangeChanged()
        {
            var args = new NepaliRangeChangedEventArgs(RangeStart, RangeEnd);
            RangeChanged?.Invoke(this, args);
            var cmd = RangeChangedCommand;
            if (cmd != null && cmd.CanExecute(args)) cmd.Execute(args);
        }

        // ---------------------------------------------------------------- copying settings (popup)

        private static BindableProperty[]? _copied;

        private static BindableProperty[] CopiedProperties => _copied ??= new[]
        {
            SelectionModeProperty, LanguageProperty, DevanagariDigitsProperty, FirstDayOfWeekProperty, WeekendDaysProperty,
            MinimumDateProperty, MaximumDateProperty, IsDateDisabledProperty, DayDecoratorProperty, ShowAdDatesProperty,
            ShowOtherMonthsProperty, ShowTodayButtonProperty, ShowClearButtonProperty,
            ThemeProperty, PrimaryColorProperty, OnPrimaryColorProperty, SurfaceColorProperty, HeaderColorProperty,
            TextColorProperty, MutedTextColorProperty, WeekendColorProperty, DisabledColorProperty, RangeColorProperty,
            TodayBorderColorProperty, BorderColorProperty, CornerRadiusProperty, CellSizeProperty, FontFamilyProperty,
            FontSizeProperty,
        };

        /// <summary>Copies every setting and theme property (not the value) to another control.</summary>
        internal void CopySettingsTo(NepaliPickerBase target)
        {
            foreach (var p in CopiedProperties) target.SetValue(p, GetValue(p));
        }
    }

    /// <summary>The colours and sizes in effect.</summary>
    internal sealed class ResolvedTheme
    {
        public ResolvedTheme(Color primary, Color onPrimary, Color surface, Color header, Color text, Color muted, Color weekend,
            Color disabled, Color range, Color todayBorder, Color border, double cornerRadius, double cellSize, string? fontFamily, double fontSize)
        {
            Primary = primary; OnPrimary = onPrimary; Surface = surface; Header = header; Text = text; Muted = muted;
            Weekend = weekend; Disabled = disabled; Range = range; TodayBorder = todayBorder; Border = border;
            CornerRadius = cornerRadius; CellSize = cellSize; FontFamily = fontFamily; FontSize = fontSize;
            PrimaryBrush = new SolidColorBrush(primary);
            SurfaceBrush = new SolidColorBrush(surface);
            HeaderBrush = new SolidColorBrush(header);
            BorderBrush = new SolidColorBrush(border);
            TodayBrush = new SolidColorBrush(todayBorder);
            TransparentBrush = new SolidColorBrush(Colors.Transparent);
        }

        public Color Primary { get; }
        public Color OnPrimary { get; }
        public Color Surface { get; }
        public Color Header { get; }
        public Color Text { get; }
        public Color Muted { get; }
        public Color Weekend { get; }
        public Color Disabled { get; }
        public Color Range { get; }
        public Color TodayBorder { get; }
        public Color Border { get; }
        public double CornerRadius { get; }
        public double CellSize { get; }
        public string? FontFamily { get; }
        public double FontSize { get; }
        public Brush PrimaryBrush { get; }
        public Brush SurfaceBrush { get; }
        public Brush HeaderBrush { get; }
        public Brush BorderBrush { get; }
        public Brush TodayBrush { get; }
        public Brush TransparentBrush { get; }

        public Color ColorOf(CellTextRole role) => role switch
        {
            CellTextRole.Weekend => Weekend,
            CellTextRole.Muted => Muted,
            CellTextRole.Disabled => Disabled,
            CellTextRole.OnPrimary => OnPrimary,
            _ => Text,
        };
    }
}
