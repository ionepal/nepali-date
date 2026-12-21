// ionepal Nepali Date — free to use; modified copies may not be published (see LICENSE).
namespace MauiDemo;

public class App : Application
{
    protected override Window CreateWindow(IActivationState? activationState) =>
        new Window(new NavigationPage(new MainPage())) { Title = "Nepali date picker demo", Width = 760, Height = 1000 };
}
