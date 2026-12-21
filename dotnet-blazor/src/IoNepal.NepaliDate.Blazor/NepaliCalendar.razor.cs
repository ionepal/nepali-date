// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IoNepal.NepaliDate.Pickers;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace IoNepal.NepaliDate.Blazor
{
    /// <summary>
    /// An inline Bikram Sambat calendar: month view with month/year quick navigation, single date or range, limits,
    /// disabled days, decorations, English/Nepali/Hindi, Devanagari digits, keyboard and screen reader support.
    /// </summary>
    public partial class NepaliCalendar
    {
        private static int _nextId;

        private readonly string _id = "np-" + Interlocked.Increment(ref _nextId).ToString(System.Globalization.CultureInfo.InvariantCulture);
        private readonly PickerOptions _options = new PickerOptions();
        private CalendarState _state = null!;
        private bool _committed;
        private bool _focusPending;
        private bool _hasParams;
        private NepaliDate? _lastValue, _lastStart, _lastEnd;
        private NepaliPickerMode _lastMode;
        private ElementReference _calendarRef, _focusDayRef, _gridFocusRef;
        private IJSObjectReference? _module;
        private bool _disposed;

        [Inject] private IServiceProvider Services { get; set; } = null!;

        // ------------------------------------------------------------ value

        /// <summary>The selected date (single mode). Use <c>@bind-Value</c>.</summary>
        [Parameter] public NepaliDate? Value { get; set; }

        /// <summary>Raised when the user chooses a date (single mode).</summary>
        [Parameter] public EventCallback<NepaliDate?> ValueChanged { get; set; }

        /// <summary><see cref="NepaliPickerMode.Single"/> (default) or <see cref="NepaliPickerMode.Range"/>.</summary>
        [Parameter] public NepaliPickerMode Mode { get; set; }

        /// <summary>First day of the selected range (range mode). Use <c>@bind-RangeStart</c>.</summary>
        [Parameter] public NepaliDate? RangeStart { get; set; }

        /// <summary>Raised when the range start changes.</summary>
        [Parameter] public EventCallback<NepaliDate?> RangeStartChanged { get; set; }

        /// <summary>Last day of the selected range (range mode). Use <c>@bind-RangeEnd</c>.</summary>
        [Parameter] public NepaliDate? RangeEnd { get; set; }

        /// <summary>Raised when the range end changes.</summary>
        [Parameter] public EventCallback<NepaliDate?> RangeEndChanged { get; set; }

        /// <summary>Raised when the user changes the range (start chosen, end chosen, Today or Clear).</summary>
        [Parameter] public EventCallback<NepaliDateRange> RangeChanged { get; set; }

        /// <summary>Raised when the user shows another month or year.</summary>
        [Parameter] public EventCallback<NepaliMonthChangedEventArgs> MonthChanged { get; set; }

        /// <summary>Raised when the user completes a choice: a date, the end of a range, Today or Clear.</summary>
        [Parameter] public EventCallback Committed { get; set; }

        // ------------------------------------------------------------ settings (PICKER-SPEC §3)

        /// <summary><c>"ne"</c> (default), <c>"en"</c> or <c>"hi"</c>: month and weekday names, buttons and accessible names.</summary>
        [Parameter] public string Language { get; set; } = "ne";

        /// <summary>Devanagari digits; <c>null</c> (default) = yes for ne/hi, no for en.</summary>
        [Parameter] public bool? DevanagariDigits { get; set; }

        /// <summary>First column of the week, 0 = Sunday (default) … 6 = Saturday.</summary>
        [Parameter] public int FirstDayOfWeek { get; set; }

        /// <summary>Weekdays coloured as holidays (0 = Sunday … 6 = Saturday); default Saturday.</summary>
        [Parameter] public IReadOnlyList<int>? WeekendDays { get; set; }

        /// <summary>Earliest day that can be chosen; navigation stops at its month.</summary>
        [Parameter] public NepaliDate? MinDate { get; set; }

        /// <summary>Latest day that can be chosen; navigation stops at its month.</summary>
        [Parameter] public NepaliDate? MaxDate { get; set; }

        /// <summary>Days for which this returns true cannot be chosen.</summary>
        [Parameter] public Func<NepaliDate, bool>? IsDateDisabled { get; set; }

        /// <summary>Holiday/event decoration of a day (label, dot, CSS class or style, tooltip); <c>null</c> = none.</summary>
        [Parameter] public Func<NepaliDate, NepaliDayDecoration?>? DayDecorator { get; set; }

        /// <summary>Small AD day numbers in the cells and the AD months in the title.</summary>
        [Parameter] public bool ShowAdDates { get; set; }

        /// <summary>Show (and allow choosing) the leading and trailing days of the neighbouring months (default true).</summary>
        [Parameter] public bool ShowOtherMonths { get; set; } = true;

        /// <summary>Today button in the footer (default true).</summary>
        [Parameter] public bool ShowTodayButton { get; set; } = true;

        /// <summary>Clear button in the footer (default false).</summary>
        [Parameter] public bool ShowClearButton { get; set; }

        /// <summary>Nothing can be clicked or chosen.</summary>
        [Parameter] public bool Disabled { get; set; }

        /// <summary>Months can be browsed but no date can be chosen.</summary>
        [Parameter] public bool ReadOnly { get; set; }

        /// <summary>Colour preset: Light (default), Dark or Auto (follows the browser).</summary>
        [Parameter] public NepaliPickerTheme Theme { get; set; }

        /// <summary>Theme settings written as <c>--np-*</c> CSS variables.</summary>
        [Parameter] public NepaliPickerThemeOptions? CustomTheme { get; set; }

        /// <summary>A fixed "today" (tests, demos); default: today in Nepal.</summary>
        [Parameter] public NepaliDate? Today { get; set; }

        /// <summary>Extra CSS classes of the outer element.</summary>
        [Parameter] public string? Class { get; set; }

        /// <summary>Inline CSS of the outer element (e.g. <c>--np-primary: #b00020</c>).</summary>
        [Parameter] public string? Style { get; set; }

        /// <summary>Other attributes of the outer element (id, aria-label, data-*, …).</summary>
        [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

        /// <summary>Used by <see cref="NepaliDatePicker"/> and <see cref="NepaliDateRangePicker"/>: draws only the calendar box.</summary>
        [Parameter, EditorBrowsable(EditorBrowsableState.Never)] public bool PopupMode { get; set; }

        /// <summary>Moves keyboard focus into the calendar when it is first shown.</summary>
        [Parameter] public bool AutoFocus { get; set; }

        /// <summary>Raised when Escape is pressed in the day view (a popup then closes).</summary>
        [Parameter] public EventCallback EscapePressed { get; set; }

        // ------------------------------------------------------------ public state

        /// <summary>BS year now shown.</summary>
        public int ShownYear => _state.Year;

        /// <summary>BS month now shown (1 = Baisakh).</summary>
        public int ShownMonth => _state.Month;

        /// <summary>Shows a month (if any of its days is inside the limits).</summary>
        public void ShowMonth(int year, int month)
        {
            if (_state.ShowMonth(year, month)) StateHasChanged();
        }

        // ------------------------------------------------------------ lifecycle

        /// <inheritdoc/>
        protected override void OnParametersSet()
        {
            _options.RangeMode = Mode == NepaliPickerMode.Range;
            _options.Language = Language;
            _options.DevanagariDigits = DevanagariDigits;
            _options.FirstDayOfWeek = FirstDayOfWeek;
            _options.WeekendDays = WeekendDays == null ? new[] { 6 } : WeekendDays.ToArray();
            _options.MinDate = MinDate;
            _options.MaxDate = MaxDate;
            _options.IsDateDisabled = IsDateDisabled;
            _options.TooltipOf = DayDecorator == null ? null : (Func<NepaliDate, string?>)(d => Decorate(d)?.Tooltip);
            _options.ShowAdDates = ShowAdDates;
            _options.ShowOtherMonths = ShowOtherMonths;
            _options.ShowTodayButton = ShowTodayButton;
            _options.ShowClearButton = ShowClearButton;
            _options.TodayOverride = Today;

            if (!_hasParams)
            {
                _hasParams = true;
                _state = new CalendarState(_options);
                _state.Committed += () => _committed = true;
                _lastMode = Mode;
                _lastValue = Value; _lastStart = RangeStart; _lastEnd = RangeEnd;
                if (Mode == NepaliPickerMode.Range) _state.SetRange(RangeStart, RangeEnd);
                else _state.SetValue(Value);
                _state.OptionsChanged();
                if (AutoFocus) _focusPending = true;
                return;
            }

            if (Mode != _lastMode)
            {
                _lastMode = Mode;
                _state.SetValue(Value, false);
                _state.SetRange(RangeStart, RangeEnd, false);
            }
            if (Value != _lastValue) { _lastValue = Value; _state.SetValue(Value, Mode == NepaliPickerMode.Single); }
            if (RangeStart != _lastStart || RangeEnd != _lastEnd)
            {
                _lastStart = RangeStart; _lastEnd = RangeEnd;
                _state.SetRange(RangeStart, RangeEnd, Mode == NepaliPickerMode.Range);
            }
            _state.OptionsChanged();
        }

        /// <inheritdoc/>
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                var module = await GetModuleAsync();
                if (module != null) await Safe(() => module.InvokeVoidAsync("init", _calendarRef).AsTask());
            }
            if (_focusPending)
            {
                _focusPending = false;
                var target = _state.View == PickerView.Days ? _focusDayRef : _gridFocusRef;
                if (target.Id != null) await Safe(() => target.FocusAsync().AsTask());
            }
        }

        private async Task<IJSObjectReference?> GetModuleAsync()
        {
            if (_module != null || _disposed) return _module;
            var js = Services.GetService(typeof(IJSRuntime)) as IJSRuntime;
            if (js == null) return null;
            try { _module = await js.InvokeAsync<IJSObjectReference>("import", "./_content/IoNepal.NepaliDate.Blazor/nepali-date-picker.js"); }
            catch (Exception e) when (IsJsUnavailable(e)) { _module = null; }
            return _module;
        }

        internal static bool IsJsUnavailable(Exception e) =>
            e is JSException || e is JSDisconnectedException || e is InvalidOperationException || e is TaskCanceledException || e is NotSupportedException;

        internal static async Task Safe(Func<Task> action)
        {
            try { await action(); }
            catch (Exception e) when (IsJsUnavailable(e)) { }
        }

        /// <inheritdoc/>
        public async ValueTask DisposeAsync()
        {
            _disposed = true;
            if (_module != null)
            {
                try { await _module.DisposeAsync(); }
                catch (Exception e) when (IsJsUnavailable(e)) { }
                _module = null;
            }
            GC.SuppressFinalize(this);
        }

        // ------------------------------------------------------------ drawing helpers

        private string RootClass
        {
            get
            {
                var cls = "np-root np-inline-mode" + ThemeClass(Theme);
                if (Disabled) cls += " np-is-disabled";
                if (ReadOnly) cls += " np-is-readonly";
                if (!string.IsNullOrWhiteSpace(Class)) cls += " " + Class!.Trim();
                return cls;
            }
        }

        internal static string ThemeClass(NepaliPickerTheme theme) =>
            theme == NepaliPickerTheme.Dark ? " np-dark" : theme == NepaliPickerTheme.Auto ? " np-auto" : "";

        internal static string? CombineStyle(NepaliPickerThemeOptions? theme, string? style)
        {
            string a = theme?.ToCss() ?? "";
            string b = (style ?? "").Trim();
            if (a.Length == 0) return b.Length == 0 ? null : b;
            if (b.Length == 0) return a;
            return a + " " + b;
        }

        private string? RootStyle => CombineStyle(CustomTheme, Style);

        private string TitleId => _id + "-title";

        private string CalendarLabel
        {
            get
            {
                if (AdditionalAttributes != null && AdditionalAttributes.TryGetValue("aria-label", out var l) && l is string t && t.Length > 0) return t;
                return _options.Strings.Calendar;
            }
        }

        private string LiveText()
        {
            if (_state.View != PickerView.Days) return _state.Title;
            string title = _state.Title;
            return _options.ShowAdDates ? title + ", " + PickerCore.AdMonthsTitle(_state.Year, _state.Month, _options) : title;
        }

        private string PrevLabel()
        {
            var s = _options.Strings;
            return _state.View == PickerView.Days ? s.PreviousMonth : _state.View == PickerView.Months ? s.PreviousYear : s.PreviousYears;
        }

        private string NextLabel()
        {
            var s = _options.Strings;
            return _state.View == PickerView.Days ? s.NextMonth : _state.View == PickerView.Months ? s.NextYear : s.NextYears;
        }

        private NepaliDayDecoration? Decorate(NepaliDate date)
        {
            if (DayDecorator == null) return null;
            try { return DayDecorator(date); }
            catch (Exception) { return null; }
        }

        private static string DayClass(DayCell c, NepaliDayDecoration? dec)
        {
            var cls = new List<string> { "np-day" };
            void Flag(bool on, string name) { if (on) cls.Add("np-" + name); }
            Flag(!c.InMonth, "other-month"); Flag(c.Hidden || c.Date == null, "hidden"); Flag(c.Today, "today"); Flag(c.Selected, "selected");
            Flag(c.InRange, "in-range"); Flag(c.RangeStart, "range-start"); Flag(c.RangeEnd, "range-end");
            Flag(c.Disabled, "disabled"); Flag(c.Weekend, "weekend"); Flag(c.Focused, "focused");
            if (c.AdLabel.Length > 0) cls.Add("np-has-ad");
            if (dec != null)
            {
                if (!string.IsNullOrEmpty(dec.Label)) cls.Add("np-has-label");
                cls.AddRange(CssTokens.Of(dec.CssClass));
            }
            return string.Join(" ", cls);
        }

        private Dictionary<string, object> DayAttributes(DayCell c, NepaliDayDecoration? dec, bool off)
        {
            var date = c.Date!.Value;
            var a = new Dictionary<string, object>
            {
                ["class"] = DayClass(c, dec),
                ["role"] = "gridcell",
                ["tabindex"] = c.Focused && !off ? "0" : "-1",
                ["aria-label"] = c.AccessibleName,
                ["aria-selected"] = c.Selected || (_options.RangeMode && c.InRange) ? "true" : "false",
                ["data-iso"] = date.ToString(),
            };
            if (c.Disabled) a["aria-disabled"] = "true";
            if (c.Today) a["aria-current"] = "date";
            if (dec != null)
            {
                if (!string.IsNullOrEmpty(dec.Tooltip)) a["title"] = dec.Tooltip!;
                if (!string.IsNullOrWhiteSpace(dec.Style)) a["style"] = dec.Style!;
            }
            return a;
        }

        private static readonly MarkupString IconPrev = new MarkupString(
            "<svg viewBox=\"0 0 24 24\" aria-hidden=\"true\" focusable=\"false\"><path d=\"M15 18l-6-6 6-6\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/></svg>");

        private static readonly MarkupString IconNext = new MarkupString(
            "<svg viewBox=\"0 0 24 24\" aria-hidden=\"true\" focusable=\"false\"><path d=\"M9 6l6 6-6 6\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/></svg>");

        // ------------------------------------------------------------ user actions (also called by the tests)

        /// <summary>Runs a user action on the state and raises the events for what it changed.</summary>
        private async Task RunAsync(Action action, bool moveFocus)
        {
            var oldValue = _state.Value;
            var oldStart = _state.RangeStart;
            var oldEnd = _state.RangeEnd;
            int oldYear = _state.Year, oldMonth = _state.Month;
            _committed = false;
            action();
            if (moveFocus) _focusPending = true;
            bool committed = _committed;
            _committed = false;
            StateHasChanged();
            if (!_options.RangeMode && _state.Value != oldValue) await ValueChanged.InvokeAsync(_state.Value);
            if (_options.RangeMode && (_state.RangeStart != oldStart || _state.RangeEnd != oldEnd))
            {
                if (_state.RangeStart != oldStart) await RangeStartChanged.InvokeAsync(_state.RangeStart);
                if (_state.RangeEnd != oldEnd) await RangeEndChanged.InvokeAsync(_state.RangeEnd);
                await RangeChanged.InvokeAsync(new NepaliDateRange(_state.RangeStart, _state.RangeEnd));
            }
            if (_state.Year != oldYear || _state.Month != oldMonth)
                await MonthChanged.InvokeAsync(new NepaliMonthChangedEventArgs(_state.Year, _state.Month));
            if (committed) await Committed.InvokeAsync();
        }

        internal Task ClickDayAsync(NepaliDate date)
        {
            if (Disabled || ReadOnly) return Task.CompletedTask;
            return RunAsync(() => _state.PickDay(date), false);
        }

        internal Task PreviousAsync() => Disabled ? Task.CompletedTask : RunAsync(() => { _state.Previous(); FocusSelection(); }, false);

        internal Task NextAsync() => Disabled ? Task.CompletedTask : RunAsync(() => { _state.Next(); FocusSelection(); }, false);

        /// <summary>
        /// Back on the month of the selected date (or range start), keyboard focus goes to it, as in the web picker.
        /// (CalendarState.ShowMonth puts focus on today or the 1st; re-applying the selection moves it.)
        /// </summary>
        private void FocusSelection()
        {
            if (_state.View != PickerView.Days) return;
            if (_options.RangeMode)
            {
                NepaliDate? s = _state.RangeStart, e = _state.RangeEnd;
                if (s == null || s.Value.Year != _state.Year || s.Value.Month != _state.Month || _state.Focus == s.Value) return;
                _state.SetRange(null, null, false);
                _state.SetRange(s, e, true);
            }
            else
            {
                var v = _state.Value;
                if (v == null || v.Value.Year != _state.Year || v.Value.Month != _state.Month || _state.Focus == v.Value) return;
                _state.SetValue(null, false);
                _state.SetValue(v, true);
            }
        }

        internal Task TitleAsync() => Disabled ? Task.CompletedTask : RunAsync(_state.TitleClicked, true);

        internal Task PickListItemAsync(int value)
        {
            if (Disabled) return Task.CompletedTask;
            return _state.View == PickerView.Months
                ? RunAsync(() => _state.PickMonth(value), true)
                : RunAsync(() => _state.PickYear(value), true);
        }

        internal Task TodayAsync()
        {
            if (Disabled) return Task.CompletedTask;
            if (ReadOnly)
            {
                return RunAsync(() =>
                {
                    var t = PickerCore.Clamp(_options.Today, _options);
                    if (_state.View != PickerView.Days) _state.Escape();
                    if (_state.View != PickerView.Days) _state.Escape();
                    _state.ShowMonth(t.Year, t.Month);
                }, false);
            }
            return RunAsync(_state.PickToday, false);
        }

        internal Task ClearAsync() => Disabled || ReadOnly ? Task.CompletedTask : RunAsync(_state.Clear, false);

        /// <summary>A key on a day (arrows, PageUp/PageDown, Home/End, Enter/Space).</summary>
        internal Task KeyAsync(string key, bool shift)
        {
            if (Disabled) return Task.CompletedTask;
            if (key == "Enter" || key == " " || key == "Spacebar")
            {
                if (ReadOnly || _state.View != PickerView.Days) return Task.CompletedTask;
                return RunAsync(() => _state.Activate(), true);
            }
            var k = ToKey(key);
            if (k == PickerKey.None) return Task.CompletedTask;
            return RunAsync(() => _state.Key(k, shift), true);
        }

        internal async Task EscapeAsync()
        {
            if (_state.Escape())
            {
                _focusPending = true;
                StateHasChanged();
                return;
            }
            await EscapePressed.InvokeAsync();
        }

        internal static PickerKey ToKey(string key)
        {
            switch (key)
            {
                case "ArrowLeft": case "Left": return PickerKey.Left;
                case "ArrowRight": case "Right": return PickerKey.Right;
                case "ArrowUp": case "Up": return PickerKey.Up;
                case "ArrowDown": case "Down": return PickerKey.Down;
                case "PageUp": return PickerKey.PageUp;
                case "PageDown": return PickerKey.PageDown;
                case "Home": return PickerKey.Home;
                case "End": return PickerKey.End;
                default: return PickerKey.None;
            }
        }

        private Task OnGridKeyDown(KeyboardEventArgs e) => KeyAsync(e.Key, e.ShiftKey);

        private Task OnListKeyDown(KeyboardEventArgs e)
        {
            if (Disabled) return Task.CompletedTask;
            var k = ToKey(e.Key);
            if (k == PickerKey.None) return Task.CompletedTask;
            return RunAsync(() => _state.Key(k, e.ShiftKey), true);
        }

        private Task OnCalendarKeyDown(KeyboardEventArgs e) => e.Key == "Escape" || e.Key == "Esc" ? EscapeAsync() : Task.CompletedTask;

        /// <summary>The view now shown (tests).</summary>
        internal PickerView View => _state.View;

        /// <summary>The day with keyboard focus (tests).</summary>
        internal NepaliDate FocusedDay => _state.Focus;
    }
}
