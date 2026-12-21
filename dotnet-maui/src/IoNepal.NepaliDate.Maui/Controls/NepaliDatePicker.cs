// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// The date field: shows the value with DisplayFormat (or the placeholder); a tap opens the calendar in a modal
// popup. With AllowTyping it is an Entry that also accepts typed dates (2082-01-15, 2082/1/15, १५ बैशाख २०८२).
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using MauiCornerRadius = Microsoft.Maui.CornerRadius;
using Shapes = Microsoft.Maui.Controls.Shapes;

namespace IoNepal.NepaliDate.Maui
{
    /// <summary>A Bikram Sambat date field that opens a calendar popup (single date or range).</summary>
    public class NepaliDatePicker : NepaliPickerBase
    {
        /// <summary>Library format pattern of the shown value. Default "d MMMM yyyy".</summary>
        public static readonly BindableProperty DisplayFormatProperty = BindableProperty.Create(nameof(DisplayFormat), typeof(string), typeof(NepaliDatePicker),
            Pickers.PickerOptions.DefaultDisplayFormat, propertyChanged: (b, o, n) => ((NepaliDatePicker)b).FieldSettingsChanged());
        /// <summary>Text shown when there is no value; null = "Select date" in the chosen language.</summary>
        public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(nameof(Placeholder), typeof(string), typeof(NepaliDatePicker),
            null, propertyChanged: (b, o, n) => ((NepaliDatePicker)b).FieldSettingsChanged());
        /// <summary>The field is an Entry that also accepts typed dates. Default false.</summary>
        public static readonly BindableProperty AllowTypingProperty = BindableProperty.Create(nameof(AllowTyping), typeof(bool), typeof(NepaliDatePicker),
            false, propertyChanged: (b, o, n) => ((NepaliDatePicker)b).FieldSettingsChanged());
        /// <summary>The value is shown but cannot be changed. Default false.</summary>
        public static readonly BindableProperty IsReadOnlyProperty = BindableProperty.Create(nameof(IsReadOnly), typeof(bool), typeof(NepaliDatePicker),
            false, propertyChanged: (b, o, n) => ((NepaliDatePicker)b).FieldSettingsChanged());

        private readonly Border _box;
        private readonly Label _text;
        private readonly Entry _entry;
        private readonly Grid _icon;
        private readonly Border _iconFrame;
        private readonly BoxView _iconBar;
        private readonly Label _error;
        private ResolvedTheme _theme;
        private bool _hasError;

        /// <summary>The popup calendar opened.</summary>
        public event EventHandler? Opened;
        /// <summary>The popup calendar closed (after the value was updated).</summary>
        public event EventHandler? Closed;

        /// <summary>Creates the field.</summary>
        public NepaliDatePicker()
        {
            _theme = ResolveTheme();
            _text = new Label
            {
                VerticalTextAlignment = TextAlignment.Center,
                VerticalOptions = LayoutOptions.Center,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1,
                Margin = new Thickness(12, 0, 4, 0),
                InputTransparent = true,
            };
            AutomationProperties.SetIsInAccessibleTree(_text, false);
            _entry = new BorderlessEntry
            {
                VerticalOptions = LayoutOptions.Center,
                BackgroundColor = Colors.Transparent,
                ReturnType = ReturnType.Done,
                Margin = new Thickness(8, 0, 0, 0),
                IsVisible = false,
            };
            _entry.Completed += (s, e) => CommitTyped();
            _entry.Unfocused += (s, e) => CommitTyped();

            // a small calendar glyph drawn with views (no fonts or images are bundled)
            _iconFrame = new Border { WidthRequest = 18, HeightRequest = 16, StrokeThickness = 1.6, Padding = new Thickness(0), InputTransparent = true };
            _iconFrame.StrokeShape = new Shapes.RoundRectangle { CornerRadius = new MauiCornerRadius(3) };
            _iconBar = new BoxView { WidthRequest = 18, HeightRequest = 5, VerticalOptions = LayoutOptions.Start, InputTransparent = true };
            _iconBar.CornerRadius = new MauiCornerRadius(3, 3, 0, 0);
            var glyph = new Grid { WidthRequest = 18, HeightRequest = 16, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, InputTransparent = true };
            glyph.Add(_iconFrame);
            glyph.Add(_iconBar);
            _icon = new Grid { WidthRequest = 44, MinimumHeightRequest = 44 };
            _icon.Add(glyph);
            AutomationProperties.SetIsInAccessibleTree(_icon, true);
            var iconTap = new TapGestureRecognizer();
            iconTap.Tapped += (s, e) => OpenFromUi();
            _icon.GestureRecognizers.Add(iconTap);

            var row = new Grid { MinimumHeightRequest = 44 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.Add(_text, 0, 0);
            row.Add(_entry, 0, 0);
            row.Add(_icon, 1, 0);
            _box = new Border { Content = row, StrokeThickness = 1, Padding = new Thickness(0) };
            var boxTap = new TapGestureRecognizer();
            boxTap.Tapped += (s, e) => { if (!AllowTyping) OpenFromUi(); };
            _box.GestureRecognizers.Add(boxTap);

            _error = new Label { IsVisible = false, Margin = new Thickness(4, 2, 0, 0) };
            var stack = new VerticalStackLayout { Spacing = 0 };
            stack.Add(_box);
            stack.Add(_error);
            Content = stack;
            FieldSettingsChanged();
        }

        /// <summary>Library format pattern of the shown value.</summary>
        public string DisplayFormat { get => (string)GetValue(DisplayFormatProperty); set => SetValue(DisplayFormatProperty, value); }
        /// <summary>Text shown when there is no value; null = language-specific.</summary>
        public string? Placeholder { get => (string?)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }
        /// <summary>The field also accepts typed dates.</summary>
        public bool AllowTyping { get => (bool)GetValue(AllowTypingProperty); set => SetValue(AllowTypingProperty, value); }
        /// <summary>The value cannot be changed.</summary>
        public bool IsReadOnly { get => (bool)GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }
        /// <summary>True while the popup calendar is open.</summary>
        public bool IsOpen { get; private set; }
        /// <summary>The message of the last rejected typed text ("" if none), in the chosen language.</summary>
        public string ErrorText => _hasError ? _error.Text ?? "" : "";

        /// <summary>Opens the popup calendar and waits until it closes. Does nothing if disabled, read-only or already open.</summary>
        public async Task OpenAsync()
        {
            if (IsOpen || !IsEnabled || IsReadOnly) return;
            var nav = FindNavigation();
            if (nav == null) return;
            IsOpen = true;
            Opened?.Invoke(this, EventArgs.Empty);
            try
            {
                var result = await NepaliDatePickerDialog.ShowCoreAsync(nav, cal =>
                {
                    CopySettingsTo(cal);
                    cal.SelectedDate = SelectedDate;
                    cal.RangeStart = RangeStart;
                    cal.RangeEnd = RangeEnd;
                });
                if (!result.IsCancelled)
                {
                    SetError(null);
                    if (Options.RangeMode) SetRangeValues(result.RangeStart, result.RangeEnd);
                    else SelectedDate = result.Value;
                    UpdateText();
                }
            }
            finally
            {
                IsOpen = false;
                Closed?.Invoke(this, EventArgs.Empty);
            }
        }

        private async void OpenFromUi()
        {
            try { await OpenAsync(); }
            catch (Exception ex) { Debug.WriteLine("NepaliDatePicker: " + ex); }
        }

        private INavigation? FindNavigation()
        {
            Element? e = this;
            while (e != null && e is not Page) e = e.Parent;
            if (e is Page page) return page.Navigation;
            var window = Window;
            if (window == null)
            {
                var app = Application.Current;
                if (app != null && app.Windows.Count > 0) window = app.Windows[0];
            }
            return window?.Page?.Navigation;
        }

        // ---------------------------------------------------------------- base hooks

        internal override void OnSettingsChanged() => FieldSettingsChanged();
        internal override void OnThemeChanged() => ApplyTheme();
        internal override void OnValuePropertyChanged() => UpdateText();
        internal override void OnRangePropertyChanged() { UpdateText(); RaiseRangeChanged(); }
        internal override void OnRangeValuesApplied() => UpdateText();

        private void FieldSettingsChanged()
        {
            Options.DisplayFormat = string.IsNullOrEmpty(DisplayFormat) ? Pickers.PickerOptions.DefaultDisplayFormat : DisplayFormat;
            Options.Placeholder = Placeholder;
            bool typing = AllowTyping;
            _entry.IsVisible = typing;
            _text.IsVisible = !typing;
            _entry.IsReadOnly = IsReadOnly;
            ApplyTheme();
        }

        private string DisplayText() => FieldLogic.DisplayText(Options, SelectedDate, RangeStart, RangeEnd);

        private void UpdateText()
        {
            var t = _theme;
            string shown = DisplayText();
            bool empty = shown.Length == 0;
            _text.Text = empty ? FieldLogic.Placeholder(Options) : shown;
            _text.TextColor = empty ? t.Muted : t.Text;
            if (!_entry.IsFocused || !AllowTyping) _entry.Text = shown;
            _entry.Placeholder = FieldLogic.Placeholder(Options);
            string name = FieldLogic.AccessibleName(Options, shown);
            SemanticProperties.SetDescription(_box, name);
            SemanticProperties.SetHint(_box, Options.Strings.OpenCalendar);
            SemanticProperties.SetDescription(_entry, name);
            SemanticProperties.SetDescription(_icon, Options.Strings.OpenCalendar);
            AutomationProperties.SetIsInAccessibleTree(_box, !AllowTyping);
            if (_hasError) SetError(null);
        }

        private void CommitTyped()
        {
            if (!AllowTyping || IsReadOnly) return;
            var r = FieldLogic.Commit(_entry.Text, Options, DisplayText());
            if (r.Unchanged) { SetError(null); return; }
            if (!r.Ok) { SetError(r.ErrorText); return; }
            if (Options.RangeMode) SetRangeValues(r.Result.Start, r.Result.End);
            else SelectedDate = r.Result.Value;
            _entry.Text = DisplayText();
            SetError(null);
        }

        private void SetError(string? text)
        {
            _hasError = !string.IsNullOrEmpty(text);
            _error.Text = text ?? "";
            _error.IsVisible = _hasError;
            _box.Stroke = _hasError ? ViewKit.BrushOf(_theme.Weekend) : _theme.BorderBrush;
            if (_hasError) SemanticProperties.SetDescription(_error, text);
        }

        private void ApplyTheme()
        {
            var t = _theme = ResolveTheme();
            _box.Background = t.SurfaceBrush;
            _box.Stroke = _hasError ? ViewKit.BrushOf(t.Weekend) : t.BorderBrush;
            _box.StrokeShape = new Shapes.RoundRectangle { CornerRadius = new MauiCornerRadius(t.CornerRadius * 0.67) };
            _box.Opacity = IsEnabled ? 1 : 0.55;
            ViewKit.Font(_text, t, t.FontSize);
            _entry.FontFamily = t.FontFamily;
            _entry.FontSize = t.FontSize;
            _entry.TextColor = t.Text;
            _entry.PlaceholderColor = t.Muted;
            _iconFrame.Stroke = t.PrimaryBrush;
            _iconBar.Color = t.Primary;
            ViewKit.Font(_error, t, t.FontSize * 0.85);
            _error.TextColor = t.Weekend;
            UpdateText();
        }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(string? propertyName = null)
        {
            base.OnPropertyChanged(propertyName);
            if (propertyName == IsEnabledProperty.PropertyName && _box != null) _box.Opacity = IsEnabled ? 1 : 0.55;
        }
    }
}
