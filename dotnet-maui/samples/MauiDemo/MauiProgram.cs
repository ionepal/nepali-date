// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
using IoNepal.NepaliDate.Maui;

namespace MauiDemo;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseNepaliDatePicker();
        return builder.Build();
    }
}
