// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using IoNepal.NepaliDate.Pickers;

namespace IoNepal.NepaliDate.WinForms
{
    /// <summary>
    /// The settings, value, range and events shared by <see cref="NepaliMonthCalendar"/> and <see cref="NepaliDatePicker"/>
    /// (PICKER-SPEC §3–§5). Every date follows Surya-Dhruva 1.0, through the IoNepal.NepaliDate library.
    /// </summary>
    [DefaultEvent("ValueChanged")]
    [DefaultProperty("Value")]
    public abstract class NepaliDateControlBase : Control, INotifyPropertyChanged
    {
        internal readonly PickerSettings Settings;
        internal readonly CalendarState State;
        private readonly bool _ownsState;

        /// <summary>Creates a control with its own settings and value.</summary>
        protected NepaliDateControlBase() : this(new PickerSettings(), null) { }

        internal NepaliDateControlBase(PickerSettings settings, CalendarState? state)
        {
            Settings = settings;
            _ownsState = state == null;
            State = state ?? new CalendarState(settings.Options);
            State.ValueChanged += OnStateValueChanged;
            State.RangeChanged += OnStateRangeChanged;
            State.MonthChanged += OnStateMonthChanged;
            Settings.Changed += OnSettingsChanged;
        }

        /// <summary>DPI scale of this control (1 at 96 DPI).</summary>
        internal float ScaleFactor
        {
            get
            {
                int dpi = 96;
                try { dpi = DeviceDpi; } catch (Exception) { dpi = 96; }
                return dpi <= 0 ? 1f : dpi / 96f;
            }
        }

        /// <summary>Called after a setting changed (redraw; relayout when sizes may have changed).</summary>
        internal virtual void OnSettingsChanged(bool layout) => Invalidate();

        private void Set(bool layout = false)
        {
            State.OptionsChanged();
            Settings.Raise(layout);
        }

        // ================================================================ value

        /// <summary>The selected date (single mode), or <c>null</c>. Bindable (raises <see cref="ValueChanged"/>).</summary>
        [Category("Nepali Date"), Description("The selected BS date (single mode), or empty."), DefaultValue(null)]
        [TypeConverter(typeof(NepaliDateConverter)), Bindable(true)]
        public NepaliDate? Value
        {
            get => State.Value;
            set => State.SetValue(value);
        }

        /// <summary>
        /// The selected date as an AD <see cref="DateTime"/> (midnight), or <c>null</c>; for binding to database
        /// columns. Setting it selects the same day.
        /// </summary>
        [Category("Nepali Date"), Description("The selected date as an AD DateTime (for binding to database columns)."), DefaultValue(null)]
        [Bindable(true), Browsable(false)]
        public DateTime? ValueAd
        {
            get => State.Value?.ToDateTime();
            set => State.SetValue(value == null ? (NepaliDate?)null : NepaliDate.FromAd(value.Value));
        }

        /// <summary>Start of the selected range (range mode).</summary>
        [Category("Nepali Date"), Description("Start of the selected range (range mode)."), DefaultValue(null)]
        [TypeConverter(typeof(NepaliDateConverter)), Bindable(true)]
        public NepaliDate? SelectedRangeStart
        {
            get => State.RangeStart;
            set => State.SetRange(value, State.RangeEnd);
        }

        /// <summary>End of the selected range (range mode; ≥ start).</summary>
        [Category("Nepali Date"), Description("End of the selected range (range mode)."), DefaultValue(null)]
        [TypeConverter(typeof(NepaliDateConverter)), Bindable(true)]
        public NepaliDate? SelectedRangeEnd
        {
            get => State.RangeEnd;
            set => State.SetRange(State.RangeStart, value);
        }

        /// <summary>Sets both ends of the range at once (swapped if end is before start).</summary>
        public void SetRange(NepaliDate? start, NepaliDate? end) => State.SetRange(start, end);

        /// <summary>The BS year shown.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int DisplayYear => State.Year;

        /// <summary>The BS month shown (1 = Baisakh).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int DisplayMonth => State.Month;

        /// <summary>The day with keyboard focus.</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public NepaliDate FocusedDate => State.Focus;

        /// <summary>Shows a month (if any of its days is within MinDate–MaxDate). Returns false otherwise.</summary>
        public bool ShowMonth(int year, int month) => State.ShowMonth(year, month);

        /// <summary>Shows the previous month (or year / year page in the list views).</summary>
        public bool PreviousMonth() => State.Previous();

        /// <summary>Shows the next month (or year / year page in the list views).</summary>
        public bool NextMonth() => State.Next();

        /// <summary>Chooses a day as a click would (ignored if it is disabled). Returns false if it cannot be chosen.</summary>
        public bool SelectDate(NepaliDate date) => State.PickDay(date);

        /// <summary>Clears the value (or range).</summary>
        public void Clear() => State.Clear();

        // ================================================================ settings

        /// <summary><see cref="NepaliPickerMode.Single"/> or <see cref="NepaliPickerMode.Range"/>.</summary>
        [Category("Nepali Date"), Description("Single date or a start–end range."), DefaultValue(NepaliPickerMode.Single)]
        public NepaliPickerMode Mode
        {
            get => Settings.Options.RangeMode ? NepaliPickerMode.Range : NepaliPickerMode.Single;
            set { Settings.Options.RangeMode = value == NepaliPickerMode.Range; Set(); }
        }

        /// <summary>en, ne (default) or hi: month and weekday names, buttons and accessible names.</summary>
        [Category("Nepali Date"), Description("Language: en, ne or hi."), DefaultValue("ne")]
        [TypeConverter(typeof(PickerLanguageConverter)), Localizable(true)]
        public string Language
        {
            get => Settings.Options.Language;
            set { Settings.Options.Language = value; Set(true); }
        }

        /// <summary>Devanagari digits (०१२); empty = yes for ne/hi, no for en.</summary>
        [Category("Nepali Date"), Description("Devanagari digits; empty = yes for ne and hi, no for en."), DefaultValue(null)]
        public bool? DevanagariDigits
        {
            get => Settings.Options.DevanagariDigits;
            set { Settings.Options.DevanagariDigits = value; Set(true); }
        }

        /// <summary>First column of the week, 0 = Sunday … 6 = Saturday.</summary>
        [Category("Nepali Date"), Description("First day of the week: 0 = Sunday … 6 = Saturday."), DefaultValue(0)]
        public int FirstDayOfWeek
        {
            get => Settings.Options.FirstDayOfWeek;
            set { Settings.Options.FirstDayOfWeek = value; Set(); }
        }

        /// <summary>Days coloured as holidays (default Saturday, 6). In the designer: "6" or "0,6".</summary>
        [Category("Nepali Date"), Description("Weekend days coloured as holidays: 0 = Sunday … 6 = Saturday, e.g. 6 or 0,6.")]
        [TypeConverter(typeof(WeekdayListConverter))]
        public int[] WeekendDays
        {
            get => (int[])Settings.Options.WeekendDays.Clone();
            set { Settings.Options.WeekendDays = value; Set(); }
        }

        private bool ShouldSerializeWeekendDays() => !(Settings.Options.WeekendDays.Length == 1 && Settings.Options.WeekendDays[0] == 6);
        private void ResetWeekendDays() => WeekendDays = new[] { 6 };

        /// <summary>Earliest date that can be chosen (empty = the library's first date).</summary>
        [Category("Nepali Date"), Description("Earliest date that can be chosen; navigation stops there."), DefaultValue(null)]
        [TypeConverter(typeof(NepaliDateConverter))]
        public NepaliDate? MinDate
        {
            get => Settings.Options.MinDate;
            set { Settings.Options.MinDate = value; Set(); }
        }

        /// <summary>Latest date that can be chosen (empty = the library's last date).</summary>
        [Category("Nepali Date"), Description("Latest date that can be chosen; navigation stops there."), DefaultValue(null)]
        [TypeConverter(typeof(NepaliDateConverter))]
        public NepaliDate? MaxDate
        {
            get => Settings.Options.MaxDate;
            set { Settings.Options.MaxDate = value; Set(); }
        }

        /// <summary>Days for which this returns true cannot be chosen (set in code).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<NepaliDate, bool>? IsDateDisabled
        {
            get => Settings.Options.IsDateDisabled;
            set { Settings.Options.IsDateDisabled = value; Set(); }
        }

        /// <summary>Labels, dots, colours and tooltips for holidays and events (set in code).</summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Func<NepaliDate, NepaliDayDecoration?>? DayDecorator
        {
            get => Settings.DayDecorator;
            set
            {
                Settings.DayDecorator = value;
                Settings.Options.TooltipOf = value == null ? null : (Func<NepaliDate, string?>)(d => Settings.Decoration(d)?.Tooltip);
                Set();
            }
        }

        /// <summary>Small AD day numbers in the cells and the AD months in the title.</summary>
        [Category("Nepali Date"), Description("Show AD day numbers in cells and AD months in the title."), DefaultValue(false)]
        public bool ShowAdDates
        {
            get => Settings.Options.ShowAdDates;
            set { Settings.Options.ShowAdDates = value; Set(true); }
        }

        /// <summary>Show (and allow choosing) leading and trailing days of the neighbouring months.</summary>
        [Category("Nepali Date"), Description("Show the leading and trailing days of neighbouring months."), DefaultValue(true)]
        public bool ShowOtherMonths
        {
            get => Settings.Options.ShowOtherMonths;
            set { Settings.Options.ShowOtherMonths = value; Set(); }
        }

        /// <summary>Show the Today button.</summary>
        [Category("Nepali Date"), Description("Show the Today button."), DefaultValue(true)]
        public bool ShowTodayButton
        {
            get => Settings.Options.ShowTodayButton;
            set { Settings.Options.ShowTodayButton = value; Set(true); }
        }

        /// <summary>Show the Clear button.</summary>
        [Category("Nepali Date"), Description("Show the Clear button."), DefaultValue(false)]
        public bool ShowClearButton
        {
            get => Settings.Options.ShowClearButton;
            set { Settings.Options.ShowClearButton = value; Set(true); }
        }

        /// <summary>Library format pattern for the field, default <c>d MMMM yyyy</c>.</summary>
        [Category("Nepali Date"), Description("Format pattern of the field (yyyy yy MMMM MM M dd d EEEE EEE)."), DefaultValue(PickerOptions.DefaultDisplayFormat)]
        public string DisplayFormat
        {
            get => Settings.Options.DisplayFormat;
            set { Settings.Options.DisplayFormat = string.IsNullOrEmpty(value) ? PickerOptions.DefaultDisplayFormat : value; Set(); }
        }

        /// <summary>Placeholder of the field (empty = a text in the chosen language).</summary>
        [Category("Nepali Date"), Description("Placeholder of the field; empty = a text in the chosen language."), DefaultValue(null), Localizable(true)]
        public string? Placeholder
        {
            get => Settings.Options.Placeholder;
            set { Settings.Options.Placeholder = value; Set(); }
        }

        /// <summary>A fixed "today" (for tests and demos); empty = today in Nepal.</summary>
        [Category("Nepali Date"), Description("A fixed 'today' for tests and demos; empty = today in Nepal (UTC+5:45)."), DefaultValue(null)]
        [TypeConverter(typeof(NepaliDateConverter))]
        public NepaliDate? TodayDate
        {
            get => Settings.Options.TodayOverride;
            set { Settings.Options.TodayOverride = value; Set(); }
        }

        // ================================================================ theme

        /// <summary>Colour preset; colours set one by one stay as set.</summary>
        [Category("Nepali Date Theme"), Description("Light or Dark colour preset."), DefaultValue(NepaliPickerTheme.Light)]
        public NepaliPickerTheme Theme
        {
            get => Settings.Theme;
            set { Settings.Theme = value; Set(); }
        }

        private Color GetC(ThemeColor slot) => Settings.Color(slot);

        private void SetC(ThemeColor slot, Color value)
        {
            Settings.Overrides[(int)slot] = value;
            Settings.Raise(false);
        }

        /// <summary>Selection, today ring and buttons.</summary>
        [Category("Nepali Date Theme"), Description("Selection, today ring and buttons.")]
        public Color PrimaryColor { get => GetC(ThemeColor.Primary); set => SetC(ThemeColor.Primary, value); }
        private bool ShouldSerializePrimaryColor() => !Settings.Overrides[(int)ThemeColor.Primary].IsEmpty;
        private void ResetPrimaryColor() => PrimaryColor = Color.Empty;

        /// <summary>Text on the primary colour.</summary>
        [Category("Nepali Date Theme"), Description("Text on the primary colour (selected day).")]
        public Color OnPrimaryColor { get => GetC(ThemeColor.OnPrimary); set => SetC(ThemeColor.OnPrimary, value); }
        private bool ShouldSerializeOnPrimaryColor() => !Settings.Overrides[(int)ThemeColor.OnPrimary].IsEmpty;
        private void ResetOnPrimaryColor() => OnPrimaryColor = Color.Empty;

        /// <summary>Background of the calendar and the field.</summary>
        [Category("Nepali Date Theme"), Description("Background of the calendar and the field.")]
        public Color BackgroundColor { get => GetC(ThemeColor.Background); set => SetC(ThemeColor.Background, value); }
        private bool ShouldSerializeBackgroundColor() => !Settings.Overrides[(int)ThemeColor.Background].IsEmpty;
        private void ResetBackgroundColor() => BackgroundColor = Color.Empty;

        /// <summary>Header background.</summary>
        [Category("Nepali Date Theme"), Description("Header background.")]
        public Color SurfaceColor { get => GetC(ThemeColor.Surface); set => SetC(ThemeColor.Surface, value); }
        private bool ShouldSerializeSurfaceColor() => !Settings.Overrides[(int)ThemeColor.Surface].IsEmpty;
        private void ResetSurfaceColor() => SurfaceColor = Color.Empty;

        /// <summary>Normal text.</summary>
        [Category("Nepali Date Theme"), Description("Normal text.")]
        public Color TextColor { get => GetC(ThemeColor.Text); set => SetC(ThemeColor.Text, value); }
        private bool ShouldSerializeTextColor() => !Settings.Overrides[(int)ThemeColor.Text].IsEmpty;
        private void ResetTextColor() => TextColor = Color.Empty;

        /// <summary>Other months' days, AD numbers, weekday headers.</summary>
        [Category("Nepali Date Theme"), Description("Days of other months, AD numbers and weekday headers.")]
        public Color MutedTextColor { get => GetC(ThemeColor.MutedText); set => SetC(ThemeColor.MutedText, value); }
        private bool ShouldSerializeMutedTextColor() => !Settings.Overrides[(int)ThemeColor.MutedText].IsEmpty;
        private void ResetMutedTextColor() => MutedTextColor = Color.Empty;

        /// <summary>Weekend (holiday) days.</summary>
        [Category("Nepali Date Theme"), Description("Weekend (holiday) days.")]
        public Color WeekendColor { get => GetC(ThemeColor.Weekend); set => SetC(ThemeColor.Weekend, value); }
        private bool ShouldSerializeWeekendColor() => !Settings.Overrides[(int)ThemeColor.Weekend].IsEmpty;
        private void ResetWeekendColor() => WeekendColor = Color.Empty;

        /// <summary>Days that cannot be chosen.</summary>
        [Category("Nepali Date Theme"), Description("Days that cannot be chosen.")]
        public Color DisabledColor { get => GetC(ThemeColor.Disabled); set => SetC(ThemeColor.Disabled, value); }
        private bool ShouldSerializeDisabledColor() => !Settings.Overrides[(int)ThemeColor.Disabled].IsEmpty;
        private void ResetDisabledColor() => DisabledColor = Color.Empty;

        /// <summary>Days inside a range.</summary>
        [Category("Nepali Date Theme"), Description("Days inside a selected range.")]
        public Color RangeColor { get => GetC(ThemeColor.Range); set => SetC(ThemeColor.Range, value); }
        private bool ShouldSerializeRangeColor() => !Settings.Overrides[(int)ThemeColor.Range].IsEmpty;
        private void ResetRangeColor() => RangeColor = Color.Empty;

        /// <summary>Ring around today (default: the primary colour).</summary>
        [Category("Nepali Date Theme"), Description("Ring around today (default: the primary colour).")]
        public Color TodayBorderColor { get => GetC(ThemeColor.TodayBorder); set => SetC(ThemeColor.TodayBorder, value); }
        private bool ShouldSerializeTodayBorderColor() => !Settings.Overrides[(int)ThemeColor.TodayBorder].IsEmpty;
        private void ResetTodayBorderColor() => TodayBorderColor = Color.Empty;

        /// <summary>Outer border.</summary>
        [Category("Nepali Date Theme"), Description("Outer border.")]
        public Color BorderColor { get => GetC(ThemeColor.Border); set => SetC(ThemeColor.Border, value); }
        private bool ShouldSerializeBorderColor() => !Settings.Overrides[(int)ThemeColor.Border].IsEmpty;
        private void ResetBorderColor() => BorderColor = Color.Empty;

        /// <summary>Corner radius in pixels at 96 DPI.</summary>
        [Category("Nepali Date Theme"), Description("Corner radius (pixels at 96 DPI)."), DefaultValue(10)]
        public int BorderRadius
        {
            get => Settings.BorderRadius;
            set { Settings.BorderRadius = Math.Max(0, Math.Min(40, value)); Settings.Raise(false); }
        }

        /// <summary>Size of a day cell in pixels at 96 DPI (default 40; 28–80).</summary>
        [Category("Nepali Date Theme"), Description("Size of a day cell (pixels at 96 DPI, 28–80)."), DefaultValue(40)]
        public int CellSize
        {
            get => Settings.CellSize;
            set { Settings.CellSize = Math.Max(28, Math.Min(80, value)); Settings.Raise(true); }
        }

        /// <summary>Shadow under the drop-down calendar (elevation).</summary>
        [Category("Nepali Date Theme"), Description("Shadow under the drop-down calendar."), DefaultValue(true)]
        public bool ShowShadow
        {
            get => Settings.ShowShadow;
            set { Settings.ShowShadow = value; Settings.Raise(false); }
        }

        // ================================================================ events

        /// <summary>The value changed (single mode). Also raised for data binding of <see cref="Value"/>.</summary>
        [Category("Nepali Date"), Description("Raised when the selected date changes.")]
        public event EventHandler? ValueChanged;

        /// <summary>The value changed (binding of <see cref="ValueAd"/>).</summary>
        [Browsable(false)]
        public event EventHandler? ValueAdChanged;

        /// <summary>The range changed (range mode).</summary>
        [Category("Nepali Date"), Description("Raised when the selected range changes.")]
        public event EventHandler? RangeChanged;

        /// <summary>The shown month changed.</summary>
        [Category("Nepali Date"), Description("Raised when the shown month changes.")]
        public event EventHandler<NepaliMonthChangedEventArgs>? MonthChanged;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Raises <see cref="ValueChanged"/>.</summary>
        protected virtual void OnValueChanged(EventArgs e) => ValueChanged?.Invoke(this, e);

        /// <summary>Raises <see cref="RangeChanged"/>.</summary>
        protected virtual void OnRangeChanged(EventArgs e) => RangeChanged?.Invoke(this, e);

        /// <summary>Raises <see cref="MonthChanged"/>.</summary>
        protected virtual void OnMonthChanged(NepaliMonthChangedEventArgs e) => MonthChanged?.Invoke(this, e);

        /// <summary>Raises <see cref="PropertyChanged"/>.</summary>
        protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        private void OnStateValueChanged(NepaliDate? oldValue, NepaliDate? newValue)
        {
            if (!_ownsState) return; // the calendar inside a drop-down: its owner raises the events
            OnValueChanged(EventArgs.Empty);
            ValueAdChanged?.Invoke(this, EventArgs.Empty);
            OnPropertyChanged(nameof(Value));
            OnPropertyChanged(nameof(ValueAd));
        }

        private void OnStateRangeChanged()
        {
            if (!_ownsState) return;
            OnRangeChanged(EventArgs.Empty);
            OnPropertyChanged(nameof(SelectedRangeStart));
            OnPropertyChanged(nameof(SelectedRangeEnd));
        }

        private void OnStateMonthChanged(int year, int month)
        {
            if (!_ownsState) return;
            OnMonthChanged(new NepaliMonthChangedEventArgs(year, month));
        }

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                State.ValueChanged -= OnStateValueChanged;
                State.RangeChanged -= OnStateRangeChanged;
                State.MonthChanged -= OnStateMonthChanged;
                Settings.Changed -= OnSettingsChanged;
            }
            base.Dispose(disposing);
        }
    }
}
