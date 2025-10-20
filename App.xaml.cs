using System.Globalization;
using NuhijaAmarIM23A.Services;
using Microsoft.Maui.Storage; // für Preferences

namespace NuhijaAmarIM23A;

public partial class App : Application
{
    // Globale DB-Instanz
    public static SmartCalcDatabase Database { get; } = new();

    const string ThemePreferenceKey = "PreferredTheme"; // "Light" | "Dark" | "System"

    public App()
    {
        InitializeComponent();

        // SQLite einmal initialisieren + DB/Tabelle anlegen
        SQLitePCL.Batteries.Init();
        _ = Database.InitializeAsync();   // fire-and-forget ist hier ok

        // Kultur (Dezimalpunkt)
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

        // Theme laden
        var pref = Preferences.Get(ThemePreferenceKey, "System");
        UserAppTheme = pref switch
        {
            "Light" => AppTheme.Light,
            "Dark" => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };
    }

    protected override Window CreateWindow(IActivationState? activationState)
        => new(new AppShell()) { Title = "SmartCalc" };

    public void SetTheme(string mode) // "Light" | "Dark" | "System"
    {
        Preferences.Set(ThemePreferenceKey, mode);
        UserAppTheme = mode switch
        {
            "Light" => AppTheme.Light,
            "Dark" => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };
    }
}
