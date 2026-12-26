using Microsoft.UI.Xaml;

namespace Codenames.WinUI;

public partial class App : MauiWinUIApplication
{
    public App()
    {
        this.InitializeComponent();
        this.UnhandledException += OnUnhandledException;
    }

    private static void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        System.Diagnostics.Debug.WriteLine($"Перехвачено исключение UI: {e.Message}");
        e.Handled = true;
    }

    protected override MauiApp CreateMauiApp() => Codenames.MauiProgram.CreateMauiApp();
}