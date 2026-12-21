// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IoNepal.NepaliDate.Pickers;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace IoNepal.NepaliDate.Blazor
{
    /// <summary>
    /// A text field with a popup Bikram Sambat calendar. Inherits <see cref="InputBase{TValue}"/>, so it works with
    /// <c>@bind-Value</c> inside an <c>EditForm</c> (validation, <c>ValidationMessage</c>, <c>DisplayName</c>, field CSS classes).
    /// Typed dates (<c>yyyy-MM-dd</c>, <c>yyyy/MM/dd</c>, "1 Baisakh 2082", Devanagari digits) are accepted; invalid text
    /// becomes a validation message in the chosen language.
    /// </summary>
    public partial class NepaliDatePicker
    {
        private static int _nextId;

        private readonly string _id = "np-dp-" + Interlocked.Increment(ref _nextId).ToString(System.Globalization.CultureInfo.InvariantCulture);
        private readonly PickerOptions _options = new PickerOptions();
        private bool _open;
        private string? _errorText;
        private string? _badText;
        private bool _focusInputPending;
        private bool _placePending;
        private ValidationMessageStore? _store;
        private EditContext? _storeContext;
        private ElementReference _inputRef, _rootRef, _popupRef;
        private IJSObjectReference? _module;
        private bool _disposed;

        [Inject] private IServiceProvider Services { get; set; } = null!;

        /// <summary>The surrounding <c>EditForm</c>, if any (the inline error text is shown only without one).</summary>
        [CascadingParameter] private EditContext? FormContext { get; set; }

        // ------------------------------------------------------------ settings (PICKER-SPEC §3)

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

        /// <summary>Library format pattern of the field (default <c>d MMMM yyyy</c>), e.g. <c>yyyy-MM-dd</c>.</summary>
        [Parameter] public string DisplayFormat { get; set; } = PickerOptions.DefaultDisplayFormat;

        /// <summary>Placeholder of the field; default "Select date" in the chosen language.</summary>
        [Parameter] public string? Placeholder { get; set; }

        /// <summary>The field and the calendar cannot be used.</summary>
        [Parameter] public bool Disabled { get; set; }

        /// <summary>The value is shown but cannot be changed.</summary>
        [Parameter] public bool ReadOnly { get; set; }

        /// <summary>Colour preset: Light (default), Dark or Auto.</summary>
        [Parameter] public NepaliPickerTheme Theme { get; set; }

        /// <summary>Theme settings written as <c>--np-*</c> CSS variables.</summary>
        [Parameter] public NepaliPickerThemeOptions? CustomTheme { get; set; }

        /// <summary>A fixed "today" (tests, demos); default: today in Nepal.</summary>
        [Parameter] public NepaliDate? Today { get; set; }

        /// <summary>CSS classes of the outer element (field and popup). <c>class</c> itself goes to the input.</summary>
        [Parameter] public string? ContainerClass { get; set; }

        /// <summary>Inline CSS of the outer element, e.g. <c>--np-primary: #b00020</c> (themes field and popup).</summary>
        [Parameter] public string? ContainerStyle { get; set; }

        /// <summary>Show the typed-date error under the field when there is no EditForm (default true).</summary>
        [Parameter] public bool ShowErrorText { get; set; } = true;

        /// <summary>Raised when the popup opens.</summary>
        [Parameter] public EventCallback OnOpen { get; set; }

        /// <summary>Raised when the popup closes.</summary>
        [Parameter] public EventCallback OnClose { get; set; }

        /// <summary>Raised when the user shows another month in the popup.</summary>
        [Parameter] public EventCallback<NepaliMonthChangedEventArgs> MonthChanged { get; set; }

        /// <summary>The input element (e.g. for <c>FocusAsync</c>).</summary>
        public ElementReference Element => _inputRef;

        /// <summary>True while the popup is open.</summary>
        public bool IsOpen => _open;

        /// <summary>The message of the last typed text that was not a valid or choosable date, else <c>null</c>.</summary>
        public string? ErrorText => _errorText;

        // ------------------------------------------------------------ lifecycle

        /// <inheritdoc/>
        protected override void OnParametersSet()
        {
            base.OnParametersSet();
            _options.RangeMode = false;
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
                var module = await GetModuleAsync();
                if (module != null) await NepaliCalendar.Safe(() => module.InvokeVoidAsync("place", _rootRef, _popupRef).AsTask());
            }
        }

        private async Task<IJSObjectReference?> GetModuleAsync()
        {
            if (_module != null || _disposed) return _module;
            var js = Services.GetService(typeof(IJSRuntime)) as IJSRuntime;
            if (js == null) return null;
            try { _module = await js.InvokeAsync<IJSObjectReference>("import", "./_content/IoNepal.NepaliDate.Blazor/nepali-date-picker.js"); }
            catch (Exception e) when (NepaliCalendar.IsJsUnavailable(e)) { _module = null; }
            return _module;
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
            _store?.Clear();
            ((IDisposable)this).Dispose();
            GC.SuppressFinalize(this);
        }

        // ------------------------------------------------------------ InputBase

        /// <inheritdoc/>
        protected override string? FormatValueAsString(NepaliDate? value) => PickerCore.FormatDate(value, DisplayFormat, _options);

        /// <inheritdoc/>
        protected override bool TryParseValueFromString(string? value, out NepaliDate? result, [NotNullWhen(false)] out string? validationErrorMessage)
        {
            var r = PickerCore.CommitText(value, _options);
            if (r.Ok) { result = r.Value; validationErrorMessage = null; return true; }
            result = null;
            validationErrorMessage = PickerCore.ErrorText(r.Error, _options);
            return false;
        }

        private string DisplayText => _badText ?? FormatValueAsString(CurrentValue) ?? "";

        /// <summary>Typed text was committed (change event).</summary>
        internal Task SetTextAsync(string? text)
        {
            if (Disabled || ReadOnly) return Task.CompletedTask;
            if (TryParseValueFromString(text, out var value, out var error))
            {
                SetError(null, null);
                CurrentValue = value;
            }
            else
            {
                SetError(text, error);
            }
            StateHasChanged();
            return Task.CompletedTask;
        }

        private void SetError(string? badText, string? message)
        {
            bool had = _errorText != null;
            _badText = badText;
            _errorText = message;
            var ctx = EditContext;
            if (ctx == null) return;
            if (_store == null || !ReferenceEquals(_storeContext, ctx)) { _store = new ValidationMessageStore(ctx); _storeContext = ctx; }
            if (!had && message == null) return;
            _store.Clear(FieldIdentifier);
            if (message != null) _store.Add(FieldIdentifier, message);
            ctx.NotifyValidationStateChanged();
        }

        private Task OnCalendarValueAsync(NepaliDate? value)
        {
            SetError(null, null);
            CurrentValue = value;
            return Task.CompletedTask;
        }

        // ------------------------------------------------------------ popup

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
            if ((e.Key == "ArrowDown" && e.AltKey) || (e.Key == "ArrowDown" && !_open)) return OpenAsync();
            if (e.Key == "Escape" || e.Key == "Esc") return CloseAsync(true);
            return Task.CompletedTask;
        }

        // ------------------------------------------------------------ drawing helpers

        private string PopupId => _id + "-popup";

        private string RootClass
        {
            get
            {
                var cls = "np-root np-popup-mode" + NepaliCalendar.ThemeClass(Theme);
                if (Disabled) cls += " np-is-disabled";
                if (ReadOnly) cls += " np-is-readonly";
                if (_open) cls += " np-is-open";
                if (HasInvalidState) cls += " np-is-invalid";
                if (!string.IsNullOrWhiteSpace(ContainerClass)) cls += " " + ContainerClass!.Trim();
                return cls;
            }
        }

        private string? RootStyle => NepaliCalendar.CombineStyle(CustomTheme, ContainerStyle);

        private string InputClass => string.IsNullOrWhiteSpace(CssClass) ? "np-input" : "np-input " + CssClass;

        private string? InputName
        {
            get
            {
#if NET8_0_OR_GREATER
                return string.IsNullOrEmpty(NameAttributeValue) ? null : NameAttributeValue;
#else
                return null;
#endif
            }
        }

        private bool HasInvalidState => _errorText != null || (EditContext != null && EditContext.GetValidationMessages(FieldIdentifier).Any());

        private string? InputLabel => AccessibleLabel(AdditionalAttributes, DisplayName, _options.Strings.ChooseDate);

        internal static string? AccessibleLabel(IReadOnlyDictionary<string, object>? attributes, string? displayName, string fallback)
        {
            if (attributes != null)
            {
                if (attributes.TryGetValue("aria-label", out var l) && l is string t && t.Length > 0) return t;
                if (attributes.ContainsKey("aria-labelledby")) return null;
            }
            if (!string.IsNullOrEmpty(displayName)) return displayName;
            if (attributes != null && attributes.ContainsKey("id")) return null; // a <label for="id"> names it
            return fallback;
        }

        internal static readonly MarkupString IconCalendar = new MarkupString(
            "<svg viewBox=\"0 0 24 24\" aria-hidden=\"true\" focusable=\"false\">" +
            "<path d=\"M7 3v3M17 3v3\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>" +
            "<path d=\"M4 7.5A1.5 1.5 0 0 1 5.5 6h13A1.5 1.5 0 0 1 20 7.5v11a1.5 1.5 0 0 1-1.5 1.5h-13A1.5 1.5 0 0 1 4 18.5z\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>" +
            "<path d=\"M4 10h16\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>" +
            "<path d=\"M8 14h2M14 14h2M8 17h2\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/></svg>");
    }
}
