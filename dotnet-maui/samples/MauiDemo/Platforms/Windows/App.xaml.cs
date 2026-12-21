// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
namespace MauiDemo.WinUI;

public partial class App : MauiWinUIApplication
{
    public App()
    {
        this.InitializeComponent();
        // Render checks only (NP_DEMO_SHOT=<folder>): record unexpected UI exceptions.
        string? folder = Environment.GetEnvironmentVariable("NP_DEMO_SHOT");
        if (!string.IsNullOrEmpty(folder))
            UnhandledException += (s, e) =>
            {
                File.AppendAllText(Path.Combine(folder, "unhandled.txt"), e.Exception + "\n\n");
                e.Handled = true;
            };
    }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
