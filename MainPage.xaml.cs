using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices.Sensors;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Devices;
using System.Threading;
using System.Threading.Tasks;
using NuhijaAmarIM23A.Pages;

namespace NuhijaAmarIM23A
{
    public partial class MainPage : ContentPage
    {
        double _accumulator = 0.0;
        string? _pendingOp = null;
        bool _startNewEntry = true;

        readonly CultureInfo _culture = CultureInfo.InvariantCulture;

        public MainPage()
        {
            InitializeComponent();
            Display.Text = "0";
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            try
            {
                var count = await App.Database.CountAsync();
                Debug.WriteLine($"[SmartCalc] DB={App.Database.DbPath} rows={count}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[SmartCalc] DB error: {ex}");
            }
        }

        void NumberClicked(object sender, EventArgs e)
        {
            if (sender is not Button btn) return;
            var digit = btn.Text;

            if (_startNewEntry || Display.Text == "0")
            {
                Display.Text = digit;
                _startNewEntry = false;
            }
            else
            {
                Display.Text += digit;
            }
        }

        void DotClicked(object sender, EventArgs e)
        {
            if (_startNewEntry)
            {
                Display.Text = "0.";
                _startNewEntry = false;
                return;
            }

            if (!Display.Text.Contains("."))
                Display.Text += ".";
        }

        void OperatorClicked(object sender, EventArgs e)
        {
            if (sender is not Button btn) return;
            var op = NormalizeOperator(btn.Text);

            if (double.TryParse(Display.Text, NumberStyles.Float, _culture, out var value))
            {
                if (_pendingOp is not null && !_startNewEntry)
                {
                    _accumulator = Apply(_accumulator, value, _pendingOp);
                    Display.Text = FormatNumber(_accumulator);
                }
                else
                {
                    _accumulator = value;
                }

                _pendingOp = op;
                _startNewEntry = true;
            }
        }

        async void EqualsClicked(object sender, EventArgs e)
        {
            if (_pendingOp is null) return;

            if (double.TryParse(Display.Text, NumberStyles.Float, _culture, out var value))
            {
                var a = _accumulator;
                var op = _pendingOp;

                _accumulator = Apply(_accumulator, value, op);
                Display.Text = FormatNumber(_accumulator);
                _pendingOp = null;
                _startNewEntry = true;

                var prettyOp = PrettyOperator(op);
                var expr = $"{FormatNumber(a)} {prettyOp} {FormatNumber(value)}";

                try
                {
                    await App.Database.AddHistoryAsync(expr, Display.Text);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[SmartCalc] Save history failed: {ex}");
                }
            }
        }

        void ClearClicked(object sender, EventArgs e)
        {
            _accumulator = 0;
            _pendingOp = null;
            _startNewEntry = true;
            Display.Text = "0";
        }

        void BackspaceClicked(object sender, EventArgs e)
        {
            if (_startNewEntry) return;

            var t = Display.Text;
            if (t.Length <= 1 || (t.Length == 2 && t.StartsWith("-")))
            {
                Display.Text = "0";
                _startNewEntry = true;
            }
            else
            {
                Display.Text = t[..^1];
            }
        }

        void ToggleSignClicked(object sender, EventArgs e)
        {
            if (Display.Text == "0") return;

            if (Display.Text.StartsWith("-"))
                Display.Text = Display.Text[1..];
            else
                Display.Text = "-" + Display.Text;
        }

        async void OnThemeClicked(object sender, EventArgs e)
        {
            if (Application.Current is not App app) return;
            var next = app.UserAppTheme switch
            {
                AppTheme.Light => "Dark",
                AppTheme.Dark => "System",
                _ => "Light"
            };
            app.SetTheme(next);
            await DisplayAlert("Theme", $"Theme auf {next} gesetzt.", "OK");
        }

        async void OnShowHistory(object sender, EventArgs e)
        {
            var items = await App.Database.GetRecentAsync(12);
            if (items.Count == 0)
            {
                await DisplayAlert("History", "Noch keine Einträge.", "OK");
                return;
            }

            var lines = items.Select(h => $"{h.Expression} = {h.Result}").ToArray();
            await DisplayActionSheet("History", "Schließen", null, lines);
        }

        static double DistanceMeters(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371000;
            double ToRad(double d) => d * Math.PI / 180.0;
            var dLat = ToRad(lat2 - lat1);
            var dLon = ToRad(lon2 - lon1);
            var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                    Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                    Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }


        async void OnGpsClicked(object sender, EventArgs e)
        {
            try
            {

                if (DeviceInfo.DeviceType == DeviceType.Virtual)
                {

                    var testLocation = new Location(47.4729, 8.3080);
                    await ShowLocationDetails(testLocation, "Emulator-Testposition");
                    return;
                }

                // Berechtigung prüfen
                if (!await EnsureLocationPermissionAsync())
                {
                    await DisplayAlert("GPS", "Keine Standort-Berechtigung.", "OK");
                    return;
                }

                // Position abrufen
                var location = await GetAccurateLocationAsync();
                if (location == null)
                {
                    await DisplayAlert("GPS", "Konnte Position nicht bestimmen.", "OK");
                    return;
                }

                // Adresse abrufen
                var address = await GetAddressFromLocation(location);
                await ShowLocationDetails(location, address);

            }
            catch (Exception ex)
            {
                Debug.WriteLine($"GPS Fehler: {ex}");
                await DisplayAlert("Fehler", "GPS-Funktion nicht verfügbar.", "OK");
            }
        }

        async Task<bool> EnsureLocationPermissionAsync()
        {
            try
            {
                var status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
                return status == PermissionStatus.Granted;
            }
            catch
            {
                return false;
            }
        }

        async Task<Location?> GetAccurateLocationAsync()
        {
            try
            {

                var lastLocation = await Geolocation.GetLastKnownLocationAsync();
                if (lastLocation != null && lastLocation.Timestamp > DateTime.UtcNow.AddMinutes(-10))
                    return lastLocation;


                var request = new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(10));
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));

                return await Geolocation.GetLocationAsync(request, cts.Token);
            }
            catch
            {
                return null;
            }
        }

        async Task<string> GetAddressFromLocation(Location location)
        {
            try
            {
                var placemarks = await Geocoding.GetPlacemarksAsync(location.Latitude, location.Longitude);
                var placemark = placemarks?.FirstOrDefault();

                if (placemark == null)
                    return "Adresse unbekannt";

                return $"{placemark.Thoroughfare} {placemark.SubThoroughfare}, {placemark.PostalCode} {placemark.Locality}, {placemark.CountryName}".Trim();
            }
            catch
            {
                return "Adresse konnte nicht ermittelt werden";
            }
        }

        async Task ShowLocationDetails(Location location, string address)
        {
            var message = $"Breite: {location.Latitude:F6}\n" +
                         $"Länge:  {location.Longitude:F6}\n" +
                         $"Adresse: {address}\n\n" +
                         "Auf Karte öffnen?";

            var openMap = await DisplayAlert("Standort", message, "Ja", "Nein");

            if (openMap)
            {
                await OpenMapWithLocation(location);
            }
        }

        async Task OpenMapWithLocation(Location location)
        {
            try
            {
                Uri uri;


                if (DeviceInfo.Platform == DevicePlatform.Android)
                {
                    uri = new Uri($"geo:{location.Latitude.ToString(CultureInfo.InvariantCulture)},{location.Longitude.ToString(CultureInfo.InvariantCulture)}?q={location.Latitude.ToString(CultureInfo.InvariantCulture)},{location.Longitude.ToString(CultureInfo.InvariantCulture)}(SmartCalc)");
                }
                else if (DeviceInfo.Platform == DevicePlatform.iOS)
                {
                    uri = new Uri($"http://maps.apple.com/?ll={location.Latitude.ToString(CultureInfo.InvariantCulture)},{location.Longitude.ToString(CultureInfo.InvariantCulture)}&q=SmartCalc");
                }
                else if (DeviceInfo.Platform == DevicePlatform.WinUI)
                {
                    uri = new Uri($"bingmaps:?cp={location.Latitude.ToString(CultureInfo.InvariantCulture)}~{location.Longitude.ToString(CultureInfo.InvariantCulture)}&q=SmartCalc");
                }
                else
                {
                    uri = new Uri($"https://www.google.com/maps/search/?api=1&query={location.Latitude.ToString(CultureInfo.InvariantCulture)},{location.Longitude.ToString(CultureInfo.InvariantCulture)}");
                }

                await Launcher.OpenAsync(uri);
            }
            catch
            {
                // Fallback zu Google Maps im Browser
                var fallbackUri = new Uri($"https://www.google.com/maps/search/?api=1&query={location.Latitude.ToString(CultureInfo.InvariantCulture)},{location.Longitude.ToString(CultureInfo.InvariantCulture)}");
                await Launcher.OpenAsync(fallbackUri);
            }
        }

        async void OnGpsDiag(object sender, EventArgs e)
        {
            var sb = new System.Text.StringBuilder();

            // Basisinfos
            sb.AppendLine($"Platform: {DeviceInfo.Platform}");
            sb.AppendLine($"Version: {DeviceInfo.VersionString}");
            sb.AppendLine($"Emulator: {(DeviceInfo.DeviceType == DeviceType.Virtual ? "Ja" : "Nein")}");


            try
            {

                var lastLocation = await Geolocation.GetLastKnownLocationAsync();
                var isAvailable = lastLocation != null;
                sb.AppendLine($"Geolocation verfügbar: {isAvailable}");
            }
            catch (Exception ex)
            {
                sb.AppendLine($"Geolocation verfügbar: Fehler - {ex.Message}");
            }

            // Berechtigungsstatus
            try
            {
                var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
                sb.AppendLine($"Berechtigung: {status}");
            }
            catch (Exception ex)
            {
                sb.AppendLine($"Berechtigung: Fehler - {ex.Message}");
            }

            // Letzte bekannte Position
            try
            {
                var lastLocation = await Geolocation.GetLastKnownLocationAsync();
                if (lastLocation != null)
                {
                    sb.AppendLine($"Letzte Position: {lastLocation.Latitude:F6}, {lastLocation.Longitude:F6}");
                    sb.AppendLine($"Zeitpunkt: {lastLocation.Timestamp.LocalDateTime}");
                }
                else
                {
                    sb.AppendLine("Letzte Position: Nicht verfügbar");
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine($"Letzte Position: Fehler - {ex.Message}");
            }

            await DisplayAlert("GPS-Diagnose", sb.ToString(), "OK");
        }

        // --- Helpers ---
        static string NormalizeOperator(string text) => text switch
        {
            "×" => "*",
            "÷" => "/",
            "−" => "-",
            _ => text
        };

        static string PrettyOperator(string op) => op switch
        {
            "*" => "×",
            "/" => "÷",
            "-" => "−",
            _ => op
        };

        static string FormatNumber(double v) =>
            v.ToString("0.#############", CultureInfo.InvariantCulture);

        static double Apply(double a, double b, string op) => op switch
        {
            "+" => a + b,
            "-" => a - b,
            "*" => a * b,
            "/" => b == 0 ? double.NaN : a / b,
            _ => b
        };

        void OnSwipeLeft(object? sender, SwipedEventArgs e)
        {
            // Wisch links → Backspace
            BackspaceClicked(sender ?? this, EventArgs.Empty);
        }

        void OnSwipeDown(object? sender, SwipedEventArgs e)
        {
            // Wisch runter → AC (Clear)
            ClearClicked(sender ?? this, EventArgs.Empty);
        }

        async void OnNavigateHistory(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync(nameof(HistoryPage));
        }

        async void OnPersistenceDemo(object sender, EventArgs e)
        {
            var before = await App.Database.CountAsync();

            // Einen Testeintrag persistieren
            var stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var expr = $"Demo {stamp}";
            var res = "42"; // beliebiger Wert
            await App.Database.AddHistoryAsync(expr, res);

            // 3) Nachher: erneut zählen
            var after = await App.Database.CountAsync();

            // Speicherort anzeigen 
            // hier der reale Pfad der DB)
            var path = App.Database.DbPath;

            await DisplayAlert(
                "Persistenz-Demo",
                $"Vorher:  {before}\n" +
                $"Nachher: {after}\n\n" +
                $"Ein Demo-Eintrag wurde in die DB geschrieben.\n\n" +
                $"DB-Pfad:\n{path}\n\n" +
                $"App jetzt schließen und neu starten.\n" +
                $"Die History/Anzahl bleibt erhalten = PERSISTENT.",
                "OK");
        }


    }
}