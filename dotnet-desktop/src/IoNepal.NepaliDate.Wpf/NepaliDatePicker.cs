// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using IoNepal.NepaliDate.Pickers;

namespace IoNepal.NepaliDate.Wpf
{
    /// <summary>
    /// A lookless Bikram Sambat date field: a text box that accepts typed dates (<c>yyyy-MM-dd</c>, <c>yyyy/MM/dd</c>,
    /// <c>d MMMM yyyy</c>, Devanagari digits) and a button that opens a <see cref="NepaliCalendar"/> in a popup.
    /// Alt+Down or F4 opens it, Escape closes it. Every date follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed
    /// Jyotis Patro calendar standard built on the Surya Siddhanta.
    /// </summary>
    [TemplatePart(Name = PartTextBox, Type = typeof(TextBox))]
    [TemplatePart(Name = PartPopup, Type = typeof(Popup))]
    [TemplatePart(Name = PartCalendar, Type = typeof(NepaliCalendar))]
    public class NepaliDatePicker : Control
    {
        private const string PartTextBox = "PART_TextBox";
        private const string PartPopup = "PART_Popup";
        private const string PartCalendar = "PART_Calendar";

        private readonly PickerOptions _o = new PickerOptions();
        private TextBox? _text;
        private Popup? _popup;
        private NepaliCalendar? _calendar;
        private DateTime _closedAt;
        private bool _settingText;

        static NepaliDatePicker()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(NepaliDatePicker), new FrameworkPropertyMetadata(typeof(NepaliDatePicker)));
        }

        /// <summary>Creates a date field.</summary>
        public NepaliDatePicker()
        {
            ReadSettings();
            UpdateText();
        }

        // ================================================================ value

        /// <summary>The selected date (single mode). Binds two-way by default.</summary>
        public static readonly DependencyProperty ValueProperty = NepaliCalendar.ValueProperty.AddOwner(typeof(NepaliDatePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

        /// <summary>The selected date (single mode), or null.</summary>
        [TypeConverter(typeof(NepaliDateConverter)), Category("Nepali Date")]
        public NepaliDate? Value { get => (NepaliDate?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>The selected date as an AD DateTime. Binds two-way by default.</summary>
        public static readonly DependencyProperty ValueAdProperty = NepaliCalendar.ValueAdProperty.AddOwner(typeof(NepaliDatePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueAdChanged));

        /// <summary>The selected date as an AD <see cref="DateTime"/> (for binding to database columns), or null.</summary>
        [Category("Nepali Date")]
        public DateTime? ValueAd { get => (DateTime?)GetValue(ValueAdProperty); set => SetValue(ValueAdProperty, value); }

        /// <summary>Start of the range. Binds two-way by default.</summary>
        public static readonly DependencyProperty SelectedRangeStartProperty = NepaliCalendar.SelectedRangeStartProperty.AddOwner(typeof(NepaliDatePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnRangeChanged));

        /// <summary>Start of the selected range (range mode).</summary>
        [TypeConverter(typeof(NepaliDateConverter)), Category("Nepali Date")]
        public NepaliDate? SelectedRangeStart { get => (NepaliDate?)GetValue(SelectedRangeStartProperty); set => SetValue(SelectedRangeStartProperty, value); }

        /// <summary>End of the range. Binds two-way by default.</summary>
        public static readonly DependencyProperty SelectedRangeEndProperty = NepaliCalendar.SelectedRangeEndProperty.AddOwner(typeof(NepaliDatePicker),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnRangeChanged));

        /// <summary>End of the selected range (range mode).</summary>
        [TypeConverter(typeof(NepaliDateConverter)), Category("Nepali Date")]
        public NepaliDate? SelectedRangeEnd { get => (NepaliDate?)GetValue(SelectedRangeEndProperty); set => SetValue(SelectedRangeEndProperty, value); }

        private bool _syncing;

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var p = (NepaliDatePicker)d;
            if (!p._syncing)
            {
                p._syncing = true;
                try { p.SetCurrentValue(ValueAdProperty, p.Value?.ToDateTime()); }
                finally { p._syncing = false; }
            }
            p.UpdateText();
            p.RaiseEvent(new RoutedPropertyChangedEventArgs<NepaliDate?>((NepaliDate?)e.OldValue, (NepaliDate?)e.NewValue, ValueChangedEvent));
        }

        private static void OnValueAdChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var p = (NepaliDatePicker)d;
            if (p._syncing) return;
            p._syncing = true;
            try { p.SetCurrentValue(ValueProperty, p.ValueAd == null ? (NepaliDate?)null : NepaliDate.FromAd(p.ValueAd.Value)); }
            finally { p._syncing = false; }
        }

        private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var p = (NepaliDatePicker)d;
            NepaliDate? s = p.SelectedRangeStart, en = p.SelectedRangeEnd;
            if (s != null && en != null && en.Value < s.Value)
            {
                p.SetCurrentValue(SelectedRangeStartProperty, en);
                p.SetCurrentValue(SelectedRangeEndProperty, s);
                return;
            }
            p.UpdateText();
            p.RaiseEvent(new RoutedEventArgs(RangeChangedEvent, p));
        }

        // ================================================================ settings (shared with NepaliCalendar)

        private static DependencyProperty Shared(DependencyProperty calendarProperty) =>
            calendarProperty.AddOwner(typeof(NepaliDatePicker), new FrameworkPropertyMetadata(calendarProperty.DefaultMetadata.DefaultValue,
                (d, e) => ((NepaliDatePicker)d).OnSettingChanged()));

        /// <summary>Single date or range.</summary>
        public static readonly DependencyProperty ModeProperty = Shared(NepaliCalendar.ModeProperty);
        /// <summary>Language code en, ne or hi.</summary>
        public static readonly DependencyProperty LanguageCodeProperty = Shared(NepaliCalendar.LanguageCodeProperty);
        /// <summary>Devanagari digits.</summary>
        public static readonly DependencyProperty DevanagariDigitsProperty = Shared(NepaliCalendar.DevanagariDigitsProperty);
        /// <summary>First day of the week.</summary>
        public static readonly DependencyProperty FirstDayOfWeekProperty = Shared(NepaliCalendar.FirstDayOfWeekProperty);
        /// <summary>Weekend days.</summary>
        public static readonly DependencyProperty WeekendDaysProperty = Shared(NepaliCalendar.WeekendDaysProperty);
        /// <summary>Earliest date.</summary>
        public static readonly DependencyProperty MinDateProperty = Shared(NepaliCalendar.MinDateProperty);
        /// <summary>Latest date.</summary>
        public static readonly DependencyProperty MaxDateProperty = Shared(NepaliCalendar.MaxDateProperty);
        /// <summary>Disabled days.</summary>
        public static readonly DependencyProperty IsDateDisabledProperty = Shared(NepaliCalendar.IsDateDisabledProperty);
        /// <summary>Day decorations.</summary>
        public static readonly DependencyProperty DayDecoratorProperty = Shared(NepaliCalendar.DayDecoratorProperty);
        /// <summary>AD dates.</summary>
        public static readonly DependencyProperty ShowAdDatesProperty = Shared(NepaliCalendar.ShowAdDatesProperty);
        /// <summary>Other months' days.</summary>
        public static readonly DependencyProperty ShowOtherMonthsProperty = Shared(NepaliCalendar.ShowOtherMonthsProperty);
        /// <summary>Today button.</summary>
        public static readonly DependencyProperty ShowTodayButtonProperty = Shared(NepaliCalendar.ShowTodayButtonProperty);
        /// <summary>Clear button.</summary>
        public static readonly DependencyProperty ShowClearButtonProperty = Shared(NepaliCalendar.ShowClearButtonProperty);
        /// <summary>Fixed today.</summary>
        public static readonly DependencyProperty TodayDateProperty = Shared(NepaliCalendar.TodayDateProperty);

        private static readonly DependencyProperty[] SharedProperties =
        {
            ModeProperty, LanguageCodeProperty, DevanagariDigitsProperty, FirstDayOfWeekProperty, WeekendDaysProperty, MinDateProperty,
            MaxDateProperty, IsDateDisabledProperty, DayDecoratorProperty, ShowAdDatesProperty, ShowOtherMonthsProperty,
            ShowTodayButtonProperty, ShowClearButtonProperty, TodayDateProperty,
        };

        /// <summary>Single date or a start–end range.</summary>
        [Category("Nepali Date")]
        public NepaliPickerMode Mode { get => (NepaliPickerMode)GetValue(ModeProperty); set => SetValue(ModeProperty, value); }
        /// <summary>Language: en, ne (default) or hi. (<see cref="FrameworkElement.Language"/> is WPF's own property.)</summary>
        [Category("Nepali Date")]
        public string LanguageCode { get => (string)GetValue(LanguageCodeProperty); set => SetValue(LanguageCodeProperty, value); }
        /// <summary>Devanagari digits; null = yes for ne/hi, no for en.</summary>
        [Category("Nepali Date")]
        public bool? DevanagariDigits { get => (bool?)GetValue(DevanagariDigitsProperty); set => SetValue(DevanagariDigitsProperty, value); }
        /// <summary>First column of the week, 0 = Sunday … 6 = Saturday.</summary>
        [Category("Nepali Date")]
        public int FirstDayOfWeek { get => (int)GetValue(FirstDayOfWeekProperty); set => SetValue(FirstDayOfWeekProperty, value); }
        /// <summary>Weekend days, e.g. <c>"6"</c> or <c>"0,6"</c>.</summary>
        [TypeConverter(typeof(WeekdayListConverter)), Category("Nepali Date")]
        public int[] WeekendDays { get => (int[])GetValue(WeekendDaysProperty); set => SetValue(WeekendDaysProperty, value); }
        /// <summary>Earliest date that can be chosen.</summary>
        [TypeConverter(typeof(NepaliDateConverter)), Category("Nepali Date")]
        public NepaliDate? MinDate { get => (NepaliDate?)GetValue(MinDateProperty); set => SetValue(MinDateProperty, value); }
        /// <summary>Latest date that can be chosen.</summary>
        [TypeConverter(typeof(NepaliDateConverter)), Category("Nepali Date")]
        public NepaliDate? MaxDate { get => (NepaliDate?)GetValue(MaxDateProperty); set => SetValue(MaxDateProperty, value); }
        /// <summary>Days for which the function returns true cannot be chosen.</summary>
        public Func<NepaliDate, bool>? IsDateDisabled { get => (Func<NepaliDate, bool>?)GetValue(IsDateDisabledProperty); set => SetValue(IsDateDisabledProperty, value); }
        /// <summary>Labels, dots, colours and tooltips for holidays and events.</summary>
        public Func<NepaliDate, NepaliDayDecoration?>? DayDecorator { get => (Func<NepaliDate, NepaliDayDecoration?>?)GetValue(DayDecoratorProperty); set => SetValue(DayDecoratorProperty, value); }
        /// <summary>AD day numbers and AD months.</summary>
        [Category("Nepali Date")]
        public bool ShowAdDates { get => (bool)GetValue(ShowAdDatesProperty); set => SetValue(ShowAdDatesProperty, value); }
        /// <summary>Days of neighbouring months.</summary>
        [Category("Nepali Date")]
        public bool ShowOtherMonths { get => (bool)GetValue(ShowOtherMonthsProperty); set => SetValue(ShowOtherMonthsProperty, value); }
        /// <summary>Today button.</summary>
        [Category("Nepali Date")]
        public bool ShowTodayButton { get => (bool)GetValue(ShowTodayButtonProperty); set => SetValue(ShowTodayButtonProperty, value); }
        /// <summary>Clear button.</summary>
        [Category("Nepali Date")]
        public bool ShowClearButton { get => (bool)GetValue(ShowClearButtonProperty); set => SetValue(ShowClearButtonProperty, value); }
        /// <summary>A fixed "today" (tests, demos).</summary>
        [TypeConverter(typeof(NepaliDateConverter)), Category("Nepali Date")]
        public NepaliDate? TodayDate { get => (NepaliDate?)GetValue(TodayDateProperty); set => SetValue(TodayDateProperty, value); }

        /// <summary>Format pattern of the field.</summary>
        public static readonly DependencyProperty DisplayFormatProperty = DependencyProperty.Register(nameof(DisplayFormat), typeof(string), typeof(NepaliDatePicker),
            new FrameworkPropertyMetadata(PickerOptions.DefaultDisplayFormat, (d, e) => ((NepaliDatePicker)d).OnSettingChanged()));
        /// <summary>Format pattern of the field (default <c>d MMMM yyyy</c>).</summary>
        [Category("Nepali Date")]
        public string DisplayFormat { get => (string)GetValue(DisplayFormatProperty); set => SetValue(DisplayFormatProperty, value); }

        /// <summary>Placeholder.</summary>
        public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(nameof(Placeholder), typeof(string), typeof(NepaliDatePicker),
            new FrameworkPropertyMetadata(null, (d, e) => ((NepaliDatePicker)d).OnSettingChanged()));
        /// <summary>Placeholder of the field; null = a text in the chosen language.</summary>
        [Category("Nepali Date")]
        public string? Placeholder { get => (string?)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }

        /// <summary>Read-only.</summary>
        public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(nameof(IsReadOnly), typeof(bool), typeof(NepaliDatePicker),
            new FrameworkPropertyMetadata(false, (d, e) => { var p = (NepaliDatePicker)d; if (p.IsReadOnly) p.IsDropDownOpen = false; }));
        /// <summary>The value can be seen and copied but not changed.</summary>
        [Category("Nepali Date")]
        public bool IsReadOnly { get => (bool)GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }

        /// <summary>The popup is open.</summary>
        public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(nameof(IsDropDownOpen), typeof(bool), typeof(NepaliDatePicker),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsDropDownOpenChanged, CoerceIsDropDownOpen));
        /// <summary>True while the calendar popup is open.</summary>
        public bool IsDropDownOpen { get => (bool)GetValue(IsDropDownOpenProperty); set => SetValue(IsDropDownOpenProperty, value); }

        private static readonly DependencyPropertyKey PlaceholderTextPropertyKey = DependencyProperty.RegisterReadOnly(nameof(PlaceholderText), typeof(string), typeof(NepaliDatePicker), new PropertyMetadata(""));
        /// <summary>The placeholder shown (Placeholder or the language default).</summary>
        public static readonly DependencyProperty PlaceholderTextProperty = PlaceholderTextPropertyKey.DependencyProperty;
        /// <summary>The placeholder shown (Placeholder or the language default).</summary>
        public string PlaceholderText => (string)GetValue(PlaceholderTextProperty);

        private static readonly DependencyPropertyKey PlaceholderVisibilityPropertyKey = DependencyProperty.RegisterReadOnly(nameof(PlaceholderVisibility), typeof(Visibility), typeof(NepaliDatePicker), new PropertyMetadata(Visibility.Visible));
        /// <summary>Visible while the field is empty.</summary>
        public static readonly DependencyProperty PlaceholderVisibilityProperty = PlaceholderVisibilityPropertyKey.DependencyProperty;
        /// <summary>Visible while the field is empty.</summary>
        public Visibility PlaceholderVisibility => (Visibility)GetValue(PlaceholderVisibilityProperty);

        private static readonly DependencyPropertyKey InputErrorPropertyKey = DependencyProperty.RegisterReadOnly(nameof(InputError), typeof(string), typeof(NepaliDatePicker), new PropertyMetadata(null));
        /// <summary>Message when the typed text is not a date that can be chosen; null otherwise.</summary>
        public static readonly DependencyProperty InputErrorProperty = InputErrorPropertyKey.DependencyProperty;
        /// <summary>Message when the typed text is not a date that can be chosen; null otherwise.</summary>
        public string? InputError => (string?)GetValue(InputErrorProperty);

        private static readonly DependencyPropertyKey HasInputErrorPropertyKey = DependencyProperty.RegisterReadOnly(nameof(HasInputError), typeof(bool), typeof(NepaliDatePicker), new PropertyMetadata(false));
        /// <summary>True while <see cref="InputError"/> is set.</summary>
        public static readonly DependencyProperty HasInputErrorProperty = HasInputErrorPropertyKey.DependencyProperty;
        /// <summary>True while <see cref="InputError"/> is set.</summary>
        public bool HasInputError => (bool)GetValue(HasInputErrorProperty);

        private static readonly DependencyPropertyKey DisplayTextPropertyKey = DependencyProperty.RegisterReadOnly(nameof(DisplayText), typeof(string), typeof(NepaliDatePicker), new PropertyMetadata(""));
        /// <summary>The value written with DisplayFormat in the chosen language and digits.</summary>
        public static readonly DependencyProperty DisplayTextProperty = DisplayTextPropertyKey.DependencyProperty;
        /// <summary>The value written with DisplayFormat in the chosen language and digits.</summary>
        public string DisplayText => (string)GetValue(DisplayTextProperty);

        /// <summary>The calendar of the popup (after the template is applied).</summary>
        public NepaliCalendar? Calendar => _calendar;

        private void OnSettingChanged()
        {
            ReadSettings();
            UpdateText();
        }

        private void ReadSettings()
        {
            _o.RangeMode = Mode == NepaliPickerMode.Range;
            _o.Language = LanguageCode;
            _o.DevanagariDigits = DevanagariDigits;
            _o.FirstDayOfWeek = FirstDayOfWeek;
            _o.WeekendDays = WeekendDays;
            _o.MinDate = MinDate;
            _o.MaxDate = MaxDate;
            _o.IsDateDisabled = IsDateDisabled;
            _o.ShowAdDates = ShowAdDates;
            _o.ShowOtherMonths = ShowOtherMonths;
            _o.ShowTodayButton = ShowTodayButton;
            _o.ShowClearButton = ShowClearButton;
            _o.TodayOverride = TodayDate;
            _o.DisplayFormat = string.IsNullOrEmpty(DisplayFormat) ? PickerOptions.DefaultDisplayFormat : DisplayFormat;
            _o.Placeholder = Placeholder;
            SetValue(PlaceholderTextPropertyKey, _o.EffectivePlaceholder);
            if (_text != null) AutomationProperties.SetName(_text, _o.RangeMode ? _o.Strings.ChooseRange : _o.Strings.ChooseDate);
        }

        // ================================================================ text

        private string FormattedValue() => _o.RangeMode ? PickerCore.FormatRange(SelectedRangeStart, SelectedRangeEnd, _o) : PickerCore.FormatDate(Value, null, _o);

        private void UpdateText()
        {
            string t = FormattedValue();
            SetValue(DisplayTextPropertyKey, t);
            if (_text != null)
            {
                _settingText = true;
                try { _text.Text = t; }
                finally { _settingText = false; }
            }
            SetError(null);
            UpdatePlaceholder();
        }

        private void UpdatePlaceholder() =>
            SetValue(PlaceholderVisibilityPropertyKey, string.IsNullOrEmpty(_text?.Text ?? DisplayText) ? Visibility.Visible : Visibility.Collapsed);

        private void SetError(string? message)
        {
            SetValue(InputErrorPropertyKey, message);
            SetValue(HasInputErrorPropertyKey, message != null);
            if (_text != null) _text.ToolTip = message;
        }

        /// <summary>The text in the field (typed or formatted).</summary>
        public string Text
        {
            get => _text?.Text ?? DisplayText;
            set { if (_text != null) _text.Text = value ?? ""; }
        }

        /// <summary>
        /// Commits the typed text: empty clears; a date that does not parse or cannot be chosen sets
        /// <see cref="InputError"/> and keeps the old value. Called on Enter and when the field loses focus.
        /// </summary>
        public bool CommitText()
        {
            if (IsReadOnly || _text == null) return false;
            if (_text.Text == FormattedValue()) { SetError(null); return true; }
            var r = PickerCore.CommitText(_text.Text, _o);
            if (!r.Ok) { SetError(PickerCore.ErrorText(r.Error, _o)); return false; }
            if (_o.RangeMode)
            {
                SetCurrentValue(SelectedRangeStartProperty, r.Start);
                SetCurrentValue(SelectedRangeEndProperty, r.End);
            }
            else SetCurrentValue(ValueProperty, r.Value);
            UpdateText();
            return true;
        }

        // ================================================================ template

        /// <inheritdoc/>
        public override void OnApplyTemplate()
        {
            if (_text != null)
            {
                _text.PreviewKeyDown -= OnTextKeyDown;
                _text.LostKeyboardFocus -= OnTextLostFocus;
                _text.TextChanged -= OnTextChanged;
            }
            if (_popup != null) _popup.Closed -= OnPopupClosed;
            if (_calendar != null)
            {
                _calendar.Committed -= OnCalendarCommitted;
                _calendar.EscapePressed -= OnCalendarEscape;
            }
            base.OnApplyTemplate();
            _text = GetTemplateChild(PartTextBox) as TextBox;
            _popup = GetTemplateChild(PartPopup) as Popup;
            _calendar = GetTemplateChild(PartCalendar) as NepaliCalendar;
            if (_text != null)
            {
                _text.PreviewKeyDown += OnTextKeyDown;
                _text.LostKeyboardFocus += OnTextLostFocus;
                _text.TextChanged += OnTextChanged;
            }
            if (_popup != null) _popup.Closed += OnPopupClosed;
            if (_calendar != null)
            {
                foreach (var dp in SharedProperties) BindingOperations.SetBinding(_calendar, dp, new Binding(dp.Name) { Source = this, Mode = BindingMode.OneWay });
                foreach (var dp in new[] { ValueProperty, SelectedRangeStartProperty, SelectedRangeEndProperty })
                    BindingOperations.SetBinding(_calendar, dp, new Binding(dp.Name) { Source = this, Mode = BindingMode.TwoWay });
                _calendar.Committed += OnCalendarCommitted;
                _calendar.EscapePressed += OnCalendarEscape;
                // The popup calendar's own routed events are this field's business; the field raises its own.
                _calendar.AddHandler(NepaliCalendar.ValueChangedEvent, new RoutedPropertyChangedEventHandler<NepaliDate?>((s, e) => e.Handled = true));
                _calendar.AddHandler(NepaliCalendar.RangeChangedEvent, new RoutedEventHandler((s, e) => e.Handled = true));
                _calendar.AddHandler(NepaliCalendar.MonthChangedEvent, new NepaliMonthChangedEventHandler((s, e) =>
                {
                    e.Handled = true;
                    RaiseEvent(new NepaliMonthChangedEventArgs(MonthChangedEvent, e.Year, e.Month) { Source = this });
                }));
            }
            ReadSettings();
            UpdateText();
        }

        private void OnTextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_settingText && InputError != null) SetError(null);
            UpdatePlaceholder();
        }

        private void OnTextLostFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            if (!IsDropDownOpen) CommitText();
        }

        private void OnTextKeyDown(object sender, KeyEventArgs e)
        {
            if (HandleKey(e.Key == Key.System ? e.SystemKey : e.Key, Keyboard.Modifiers)) e.Handled = true;
        }

        /// <summary>
        /// Handles a key as the field does (Alt+Down / F4 open or close the calendar, Enter commits the text, Escape
        /// undoes invalid text). For automation and tests. Returns true if handled.
        /// </summary>
        public bool HandleKey(Key key, ModifierKeys modifiers)
        {
            if (((modifiers & ModifierKeys.Alt) != 0 && key == Key.Down) || key == Key.F4)
            {
                SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
                return true;
            }
            if (key == Key.Enter) { CommitText(); return true; }
            if (key == Key.Escape && InputError != null) { UpdateText(); return true; }
            return false;
        }

        private static object CoerceIsDropDownOpen(DependencyObject d, object value)
        {
            var p = (NepaliDatePicker)d;
            if ((bool)value && (!p.IsEnabled || p.IsReadOnly)) return false;
            // A click on the toggle that just closed the popup (StaysOpen=False) must not reopen it.
            if ((bool)value && (DateTime.UtcNow - p._closedAt).TotalMilliseconds < 200 && Mouse.LeftButton == MouseButtonState.Pressed) return false;
            return value;
        }

        private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var p = (NepaliDatePicker)d;
            if ((bool)e.NewValue)
            {
                p.CommitText();
                p._calendar?.ResetView();
                p.RaiseEvent(new RoutedEventArgs(DropDownOpenedEvent, p));
                p.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => p._calendar?.FocusTarget()));
            }
            else
            {
                p._closedAt = DateTime.UtcNow;
                p.UpdateText();
                if (p.IsKeyboardFocusWithin || p._calendar?.IsKeyboardFocusWithin == true) p._text?.Focus();
                p.RaiseEvent(new RoutedEventArgs(DropDownClosedEvent, p));
            }
        }

        private void OnPopupClosed(object? sender, EventArgs e)
        {
            _closedAt = DateTime.UtcNow;
            if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false);
        }

        private void OnCalendarCommitted(object? sender, EventArgs e) => SetCurrentValue(IsDropDownOpenProperty, false);

        private void OnCalendarEscape(object? sender, EventArgs e)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
            _text?.Focus();
        }

        // ================================================================ events

        /// <summary>The value changed.</summary>
        public static readonly RoutedEvent ValueChangedEvent = NepaliCalendar.ValueChangedEvent.AddOwner(typeof(NepaliDatePicker));
        /// <summary>The value changed (single mode).</summary>
        public event RoutedPropertyChangedEventHandler<NepaliDate?> ValueChanged { add => AddHandler(ValueChangedEvent, value); remove => RemoveHandler(ValueChangedEvent, value); }

        /// <summary>The range changed.</summary>
        public static readonly RoutedEvent RangeChangedEvent = NepaliCalendar.RangeChangedEvent.AddOwner(typeof(NepaliDatePicker));
        /// <summary>The range changed (range mode).</summary>
        public event RoutedEventHandler RangeChanged { add => AddHandler(RangeChangedEvent, value); remove => RemoveHandler(RangeChangedEvent, value); }

        /// <summary>The month shown in the popup changed.</summary>
        public static readonly RoutedEvent MonthChangedEvent = NepaliCalendar.MonthChangedEvent.AddOwner(typeof(NepaliDatePicker));
        /// <summary>The month shown in the popup changed.</summary>
        public event NepaliMonthChangedEventHandler MonthChanged { add => AddHandler(MonthChangedEvent, value); remove => RemoveHandler(MonthChangedEvent, value); }

        /// <summary>The popup opened.</summary>
        public static readonly RoutedEvent DropDownOpenedEvent = EventManager.RegisterRoutedEvent(nameof(DropDownOpened), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(NepaliDatePicker));
        /// <summary>The popup opened.</summary>
        public event RoutedEventHandler DropDownOpened { add => AddHandler(DropDownOpenedEvent, value); remove => RemoveHandler(DropDownOpenedEvent, value); }

        /// <summary>The popup closed.</summary>
        public static readonly RoutedEvent DropDownClosedEvent = EventManager.RegisterRoutedEvent(nameof(DropDownClosed), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(NepaliDatePicker));
        /// <summary>The popup closed.</summary>
        public event RoutedEventHandler DropDownClosed { add => AddHandler(DropDownClosedEvent, value); remove => RemoveHandler(DropDownClosedEvent, value); }

        /// <inheritdoc/>
        protected override AutomationPeer OnCreateAutomationPeer() => new PickerAutomationPeer(this);

        private sealed class PickerAutomationPeer : FrameworkElementAutomationPeer
        {
            public PickerAutomationPeer(NepaliDatePicker owner) : base(owner) { }
            protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ComboBox;
            protected override string GetClassNameCore() => nameof(NepaliDatePicker);
            protected override string GetNameCore()
            {
                string n = base.GetNameCore();
                var p = (NepaliDatePicker)Owner;
                return string.IsNullOrEmpty(n) ? (p._o.RangeMode ? p._o.Strings.ChooseRange : p._o.Strings.ChooseDate) : n;
            }
        }
    }
}
