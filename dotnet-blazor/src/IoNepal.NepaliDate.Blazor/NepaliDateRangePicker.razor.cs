// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using System.Collections.Generic;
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
    /// A text field with a popup calendar for a Bikram Sambat date range. Use <c>@bind-RangeStart</c> and
    /// <c>@bind-RangeEnd</c>. The first click sets the start, the second the end (swapped if before the start).
    /// Typed ranges such as <c>2082-01-01 – 2082-01-15</c> or <c>2082-01-01/2082-01-15</c> are accepted.
    /// </summary>
    public partial class NepaliDateRangePicker
    {
        private static int _nextId;

        private readonly string _id = "np-rp-" + Interlocked.Increment(ref _nextId).ToString(System.Globalization.CultureInfo.InvariantCulture);
        private readonly PickerOptions _options = new PickerOptions { RangeMode = true };
        private NepaliDate? _start, _end, _lastStart, _lastEnd;
        private bool _hasParams;
        private bool _open;
        private string? _errorText, _badText;
        private bool _focusInputPending, _placePending;
        private ElementReference _inputRef, _rootRef, _popupRef;
        private IJSObjectReference? _module;
        private bool _disposed;

        [Inject] private IServiceProvider Services { get; set; } = null!;

        /// <summary>First day of the range. Use <c>@bind-RangeStart</c>.</summary>
        [Parameter] public NepaliDate? RangeStart { get; set; }

        /// <summary>Raised when the start changes.</summary>
        [Parameter] public EventCallback<NepaliDate?> RangeStartChanged { get; set; }

        /// <summary>Last day of the range. Use <c>@bind-RangeEnd</c>.</summary>
        [Parameter] public NepaliDate? RangeEnd { get; set; }

        /// <summary>Raised when the end changes.</summary>
        [Parameter] public EventCallback<NepaliDate?> RangeEndChanged { get; set; }

        /// <summary>Raised when the range changes (by the calendar or typed text).</summary>
        [Parameter] public EventCallback<NepaliDateRange> RangeChanged { get; set; }

        /// <summary><c>"ne"</c> (default), <c>"en"</c> or <c>"hi"</c>.</summary>
        [Parameter] public string Language { get; set; } = "ne";

        /// <summary>Devanagari digits; <c>null</c> (default) = yes for ne/hi, no for en.</summary>
        [Parameter] public bool? DevanagariDigits { get; set; }

        /// <summary>First column of the week, 0 = Sunday (default) … 6 = Saturday.</summary>
        [Parameter] public int FirstDayOfWeek { get; set; }

        /// <summary>Weekdays coloured as holidays; default Saturday.</summary>
        [Parameter] public IReadOnlyList<int>? WeekendDays { get; set; }

        /// <summary>Earliest day that can be chosen or typed.</summary>
        [Parameter] public NepaliDate? MinDate { get; set; }

        /// <summary>Latest day that can be chosen or typed.</summary>
        [Parameter] public NepaliDate? MaxDate { get; set; }

        /// <summary>Days for which this returns true cannot be chosen or typed.</summary>
        [Parameter] public Func<NepaliDate, bool>? IsDateDisabled { get; set; }

        /// <summary>Holiday/event decoration of a day.</summary>
        [Parameter] public Func<NepaliDate, NepaliDayDecoration?>? DayDecorator { get; set; }

        /// <summary>AD day numbers in the cells and AD months in the title.</summary>
        [Parameter] public bool ShowAdDates { get; set; }

        /// <summary>Show the days of the neighbouring months (default true).</summary>
        [Parameter] public bool ShowOtherMonths { get; set; } = true;

        /// <summary>Today button (default true).</summary>
        [Parameter] public bool ShowTodayButton { get; set; } = true;

        /// <summary>Clear button (default false).</summary>
        [Parameter] public bool ShowClearButton { get; set; }

        /// <summary>Library format pattern of each end in the field (default <c>d MMMM yyyy</c>).</summary>
        [Parameter] public string DisplayFormat { get; set; } = PickerOptions.DefaultDisplayFormat;

        /// <summary>Placeholder; default "Select date range" in the chosen language.</summary>
        [Parameter] public string? Placeholder { get; set; }

        /// <summary>The field and the calendar cannot be used.</summary>
        [Parameter] public bool Disabled { get; set; }

        /// <summary>The range is shown but cannot be changed.</summary>
        [Parameter] public bool ReadOnly { get; set; }

        /// <summary>Colour preset: Light (default), Dark or Auto.</summary>
        [Parameter] public NepaliPickerTheme Theme { get; set; }

        /// <summary>Theme settings written as <c>--np-*</c> CSS variables.</summary>
        [Parameter] public NepaliPickerThemeOptions? CustomTheme { get; set; }

        /// <summary>A fixed "today" (tests, demos); default: today in Nepal.</summary>
        [Parameter] public NepaliDate? Today { get; set; }

        /// <summary>Extra CSS classes of the outer element.</summary>
        [Parameter] public string? Class { get; set; }

        /// <summary>Inline CSS of the outer element (e.g. <c>--np-primary: #b00020</c>).</summary>
        [Parameter] public string? Style { get; set; }

        /// <summary>Show the typed-range error under the field (default true).</summary>
        [Parameter] public bool ShowErrorText { get; set; } = true;

        /// <summary>Other attributes, put on the input element (id, name, aria-label, …).</summary>
        [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

        /// <summary>Raised when the popup opens.</summary>
        [Parameter] public EventCallback OnOpen { get; set; }

        /// <summary>Raised when the popup closes.</summary>
        [Parameter] public EventCallback OnClose { get; set; }

        /// <summary>Raised when the user shows another month in the popup.</summary>
        [Parameter] public EventCallback<NepaliMonthChangedEventArgs> MonthChanged { get; set; }

        /// <summary>The input element.</summary>
        public ElementReference Element => _inputRef;

        /// <summary>True while the popup is open.</summary>
        public bool IsOpen => _open;

        /// <summary>The message of the last typed text that was not a valid range, else <c>null</c>.</summary>
        public string? ErrorText => _errorText;

        /// <inheritdoc/>
        protected override void OnParametersSet()
        {
            _options.Language = Language;
            _options.DevanagariDigits = DevanagariDigits;
            _options.FirstDayOfWeek = FirstDayOfWeek;
            _options.WeekendDays = WeekendDays == null ? new[] { 6 } : WeekendDays.ToArray();
            _options.MinDate = MinDate;
            _options.MaxDate = MaxDate;
            _options.IsDateDisabled = IsDateDisabled;
            _options.ShowAdDates = ShowAdDates;
            _options.ShowOtherMonths = ShowOtherMonths;
            _options.ShowTodayButton = ShowTodayButton;
            _options.ShowClearButton = ShowClearButton;
            _options.DisplayFormat = string.IsNullOrEmpty(DisplayFormat) ? PickerOptions.DefaultDisplayFormat : DisplayFormat;
            _options.Placeholder = Placeholder;
            _options.TodayOverride = Today;
            if (!_hasParams || RangeStart != _lastStart || RangeEnd != _lastEnd)
            {
                _hasParams = true;
                _lastStart = RangeStart; _lastEnd = RangeEnd;
                NepaliDate? s = RangeStart, e = RangeEnd;
                PickerCore.OrderRange(ref s, ref e);
                _start = s; _end = e;
                _badText = null; _errorText = null;
            }
            if ((Disabled || ReadOnly) && _open) _open = false;
        }

        /// <inheritdoc/>
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (_focusInputPending)
            {
                _focusInputPending = false;
                if (_inputRef.Id != null) await NepaliCalendar.Safe(() => _inputRef.FocusAsync().AsTask());
            }
            if (_placePending && _open)
            {
                _placePending = false;
                if (_module == null && !_disposed && Services.GetService(typeof(IJSRuntime)) is IJSRuntime js)
                {
                    try { _module = await js.InvokeAsync<IJSObjectReference>("import", "./_content/IoNepal.NepaliDate.Blazor/nepali-date-picker.js"); }
                    catch (Exception e) when (NepaliCalendar.IsJsUnavailable(e)) { _module = null; }
                }
                var module = _module;
                if (module != null) await NepaliCalendar.Safe(() => module.InvokeVoidAsync("place", _rootRef, _popupRef).AsTask());
            }
        }

        /// <inheritdoc/>
        public async ValueTask DisposeAsync()
        {
            _disposed = true;
            if (_module != null)
            {
                try { await _module.DisposeAsync(); }
                catch (Exception e) when (NepaliCalendar.IsJsUnavailable(e)) { }
                _module = null;
            }
            GC.SuppressFinalize(this);
        }

        private string DisplayText => _badText ?? PickerCore.FormatRange(_start, _end, _options);

        private async Task SetRangeAsync(NepaliDate? start, NepaliDate? end)
        {
            var oldStart = _start; var oldEnd = _end;
            _start = start; _end = end;
            _lastStart = start; _lastEnd = end;
            if (start != oldStart) await RangeStartChanged.InvokeAsync(start);
            if (end != oldEnd) await RangeEndChanged.InvokeAsync(end);
            if (start != oldStart || end != oldEnd) await RangeChanged.InvokeAsync(new NepaliDateRange(start, end));
        }

        /// <summary>Typed text was committed (change event).</summary>
        internal async Task SetTextAsync(string? text)
        {
            if (Disabled || ReadOnly) return;
            var r = PickerCore.CommitText(text, _options);
            if (!r.Ok)
            {
                _badText = text;
                _errorText = PickerCore.ErrorText(r.Error, _options);
                StateHasChanged();
                return;
            }
            _badText = null; _errorText = null;
            StateHasChanged();
            await SetRangeAsync(r.Start, r.End);
        }

        private Task OnCalendarRangeAsync(NepaliDateRange range)
        {
            _badText = null; _errorText = null;
            return SetRangeAsync(range.Start, range.End);
        }

        /// <summary>Opens the popup calendar.</summary>
        public async Task OpenAsync()
        {
            if (_open || Disabled || ReadOnly) return;
            _open = true;
            _placePending = true;
            StateHasChanged();
            await OnOpen.InvokeAsync();
        }

        /// <summary>Closes the popup calendar.</summary>
        public Task CloseAsync() => CloseAsync(false);

        internal async Task CloseAsync(bool focusInput)
        {
            if (!_open) return;
            _open = false;
            if (focusInput) _focusInputPending = true;
            StateHasChanged();
            await OnClose.InvokeAsync();
        }

        private Task ToggleAsync() => _open ? CloseAsync(true) : OpenAsync();

        private Task OnInputKeyDown(KeyboardEventArgs e)
        {
            if (e.Key == "ArrowDown" && !_open) return OpenAsync();
            if (e.Key == "Escape" || e.Key == "Esc") return CloseAsync(true);
            return Task.CompletedTask;
        }

        private string PopupId => _id + "-popup";

        private string RootClass
        {
            get
            {
                var cls = "np-root np-popup-mode np-range-mode" + NepaliCalendar.ThemeClass(Theme);
                if (Disabled) cls += " np-is-disabled";
                if (ReadOnly) cls += " np-is-readonly";
                if (_open) cls += " np-is-open";
                if (_errorText != null) cls += " np-is-invalid";
                if (!string.IsNullOrWhiteSpace(Class)) cls += " " + Class!.Trim();
                return cls;
            }
        }

        private string? RootStyle => NepaliCalendar.CombineStyle(CustomTheme, Style);

        private string? InputLabel => NepaliDatePicker.AccessibleLabel(AdditionalAttributes, null, _options.Strings.ChooseRange);
    }
}
