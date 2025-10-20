using NuhijaAmarIM23A.Pages;
using System.Security.Cryptography.X509Certificates;

namespace NuhijaAmarIM23A;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(nameof(HistoryPage), typeof(HistoryPage));
    }

    // ToolbarItem Clicked="OnThemeClicked"
    private async void OnThemeClicked(object sender, EventArgs e)
    {
        // Null-sicher: Application.Current kann null sein
        if (Application.Current is not App app)
        {
            await DisplayAlert("Theme", "Application.Current ist null.", "OK");
            return;
        }

        var next = app.UserAppTheme switch
        {
            AppTheme.Light => "Dark",
            AppTheme.Dark => "System",
            _ => "Light"
        };


        app.SetTheme(next);                 // speichert + setzt Theme
        await DisplayAlert("Theme", $"Theme auf {next} gesetzt.", "OK");

    }
}