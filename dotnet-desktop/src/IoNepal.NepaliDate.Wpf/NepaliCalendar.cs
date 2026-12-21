// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using IoNepal.NepaliDate.Pickers;

namespace IoNepal.NepaliDate.Wpf
{
    /// <summary>
    /// A lookless Bikram Sambat month calendar (default template in Themes/Generic.xaml; colours and sizes from
    /// <see cref="NepaliCalendarResources"/>). Click the title for the month list, again for the year list. Every
    /// date follows Surya-Dhruva 1.0 (सूर्य-ध्रुव नियम १.०), the fixed Jyotis Patro calendar standard built on the
    /// Surya Siddhanta.
    /// </summary>
    [TemplatePart(Name = PartDays, Type = typeof(ItemsControl))]
    [TemplatePart(Name = PartList, Type = typeof(ItemsControl))]
    public class NepaliCalendar : Control
    {
        private const string PartDays = "PART_Days";
        private const string PartList = "PART_List";

        internal readonly PickerOptions Options = new PickerOptions();
        internal readonly CalendarState State;
        private readonly NepaliCalendarDay[] _days = new NepaliCalendarDay[42];
        private ItemsControl? _daysHost, _listHost;
        private bool _syncing;
        private string _weekdaySignature = "";

        static NepaliCalendar()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(NepaliCalendar), new FrameworkPropertyMetadata(typeof(NepaliCalendar)));
            KeyboardNavigation.TabNavigationProperty.OverrideMetadata(typeof(NepaliCalendar), new FrameworkPropertyMetadata(KeyboardNavigationMode.Local));
            KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(typeof(NepaliCalendar), new FrameworkPropertyMetadata(KeyboardNavigationMode.None));
            Register(PreviousCommand, c => c.State.Previous());
            Register(NextCommand, c => c.State.Next());
            Register(TitleCommand, c => c.State.TitleClicked());
            Register(TodayCommand, c => c.State.PickToday());
            Register(ClearCommand, c => c.State.Clear());
            CommandManager.RegisterClassCommandBinding(typeof(NepaliCalendar), new CommandBinding(SelectDayCommand,
                (s, e) => { if (s is NepaliCalendar c && e.Parameter is NepaliCalendarDay d && d.Date != null) c.State.PickDay(d.Date.Value); },
                (s, e) => { e.CanExecute = true; }));
            CommandManager.RegisterClassCommandBinding(typeof(NepaliCalendar), new CommandBinding(SelectItemCommand,
                (s, e) =>
                {
                    if (s is NepaliCalendar c && e.Parameter is NepaliCalendarListItem it)
                    {
                        if (c.State.View == PickerView.Months) c.State.PickMonth(it.Value); else c.State.PickYear(it.Value);
                    }
                },
                (s, e) => { e.CanExecute = true; }));
        }

        private static void Register(RoutedCommand cmd, Action<NepaliCalendar> run)
        {
            CommandManager.RegisterClassCommandBinding(typeof(NepaliCalendar), new CommandBinding(cmd,
                (s, e) => { if (s is NepaliCalendar c) run(c); },
                (s, e) =>
                {
                    if (s is NepaliCalendar c)
                        e.CanExecute = c.IsEnabled && (cmd == PreviousCommand ? c.State.CanPrevious : cmd == NextCommand ? c.State.CanNext : true);
                }));
        }

        /// <summary>Creates a calendar.</summary>
        public NepaliCalendar()
        {
            for (int i = 0; i < 42; i++) _days[i] = new NepaliCalendarDay();
            State = new CalendarState(Options);
            State.Changed += Rebuild;
            State.ValueChanged += OnStateValueChanged;
            State.RangeChanged += OnStateRangeChanged;
            State.MonthChanged += OnStateMonthChanged;
            State.Committed += () => Committed?.Invoke(this, EventArgs.Empty);
            SetValue(DaysPropertyKey, Array.AsReadOnly(_days));
            Rebuild();
        }

        // ================================================================ commands

        /// <summary>Previous month / year / year page.</summary>
        public static readonly RoutedUICommand PreviousCommand = new RoutedUICommand("Previous", "Previous", typeof(NepaliCalendar));
        /// <summary>Next month / year / year page.</summary>
        public static readonly RoutedUICommand NextCommand = new RoutedUICommand("Next", "Next", typeof(NepaliCalendar));
        /// <summary>Title: month list, then year list.</summary>
        public static readonly RoutedUICommand TitleCommand = new RoutedUICommand("Title", "Title", typeof(NepaliCalendar));
        /// <summary>Choose a day (parameter: <see cref="NepaliCalendarDay"/>).</summary>
        public static readonly RoutedUICommand SelectDayCommand = new RoutedUICommand("SelectDay", "SelectDay", typeof(NepaliCalendar));
        /// <summary>Choose a month or year (parameter: <see cref="NepaliCalendarListItem"/>).</summary>
        public static readonly RoutedUICommand SelectItemCommand = new RoutedUICommand("SelectItem", "SelectItem", typeof(NepaliCalendar));
        /// <summary>Today button.</summary>
        public static readonly RoutedUICommand TodayCommand = new RoutedUICommand("Today", "Today", typeof(NepaliCalendar));
        /// <summary>Clear button.</summary>
        public static readonly RoutedUICommand ClearCommand = new RoutedUICommand("Clear", "Clear", typeof(NepaliCalendar));

        // ================================================================ value

        /// <summary>The selected date (single mode). Binds two-way by default.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(NepaliDate?), typeof(NepaliCalendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, e) => ((NepaliCalendar)d).OnValuePropertyChanged()));

        /// <summary>The selected date (single mode), or null.</summary>
        [TypeConverter(typeof(NepaliDateConverter)), Category("Nepali Date")]
        public NepaliDate? Value { get => (NepaliDate?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>The selected date as an AD DateTime (for binding to database columns). Binds two-way by default.</summary>
        public static readonly DependencyProperty ValueAdProperty = DependencyProperty.Register(nameof(ValueAd), typeof(DateTime?), typeof(NepaliCalendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, e) => ((NepaliCalendar)d).OnValueAdPropertyChanged()));

        /// <summary>The selected date as an AD <see cref="DateTime"/>, or null.</summary>
        [Category("Nepali Date")]
        public DateTime? ValueAd { get => (DateTime?)GetValue(ValueAdProperty); set => SetValue(ValueAdProperty, value); }

        /// <summary>Start of the selected range (range mode). Binds two-way by default.</summary>
        public static readonly DependencyProperty SelectedRangeStartProperty = DependencyProperty.Register(nameof(SelectedRangeStart), typeof(NepaliDate?), typeof(NepaliCalendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, e) => ((NepaliCalendar)d).OnRangePropertyChanged()));

        /// <summary>Start of the selected range.</summary>
        [TypeConverter(typeof(NepaliDateConverter)), Category("Nepali Date")]
        public NepaliDate? SelectedRangeStart { get => (NepaliDate?)GetValue(SelectedRangeStartProperty); set => SetValue(SelectedRangeStartProperty, value); }

        /// <summary>End of the selected range (range mode). Binds two-way by default.</summary>
        public static readonly DependencyProperty SelectedRangeEndProperty = DependencyProperty.Register(nameof(SelectedRangeEnd), typeof(NepaliDate?), typeof(NepaliCalendar),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, (d, e) => ((NepaliCalendar)d).OnRangePropertyChanged()));

        /// <summary>End of the selected range (≥ start).</summary>
        [TypeConverter(typeof(NepaliDateConverter)), Category("Nepali Date")]
        public NepaliDate? SelectedRangeEnd { get => (NepaliDate?)GetValue(SelectedRangeEndProperty); set => SetValue(SelectedRangeEndProperty, value); }

        private void OnValuePropertyChanged()
        {
            if (_syncing) return;
            State.SetValue(Value);
            SyncValueAd();
        }

        private void OnValueAdPropertyChanged()
        {
            if (_syncing) return;
            State.SetValue(ValueAd == null ? (NepaliDate?)null : NepaliDate.FromAd(ValueAd.Value));
        }

        private void OnRangePropertyChanged()
        {
            if (_syncing) return;
            State.SetRange(SelectedRangeStart, SelectedRangeEnd);
        }

        private void SyncValueAd()
        {
            _syncing = true;
            try { SetCurrentValue(ValueAdProperty, State.Value?.ToDateTime()); }
            finally { _syncing = false; }
        }

        private void OnStateValueChanged(NepaliDate? oldValue, NepaliDate? newValue)
        {
            _syncing = true;
            try
            {
                SetCurrentValue(ValueProperty, newValue);
                SetCurrentValue(ValueAdProperty, newValue?.ToDateTime());
            }
            finally { _syncing = false; }
            RaiseEvent(new RoutedPropertyChangedEventArgs<NepaliDate?>(oldValue, newValue, ValueChangedEvent));
        }

        private void OnStateRangeChanged()
        {
            _syncing = true;
            try
            {
                SetCurrentValue(SelectedRangeStartProperty, State.RangeStart);
                SetCurrentValue(SelectedRangeEndProperty, State.RangeEnd);
            }
            finally { _syncing = false; }
            RaiseEvent(new RoutedEventArgs(RangeChangedEvent, this));
        }

        private void OnStateMonthChanged(int year, int month) =>
            RaiseEvent(new NepaliMonthChangedEventArgs(MonthChangedEvent, year, month) { Source = this });

        // ================================================================ settings

        private static DependencyProperty Setting(string name, Type type, object? defaultValue, Action<NepaliCalendar> apply) =>
            DependencyProperty.Register(name, type, typeof(NepaliCalendar), new FrameworkPropertyMetadata(defaultValue, (d, e) =>
            {
                var c = (NepaliCalendar)d;
                apply(c);
                c.State.OptionsChanged();
            }));

        /// <summary>Single date or range.</summary>
        public static readonly DependencyProperty ModeProperty = Setting(nameof(Mode), typeof(NepaliPickerMode), NepaliPickerMode.Single,
            c => c.Options.RangeMode = c.Mode == NepaliPickerMode.Range);
        /// <summary>Single date or a start–end range.</summary>
        [Category("Nepali Date")]
        public NepaliPickerMode Mode { get => (NepaliPickerMode)GetValue(ModeProperty); set => SetValue(ModeProperty, value); }

        /// <summary>en, ne or hi.</summary>
        public static readonly DependencyProperty LanguageCodeProperty = Setting(nameof(LanguageCode), typeof(string), "ne",
            c => c.Options.Language = c.LanguageCode);
        /// <summary>
        /// Language of names, buttons and accessible names: <c>en</c>, <c>ne</c> (default) or <c>hi</c>. (Named
        /// LanguageCode because <see cref="FrameworkElement.Language"/> already exists in WPF.)
        /// </summary>
        [Category("Nepali Date")]
        public string LanguageCode { get => (string)GetValue(LanguageCodeProperty); set => SetValue(LanguageCodeProperty, value); }

        /// <summary>Devanagari digits; null = yes for ne/hi, no for en.</summary>
        public static readonly DependencyProperty DevanagariDigitsProperty = Setting(nameof(DevanagariDigits), typeof(bool?), null,
            c => c.Options.DevanagariDigits = c.DevanagariDigits);
        /// <summary>Devanagari digits; null = yes for ne/hi, no for en.</summary>
        [Category("Nepali Date")]
        public bool? DevanagariDigits { get => (bool?)GetValue(DevanagariDigitsProperty); set => SetValue(DevanagariDigitsProperty, value); }

        /// <summary>First column of the week, 0 = Sunday … 6 = Saturday.</summary>
        public static readonly DependencyProperty FirstDayOfWeekProperty = Setting(nameof(FirstDayOfWeek), typeof(int), 0,
            c => c.Options.FirstDayOfWeek = c.FirstDayOfWeek);
        /// <summary>First column of the week, 0 = Sunday … 6 = Saturday.</summary>
        [Category("Nepali Date")]
        public int FirstDayOfWeek { get => (int)GetValue(FirstDayOfWeekProperty); set => SetValue(FirstDayOfWeekProperty, value); }

        /// <summary>Weekend days (default Saturday): XAML <c>WeekendDays="0,6"</c>.</summary>
        public static readonly DependencyProperty WeekendDaysProperty = Setting(nameof(WeekendDays), typeof(int[]), new[] { 6 },
            c => c.Options.WeekendDays = c.WeekendDays);
        /// <summary>Weekend days coloured as holidays, 0 = Sunday … 6 = Saturday.</summary>
        [TypeConverter(typeof(WeekdayListConverter)), Category("Nepali Date")]
        public int[] WeekendDays { get => (int[])GetValue(WeekendDaysProperty); set => SetValue(WeekendDaysProperty, value); }

        /// <summary>Earliest date that can be chosen.</summary>
        public static readonly DependencyProperty MinDateProperty = Setting(nameof(MinDate), typeof(NepaliDate?), null,
            c => c.Options.MinDate = c.MinDate);
        /// <summary>Earliest date that can be chosen (null = the library's first date).</summary>
        [TypeConverter(typeof(NepaliDateConverter)), Category("Nepali Date")]
        public NepaliDate? MinDate { get => (NepaliDate?)GetValue(MinDateProperty); set => SetValue(MinDateProperty, value); }

        /// <summary>Latest date that can be chosen.</summary>
        public static readonly DependencyProperty MaxDateProperty = Setting(nameof(MaxDate), typeof(NepaliDate?), null,
            c => c.Options.MaxDate = c.MaxDate);
        /// <summary>Latest date that can be chosen (null = the library's last date).</summary>
        [TypeConverter(typeof(NepaliDateConverter)), Category("Nepali Date")]
        public NepaliDate? MaxDate { get => (NepaliDate?)GetValue(MaxDateProperty); set => SetValue(MaxDateProperty, value); }

        /// <summary>Days for which the function returns true cannot be chosen.</summary>
        public static readonly DependencyProperty IsDateDisabledProperty = Setting(nameof(IsDateDisabled), typeof(Func<NepaliDate, bool>), null,
            c => c.Options.IsDateDisabled = c.IsDateDisabled);
        /// <summary>Days for which the function returns true cannot be chosen.</summary>
        public Func<NepaliDate, bool>? IsDateDisabled { get => (Func<NepaliDate, bool>?)GetValue(IsDateDisabledProperty); set => SetValue(IsDateDisabledProperty, value); }

        /// <summary>Labels, dots, colours and tooltips for holidays and events.</summary>
        public static readonly DependencyProperty DayDecoratorProperty = Setting(nameof(DayDecorator), typeof(Func<NepaliDate, NepaliDayDecoration?>), null,
            c => c.Options.TooltipOf = c.DayDecorator == null ? null : (Func<NepaliDate, string?>)(date => c.Decoration(date)?.Tooltip));
        /// <summary>Labels, dots, colours and tooltips for holidays and events.</summary>
        public Func<NepaliDate, NepaliDayDecoration?>? DayDecorator { get => (Func<NepaliDate, NepaliDayDecoration?>?)GetValue(DayDecoratorProperty); set => SetValue(DayDecoratorProperty, value); }

        /// <summary>AD day numbers in the cells and AD months in the title.</summary>
        public static readonly DependencyProperty ShowAdDatesProperty = Setting(nameof(ShowAdDates), typeof(bool), false,
            c => c.Options.ShowAdDates = c.ShowAdDates);
        /// <summary>AD day numbers in the cells and AD months in the title.</summary>
        [Category("Nepali Date")]
        public bool ShowAdDates { get => (bool)GetValue(ShowAdDatesProperty); set => SetValue(ShowAdDatesProperty, value); }

        /// <summary>Show the leading and trailing days of neighbouring months.</summary>
        public static readonly DependencyProperty ShowOtherMonthsProperty = Setting(nameof(ShowOtherMonths), typeof(bool), true,
            c => c.Options.ShowOtherMonths = c.ShowOtherMonths);
        /// <summary>Show the leading and trailing days of neighbouring months.</summary>
        [Category("Nepali Date")]
        public bool ShowOtherMonths { get => (bool)GetValue(ShowOtherMonthsProperty); set => SetValue(ShowOtherMonthsProperty, value); }

        /// <summary>Show the Today button.</summary>
        public static readonly DependencyProperty ShowTodayButtonProperty = Setting(nameof(ShowTodayButton), typeof(bool), true,
            c => c.Options.ShowTodayButton = c.ShowTodayButton);
        /// <summary>Show the Today button.</summary>
        [Category("Nepali Date")]
        public bool ShowTodayButton { get => (bool)GetValue(ShowTodayButtonProperty); set => SetValue(ShowTodayButtonProperty, value); }

        /// <summary>Show the Clear button.</summary>
        public static readonly DependencyProperty ShowClearButtonProperty = Setting(nameof(ShowClearButton), typeof(bool), false,
            c => c.Options.ShowClearButton = c.ShowClearButton);
        /// <summary>Show the Clear button.</summary>
        [Category("Nepali Date")]
        public bool ShowClearButton { get => (bool)GetValue(ShowClearButtonProperty); set => SetValue(ShowClearButtonProperty, value); }

        /// <summary>A fixed "today" (tests, demos); null = today in Nepal.</summary>
        public static readonly DependencyProperty TodayDateProperty = Setting(nameof(TodayDate), typeof(NepaliDate?), null,
            c => c.Options.TodayOverride = c.TodayDate);
        /// <summary>A fixed "today" (tests, demos); null = today in Nepal (UTC+5:45).</summary>
        [TypeConverter(typeof(NepaliDateConverter)), Category("Nepali Date")]
        public NepaliDate? TodayDate { get => (NepaliDate?)GetValue(TodayDateProperty); set => SetValue(TodayDateProperty, value); }

        internal NepaliDayDecoration? Decoration(NepaliDate date)
        {
            var f = DayDecorator;
            if (f == null) return null;
            try { return f(date); } catch (Exception) { return null; }
        }

        // ================================================================ what the template shows (read-only)

        private static DependencyPropertyKey ReadOnly(string name, Type type, object? def) =>
            DependencyProperty.RegisterReadOnly(name, type, typeof(NepaliCalendar), new PropertyMetadata(def));

        private static readonly DependencyPropertyKey DaysPropertyKey = ReadOnly(nameof(Days), typeof(IList<NepaliCalendarDay>), null);
        /// <summary>The 42 day cells.</summary>
        public static readonly DependencyProperty DaysProperty = DaysPropertyKey.DependencyProperty;
        /// <summary>The 42 day cells (6 weeks from FirstDayOfWeek).</summary>
        public IList<NepaliCalendarDay> Days => (IList<NepaliCalendarDay>)GetValue(DaysProperty);

        private static readonly DependencyPropertyKey WeekdaysPropertyKey = ReadOnly(nameof(Weekdays), typeof(IList<NepaliCalendarWeekday>), null);
        /// <summary>Weekday headers.</summary>
        public static readonly DependencyProperty WeekdaysProperty = WeekdaysPropertyKey.DependencyProperty;
        /// <summary>Weekday headers.</summary>
        public IList<NepaliCalendarWeekday> Weekdays => (IList<NepaliCalendarWeekday>)GetValue(WeekdaysProperty);

        private static readonly DependencyPropertyKey ListItemsPropertyKey = ReadOnly(nameof(ListItems), typeof(IList<NepaliCalendarListItem>), null);
        /// <summary>Months or years of the list view.</summary>
        public static readonly DependencyProperty ListItemsProperty = ListItemsPropertyKey.DependencyProperty;
        /// <summary>Months or years of the list view.</summary>
        public IList<NepaliCalendarListItem> ListItems => (IList<NepaliCalendarListItem>)GetValue(ListItemsProperty);

        private static readonly DependencyPropertyKey ListColumnsPropertyKey = ReadOnly(nameof(ListColumns), typeof(int), 3);
        /// <summary>Columns of the list view.</summary>
        public static readonly DependencyProperty ListColumnsProperty = ListColumnsPropertyKey.DependencyProperty;
        /// <summary>Columns of the list view.</summary>
        public int ListColumns => (int)GetValue(ListColumnsProperty);

        private static readonly DependencyPropertyKey TitlePropertyKey = ReadOnly(nameof(Title), typeof(string), "");
        /// <summary>Title.</summary>
        public static readonly DependencyProperty TitleProperty = TitlePropertyKey.DependencyProperty;
        /// <summary>Title ("Baisakh 2082", a year, or a year range).</summary>
        public string Title => (string)GetValue(TitleProperty);

        private static readonly DependencyPropertyKey AdTitlePropertyKey = ReadOnly(nameof(AdTitle), typeof(string), "");
        /// <summary>AD months of the shown month.</summary>
        public static readonly DependencyProperty AdTitleProperty = AdTitlePropertyKey.DependencyProperty;
        /// <summary>AD months of the shown month ("Apr–May 2025") when ShowAdDates is on.</summary>
        public string AdTitle => (string)GetValue(AdTitleProperty);

        private static readonly DependencyPropertyKey TitleAccessibleNamePropertyKey = ReadOnly(nameof(TitleAccessibleName), typeof(string), "");
        /// <summary>Accessible name of the title button.</summary>
        public static readonly DependencyProperty TitleAccessibleNameProperty = TitleAccessibleNamePropertyKey.DependencyProperty;
        /// <summary>Accessible name of the title button.</summary>
        public string TitleAccessibleName => (string)GetValue(TitleAccessibleNameProperty);

        private static readonly DependencyPropertyKey PreviousLabelPropertyKey = ReadOnly(nameof(PreviousLabel), typeof(string), "");
        /// <summary>Accessible name of the previous button.</summary>
        public static readonly DependencyProperty PreviousLabelProperty = PreviousLabelPropertyKey.DependencyProperty;
        /// <summary>Accessible name of the previous button.</summary>
        public string PreviousLabel => (string)GetValue(PreviousLabelProperty);

        private static readonly DependencyPropertyKey NextLabelPropertyKey = ReadOnly(nameof(NextLabel), typeof(string), "");
        /// <summary>Accessible name of the next button.</summary>
        public static readonly DependencyProperty NextLabelProperty = NextLabelPropertyKey.DependencyProperty;
        /// <summary>Accessible name of the next button.</summary>
        public string NextLabel => (string)GetValue(NextLabelProperty);

        private static readonly DependencyPropertyKey TodayLabelPropertyKey = ReadOnly(nameof(TodayLabel), typeof(string), "");
        /// <summary>Text of the Today button.</summary>
        public static readonly DependencyProperty TodayLabelProperty = TodayLabelPropertyKey.DependencyProperty;
        /// <summary>Text of the Today button.</summary>
        public string TodayLabel => (string)GetValue(TodayLabelProperty);

        private static readonly DependencyPropertyKey ClearLabelPropertyKey = ReadOnly(nameof(ClearLabel), typeof(string), "");
        /// <summary>Text of the Clear button.</summary>
        public static readonly DependencyProperty ClearLabelProperty = ClearLabelPropertyKey.DependencyProperty;
        /// <summary>Text of the Clear button.</summary>
        public string ClearLabel => (string)GetValue(ClearLabelProperty);

        private static readonly DependencyPropertyKey CurrentViewPropertyKey = ReadOnly(nameof(CurrentView), typeof(NepaliCalendarView), NepaliCalendarView.Days);
        /// <summary>The view now shown.</summary>
        public static readonly DependencyProperty CurrentViewProperty = CurrentViewPropertyKey.DependencyProperty;
        /// <summary>The view now shown.</summary>
        public NepaliCalendarView CurrentView => (NepaliCalendarView)GetValue(CurrentViewProperty);

        private static readonly DependencyPropertyKey DaysVisibilityPropertyKey = ReadOnly(nameof(DaysVisibility), typeof(Visibility), Visibility.Visible);
        /// <summary>Visible in the Days view.</summary>
        public static readonly DependencyProperty DaysVisibilityProperty = DaysVisibilityPropertyKey.DependencyProperty;
        /// <summary>Visible in the Days view.</summary>
        public Visibility DaysVisibility => (Visibility)GetValue(DaysVisibilityProperty);

        private static readonly DependencyPropertyKey ListVisibilityPropertyKey = ReadOnly(nameof(ListVisibility), typeof(Visibility), Visibility.Collapsed);
        /// <summary>Visible in the month and year lists.</summary>
        public static readonly DependencyProperty ListVisibilityProperty = ListVisibilityPropertyKey.DependencyProperty;
        /// <summary>Visible in the month and year lists.</summary>
        public Visibility ListVisibility => (Visibility)GetValue(ListVisibilityProperty);

        private static readonly DependencyPropertyKey AdTitleVisibilityPropertyKey = ReadOnly(nameof(AdTitleVisibility), typeof(Visibility), Visibility.Collapsed);
        /// <summary>Visible when the AD title is shown.</summary>
        public static readonly DependencyProperty AdTitleVisibilityProperty = AdTitleVisibilityPropertyKey.DependencyProperty;
        /// <summary>Visible when the AD title is shown.</summary>
        public Visibility AdTitleVisibility => (Visibility)GetValue(AdTitleVisibilityProperty);

        private static readonly DependencyPropertyKey TodayButtonVisibilityPropertyKey = ReadOnly(nameof(TodayButtonVisibility), typeof(Visibility), Visibility.Visible);
        /// <summary>Visibility of the Today button.</summary>
        public static readonly DependencyProperty TodayButtonVisibilityProperty = TodayButtonVisibilityPropertyKey.DependencyProperty;
        /// <summary>Visibility of the Today button.</summary>
        public Visibility TodayButtonVisibility => (Visibility)GetValue(TodayButtonVisibilityProperty);

        private static readonly DependencyPropertyKey ClearButtonVisibilityPropertyKey = ReadOnly(nameof(ClearButtonVisibility), typeof(Visibility), Visibility.Collapsed);
        /// <summary>Visibility of the Clear button.</summary>
        public static readonly DependencyProperty ClearButtonVisibilityProperty = ClearButtonVisibilityPropertyKey.DependencyProperty;
        /// <summary>Visibility of the Clear button.</summary>
        public Visibility ClearButtonVisibility => (Visibility)GetValue(ClearButtonVisibilityProperty);

        private static readonly DependencyPropertyKey FooterVisibilityPropertyKey = ReadOnly(nameof(FooterVisibility), typeof(Visibility), Visibility.Visible);
        /// <summary>Visibility of the footer.</summary>
        public static readonly DependencyProperty FooterVisibilityProperty = FooterVisibilityPropertyKey.DependencyProperty;
        /// <summary>Visibility of the footer.</summary>
        public Visibility FooterVisibility => (Visibility)GetValue(FooterVisibilityProperty);

        /// <summary>The BS year shown.</summary>
        public int DisplayYear => State.Year;
        /// <summary>The BS month shown.</summary>
        public int DisplayMonth => State.Month;
        /// <summary>The day with keyboard focus.</summary>
        public NepaliDate FocusedDate => State.Focus;

        private void Rebuild()
        {
            var o = Options;
            var st = o.Strings;
            var view = State.View;
            SetValue(CurrentViewPropertyKey, view == PickerView.Days ? NepaliCalendarView.Days : view == PickerView.Months ? NepaliCalendarView.Months : NepaliCalendarView.Years);
            SetValue(TitlePropertyKey, State.Title);
            SetValue(TitleAccessibleNamePropertyKey, State.Title + ". " + (view == PickerView.Days ? st.ChooseMonth : st.ChooseYear));
            SetValue(PreviousLabelPropertyKey, view == PickerView.Days ? st.PreviousMonth : view == PickerView.Months ? st.PreviousYear : st.PreviousYears);
            SetValue(NextLabelPropertyKey, view == PickerView.Days ? st.NextMonth : view == PickerView.Months ? st.NextYear : st.NextYears);
            SetValue(TodayLabelPropertyKey, st.Today);
            SetValue(ClearLabelPropertyKey, st.Clear);
            bool showAd = o.ShowAdDates && view == PickerView.Days;
            SetValue(AdTitlePropertyKey, showAd ? PickerCore.AdMonthsTitle(State.Year, State.Month, o) : "");
            SetValue(AdTitleVisibilityPropertyKey, showAd ? Visibility.Visible : Visibility.Collapsed);
            SetValue(DaysVisibilityPropertyKey, view == PickerView.Days ? Visibility.Visible : Visibility.Hidden);
            SetValue(ListVisibilityPropertyKey, view == PickerView.Days ? Visibility.Collapsed : Visibility.Visible);
            SetValue(TodayButtonVisibilityPropertyKey, o.ShowTodayButton ? Visibility.Visible : Visibility.Collapsed);
            SetValue(ClearButtonVisibilityPropertyKey, o.ShowClearButton ? Visibility.Visible : Visibility.Collapsed);
            SetValue(FooterVisibilityPropertyKey, o.ShowTodayButton || o.ShowClearButton ? Visibility.Visible : Visibility.Collapsed);

            var month = State.BuildMonth();
            string sig = o.Language + o.FirstDayOfWeek + PickerCore.WeekdaysToString(o.WeekendDays);
            if (sig != _weekdaySignature)
            {
                _weekdaySignature = sig;
                var list = new List<NepaliCalendarWeekday>();
                foreach (var h in month.Weekdays) list.Add(new NepaliCalendarWeekday(h));
                SetValue(WeekdaysPropertyKey, list.AsReadOnly());
            }
            for (int i = 0; i < 42; i++)
            {
                var c = month.Cells[i];
                _days[i].Update(c, c.Date != null && !c.Hidden ? Decoration(c.Date.Value) : null, o.RangeMode);
            }
            if (view != PickerView.Days)
            {
                var g = State.BuildGrid();
                var items = new List<NepaliCalendarListItem>();
                foreach (var it in g.Items)
                    items.Add(new NepaliCalendarListItem(it, view == PickerView.Months ? it.Label + " " + g.Title : it.Label, it.Value == State.GridFocus));
                SetValue(ListItemsPropertyKey, items.AsReadOnly());
                SetValue(ListColumnsPropertyKey, g.Columns);
            }
            CommandManager.InvalidateRequerySuggested();
            if (IsKeyboardFocusWithin) Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(FocusTarget));
        }

        // ================================================================ events

        /// <summary>The value changed.</summary>
        public static readonly RoutedEvent ValueChangedEvent = EventManager.RegisterRoutedEvent(nameof(ValueChanged), RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<NepaliDate?>), typeof(NepaliCalendar));
        /// <summary>The value changed (single mode).</summary>
        public event RoutedPropertyChangedEventHandler<NepaliDate?> ValueChanged { add => AddHandler(ValueChangedEvent, value); remove => RemoveHandler(ValueChangedEvent, value); }

        /// <summary>The range changed.</summary>
        public static readonly RoutedEvent RangeChangedEvent = EventManager.RegisterRoutedEvent(nameof(RangeChanged), RoutingStrategy.Bubble,
            typeof(RoutedEventHandler), typeof(NepaliCalendar));
        /// <summary>The range changed (range mode).</summary>
        public event RoutedEventHandler RangeChanged { add => AddHandler(RangeChangedEvent, value); remove => RemoveHandler(RangeChangedEvent, value); }

        /// <summary>The shown month changed.</summary>
        public static readonly RoutedEvent MonthChangedEvent = EventManager.RegisterRoutedEvent(nameof(MonthChanged), RoutingStrategy.Bubble,
            typeof(NepaliMonthChangedEventHandler), typeof(NepaliCalendar));
        /// <summary>The shown month changed.</summary>
        public event NepaliMonthChangedEventHandler MonthChanged { add => AddHandler(MonthChangedEvent, value); remove => RemoveHandler(MonthChangedEvent, value); }

        /// <summary>The user finished a choice (a date, a full range, Today or Clear).</summary>
        internal event EventHandler? Committed;

        /// <summary>Escape in the month view.</summary>
        internal event EventHandler? EscapePressed;

        // ================================================================ methods

        /// <summary>Shows a month (if any of its days is within MinDate–MaxDate).</summary>
        public bool ShowMonth(int year, int month) => State.ShowMonth(year, month);
        /// <summary>Previous month (or year / year page in the lists).</summary>
        public bool PreviousMonth() => State.Previous();
        /// <summary>Next month (or year / year page in the lists).</summary>
        public bool NextMonth() => State.Next();
        /// <summary>Chooses a day as a click would; false if it cannot be chosen.</summary>
        public bool SelectDate(NepaliDate date) => State.PickDay(date);
        /// <summary>Clears the value or range.</summary>
        public void Clear() => State.Clear();
        /// <summary>Shows the month of the value, else today's (clamped).</summary>
        public void ResetView() => State.ResetView();

        /// <summary>
        /// Handles a key as the calendar does (PICKER-SPEC §5): arrows, PageUp/PageDown (with Shift: a year),
        /// Home/End, Enter/Space, Escape. For automation and tests. Returns true if handled.
        /// </summary>
        public bool HandleKey(Key key, ModifierKeys modifiers)
        {
            if (!IsEnabled) return false;
            bool shift = (modifiers & ModifierKeys.Shift) != 0;
            switch (key)
            {
                case Key.Left: return State.Key(PickerKey.Left, shift);
                case Key.Right: return State.Key(PickerKey.Right, shift);
                case Key.Up: return State.Key(PickerKey.Up, shift);
                case Key.Down: return State.Key(PickerKey.Down, shift);
                case Key.PageUp: return State.Key(PickerKey.PageUp, shift);
                case Key.PageDown: return State.Key(PickerKey.PageDown, shift);
                case Key.Home: return State.Key(PickerKey.Home, shift);
                case Key.End: return State.Key(PickerKey.End, shift);
                case Key.Enter:
                case Key.Space:
                    State.Activate();
                    return true;
                case Key.Escape:
                    if (State.Escape()) return true;
                    if (EscapePressed != null) { EscapePressed(this, EventArgs.Empty); return true; }
                    return false;
            }
            return false;
        }

        /// <inheritdoc/>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Handled) return;
            if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0) return;
            if (HandleKey(e.Key, Keyboard.Modifiers)) e.Handled = true;
        }

        /// <inheritdoc/>
        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _daysHost = GetTemplateChild(PartDays) as ItemsControl;
            _listHost = GetTemplateChild(PartList) as ItemsControl;
        }

        /// <summary>Moves keyboard focus to the focused day (or month/year) button.</summary>
        public void FocusTarget()
        {
            var host = State.View == PickerView.Days ? _daysHost : _listHost;
            if (host == null) { Focus(); return; }
            host.UpdateLayout();
            foreach (var item in host.Items)
            {
                bool target = item is NepaliCalendarDay d ? d.IsFocusTarget : item is NepaliCalendarListItem li && li.IsFocusTarget;
                if (!target) continue;
                if (host.ItemContainerGenerator.ContainerFromItem(item) is DependencyObject container)
                {
                    var button = FindButton(container);
                    if (button != null && button.Focus()) return;
                }
            }
            Focus();
        }

        private static Button? FindButton(DependencyObject root)
        {
            if (root is Button b) return b;
            int n = VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < n; i++)
            {
                var r = FindButton(VisualTreeHelper.GetChild(root, i));
                if (r != null) return r;
            }
            return null;
        }

        /// <inheritdoc/>
        protected override AutomationPeer OnCreateAutomationPeer() => new NepaliCalendarAutomationPeer(this);

        private sealed class NepaliCalendarAutomationPeer : FrameworkElementAutomationPeer
        {
            public NepaliCalendarAutomationPeer(NepaliCalendar owner) : base(owner) { }
            private NepaliCalendar Cal => (NepaliCalendar)Owner;
            protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Calendar;
            protected override string GetClassNameCore() => nameof(NepaliCalendar);
            protected override string GetNameCore()
            {
                string n = base.GetNameCore();
                return string.IsNullOrEmpty(n) ? Cal.Options.Strings.Calendar + ", " + Cal.Title : n;
            }
        }
    }
}
