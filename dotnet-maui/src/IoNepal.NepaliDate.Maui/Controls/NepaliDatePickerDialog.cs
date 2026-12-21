// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
// The popup: a transparent modal page with a dimmed background and the calendar card in the middle
// (MAUI has no built-in popup; no third-party package is used). NepaliDatePickerDialog opens it from code.
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using iOSPlatform = Microsoft.Maui.Controls.PlatformConfiguration.iOS;
using iOSPage = Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.Page;
using iOSModalStyle = Microsoft.Maui.Controls.PlatformConfiguration.iOSSpecific.UIModalPresentationStyle;

namespace IoNepal.NepaliDate.Maui
{
    /// <summary>Opens the Nepali calendar as a modal popup and returns the user's choice.</summary>
    /// <example><code>
    /// NepaliDate? d = await NepaliDatePickerDialog.ShowAsync(this, new NepaliDatePickerOptions { Language = "en" });
    /// </code></example>
    public static class NepaliDatePickerDialog
    {
        /// <summary>Lets the user choose one date. Null if cancelled or cleared. Call on the UI thread.</summary>
        public static Task<NepaliDate?> ShowAsync(Page page, NepaliDatePickerOptions? options = null)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            return ShowAsync(page.Navigation, options);
        }

        /// <summary>Lets the user choose one date. Null if cancelled or cleared. Call on the UI thread.</summary>
        public static async Task<NepaliDate?> ShowAsync(INavigation navigation, NepaliDatePickerOptions? options = null)
        {
            if (navigation == null) throw new ArgumentNullException(nameof(navigation));
            var r = await ShowCoreAsync(navigation, cal =>
            {
                options?.ApplyTo(cal);
                cal.SelectionMode = NepaliSelectionMode.Single;
            });
            return r.IsCancelled ? null : r.Value;
        }

        /// <summary>Lets the user choose a range (OK confirms). Null if cancelled or cleared. Call on the UI thread.</summary>
        public static Task<(NepaliDate Start, NepaliDate End)?> ShowRangeAsync(Page page, NepaliDatePickerOptions? options = null)
        {
            if (page == null) throw new ArgumentNullException(nameof(page));
            return ShowRangeAsync(page.Navigation, options);
        }

        /// <summary>Lets the user choose a range (OK confirms). Null if cancelled or cleared. Call on the UI thread.</summary>
        public static async Task<(NepaliDate Start, NepaliDate End)?> ShowRangeAsync(INavigation navigation, NepaliDatePickerOptions? options = null)
        {
            if (navigation == null) throw new ArgumentNullException(nameof(navigation));
            var r = await ShowCoreAsync(navigation, cal =>
            {
                options?.ApplyTo(cal);
                cal.SelectionMode = NepaliSelectionMode.Range;
            });
            if (r.IsCancelled || r.RangeStart == null || r.RangeEnd == null) return null;
            return (r.RangeStart.Value, r.RangeEnd.Value);
        }

        /// <summary>
        /// Opens the popup with every option as given (single or range) and returns the full result, which tells
        /// "cancelled" apart from "cleared". Call on the UI thread.
        /// </summary>
        public static Task<NepaliDatePickerResult> ShowForResultAsync(INavigation navigation, NepaliDatePickerOptions options)
        {
            if (navigation == null) throw new ArgumentNullException(nameof(navigation));
            if (options == null) throw new ArgumentNullException(nameof(options));
            return ShowCoreAsync(navigation, options.ApplyTo);
        }

        internal static async Task<NepaliDatePickerResult> ShowCoreAsync(INavigation navigation, Action<NepaliCalendarView> configure)
        {
            var page = new NepaliDatePickerPage(navigation, configure);
            await navigation.PushModalAsync(page, false);
            return await page.Result;
        }
    }

    /// <summary>The transparent modal page that holds the popup calendar.</summary>
    internal sealed class NepaliDatePickerPage : ContentPage
    {
        private readonly TaskCompletionSource<NepaliDatePickerResult> _done =
            new TaskCompletionSource<NepaliDatePickerResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly INavigation _navigation;
        private readonly DialogSession _session;
        private bool _closing;

        public NepaliDatePickerPage(INavigation navigation, Action<NepaliCalendarView> configure)
        {
            _navigation = navigation;
            BackgroundColor = new Color(0f, 0f, 0f, 0.45f);
            Padding = new Thickness(12);
            iOSPage.SetModalPresentationStyle(On<iOSPlatform>(), iOSModalStyle.OverFullScreen);

            Calendar = new NepaliCalendarView();
            configure(Calendar);
            Calendar.DialogMode = true;
            Calendar.ShowSelectedOrToday();
            Calendar.HorizontalOptions = LayoutOptions.Center;
            Calendar.VerticalOptions = LayoutOptions.Center;
            Calendar.SetCardShadow();
            // taps on the card's padding must not reach the dimmed background
            Calendar.GestureRecognizers.Add(new TapGestureRecognizer());

            _session = new DialogSession(Calendar.State, Calendar.SelectionMode == NepaliSelectionMode.Range);
            _session.Completed += OnCompleted;
            Calendar.CancelRequested += (s, e) => _session.Cancel();
            Calendar.OkRequested += (s, e) => _session.Ok();

            var dim = new Grid();
            var outside = new TapGestureRecognizer();
            outside.Tapped += (s, e) => _session.Cancel();
            dim.GestureRecognizers.Add(outside);
            dim.Add(new ScrollView { Content = Calendar, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center });
            Content = dim;
        }

        public NepaliCalendarView Calendar { get; }

        public Task<NepaliDatePickerResult> Result => _done.Task;

        protected override bool OnBackButtonPressed()
        {
            if (!Calendar.HandleBack()) _session.Cancel();
            return true;
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            // closed by the system or the app (not by us): report "cancelled"
            if (!_closing) _done.TrySetResult(_session.Result ?? NepaliDatePickerResult.Cancelled);
        }

        private async void OnCompleted(NepaliDatePickerResult result)
        {
            if (_closing) return;
            _closing = true;
            try
            {
                var stack = _navigation.ModalStack;
                if (stack.Count > 0 && ReferenceEquals(stack[stack.Count - 1], this)) await _navigation.PopModalAsync(false);
            }
            catch (Exception ex) { Debug.WriteLine("NepaliDatePickerPage: " + ex); }
            _done.TrySetResult(result);
        }
    }
}
