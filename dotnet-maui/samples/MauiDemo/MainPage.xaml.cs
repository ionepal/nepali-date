// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using IoNepal.NepaliDate;
using IoNepal.NepaliDate.Maui;
using Microsoft.Maui.Media;

namespace MauiDemo;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
        BindingContext = new MainViewModel();
        Inline.MonthChanged += (s, e) => System.Diagnostics.Debug.WriteLine($"Month shown: {e.Year}-{e.Month}");
        BirthPicker.Closed += (s, e) => System.Diagnostics.Debug.WriteLine("Popup closed");
    }

    private async void OnDialogClicked(object? sender, EventArgs e)
    {
        NepaliDate? d = await NepaliDatePickerDialog.ShowAsync(this, new NepaliDatePickerOptions
        {
            Language = "en",
            ShowAdDates = true,
            ShowClearButton = true,
            MaximumDate = NepaliDate.Today(),
        });
        DialogResult.Text = d?.Format("EEEE, d MMMM yyyy", "en") ?? "Cancelled or cleared";
    }

    private async void OnRangeDialogClicked(object? sender, EventArgs e)
    {
        var r = await NepaliDatePickerDialog.ShowRangeAsync(this, new NepaliDatePickerOptions { Language = "ne", Theme = NepaliPickerTheme.Dark });
        DialogResult.Text = r is { } range ? $"{range.Start.Format("d MMMM yyyy", "ne")} – {range.End.Format("d MMMM yyyy", "ne")}" : "Cancelled";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // Render checks only: NP_DEMO_SHOT=<folder> saves PNGs of the page and of both popups.
        string? folder = Environment.GetEnvironmentVariable("NP_DEMO_SHOT");
        if (string.IsNullOrEmpty(folder)) return;
        Environment.SetEnvironmentVariable("NP_DEMO_SHOT", null);
        try
        {
            await Task.Delay(1500);
            await Save(Content, Path.Combine(folder, "main.png"));
            var page = (ScrollView)Content;
            await page.ScrollToAsync(0, 900, false);
            await Task.Delay(500);
            await Save(Content, Path.Combine(folder, "main-lower.png"));
            OnDialogClicked(null, EventArgs.Empty);
            await Task.Delay(1500);
            await Save(Navigation.ModalStack[^1], Path.Combine(folder, "dialog.png"));
            await Navigation.PopModalAsync(false);
            OnRangeDialogClicked(null, EventArgs.Empty);
            await Task.Delay(1500);
            await Save(Navigation.ModalStack[^1], Path.Combine(folder, "dialog-range.png"));
            await Navigation.PopModalAsync(false);
            Inline.ShowMonthChooser();
            await Task.Delay(800);
            await Save(Inline, Path.Combine(folder, "months.png"));
            Inline.ShowYearChooser();
            await Task.Delay(800);
            await Save(Inline, Path.Combine(folder, "years.png"));
            await page.ScrollToAsync(0, 0, false);
            await Task.Delay(500);
            await Save(TypedPicker, Path.Combine(folder, "typed.png"));
        }
        catch (Exception ex)
        {
            var stack = (Layout)((ScrollView)Content).Content;
            string sizes = $"page {Width}x{Height}, scroll {Content.Width}x{Content.Height}\n";
            foreach (var child in stack.Children)
                if (child is VisualElement v) sizes += $"{v.GetType().Name} {v.Width}x{v.Height}\n";
            File.WriteAllText(Path.Combine(folder, "error.txt"), sizes + ex);
        }
    }

    private static async Task Save(VisualElement view, string file)
    {
        IScreenshotResult? shot = null;
        for (int attempt = 0; shot == null; attempt++)
        {
            try { shot = await view.CaptureAsync(); }
            catch (ArgumentException) when (attempt < 10) { }   // not laid out yet
            if (shot == null) await Task.Delay(1000);
            if (attempt >= 10) { File.WriteAllText(file + ".null.txt", "no capture"); return; }
        }
        using var src = await shot.OpenReadAsync(ScreenshotFormat.Png);
        using var dst = File.Create(file);
        await src.CopyToAsync(dst);
    }
}
