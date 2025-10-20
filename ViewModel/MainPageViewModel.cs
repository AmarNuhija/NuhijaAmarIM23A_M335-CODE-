using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using NuhijaAmarIM23A.Models;
using NuhijaAmarIM23A.Services;

namespace NuhijaAmarIM23A.ViewModels;

public class MainPageViewModel : BindableBase
{
    private string _display = "0";
    public string Display
    {
        get => _display;
        set => SetProperty(ref _display, value);
    }

    public ObservableCollection<HistoryItem> History { get; } = new();

    public ICommand NumberCommand { get; }
    public ICommand DotCommand { get; }
    public ICommand OperatorCommand { get; }
    public ICommand EqualsCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand BackspaceCommand { get; }
    public ICommand ToggleSignCommand { get; }
    public ICommand LoadHistoryCommand { get; }

    // --- interne Rechenzustände ---
    private double _accumulator = 0.0;
    private string? _pendingOp = null;
    private bool _startNewEntry = true;
    private readonly CultureInfo _culture = CultureInfo.InvariantCulture;
    private readonly SmartCalcDatabase _db;

    public MainPageViewModel(SmartCalcDatabase db)
    {
        _db = db;

        NumberCommand = new Command<string>(OnNumber);
        DotCommand = new Command(OnDot);
        OperatorCommand = new Command<string>(OnOperator);
        EqualsCommand = new Command(async () => await OnEqualsAsync());
        ClearCommand = new Command(OnClear);
        BackspaceCommand = new Command(OnBackspace);
        ToggleSignCommand = new Command(OnToggleSign);
        LoadHistoryCommand = new Command(async () => await LoadHistoryAsync());
    }

    void OnNumber(string? digit)
    {
        if (string.IsNullOrEmpty(digit)) return;

        if (_startNewEntry || Display == "0")
        {
            Display = digit;
            _startNewEntry = false;
        }
        else
        {
            Display += digit;
        }
    }

    void OnDot()
    {
        if (_startNewEntry)
        {
            Display = "0.";
            _startNewEntry = false;
            return;
        }
        if (!Display.Contains(".")) Display += ".";
    }

    void OnOperator(string? raw)
    {
        if (string.IsNullOrEmpty(raw)) return;
        var op = NormalizeOperator(raw);

        if (double.TryParse(Display, NumberStyles.Float, _culture, out var value))
        {
            if (_pendingOp is not null && !_startNewEntry)
            {
                _accumulator = Apply(_accumulator, value, _pendingOp);
                Display = FormatNumber(_accumulator);
            }
            else
            {
                _accumulator = value;
            }

            _pendingOp = op;
            _startNewEntry = true;
        }
    }

    async Task OnEqualsAsync()
    {
        if (_pendingOp is null) return;

        if (double.TryParse(Display, NumberStyles.Float, _culture, out var value))
        {
            var a = _accumulator;
            var op = _pendingOp;

            _accumulator = Apply(_accumulator, value, op);
            Display = FormatNumber(_accumulator);
            _pendingOp = null;
            _startNewEntry = true;

            var expr = $"{FormatNumber(a)} {PrettyOperator(op)} {FormatNumber(value)}";
            await _db.AddHistoryAsync(expr, Display);
            await LoadHistoryAsync();
        }
    }

    void OnClear()
    {
        _accumulator = 0;
        _pendingOp = null;
        _startNewEntry = true;
        Display = "0";
    }

    void OnBackspace()
    {
        if (_startNewEntry) return;

        var t = Display;
        if (t.Length <= 1 || (t.Length == 2 && t.StartsWith("-")))
        {
            Display = "0";
            _startNewEntry = true;
        }
        else
        {
            Display = t[..^1];
        }
    }

    void OnToggleSign()
    {
        if (Display == "0") return;
        Display = Display.StartsWith("-") ? Display[1..] : "-" + Display;
    }

    async Task LoadHistoryAsync()
    {
        History.Clear();
        foreach (var item in await _db.GetRecentAsync(12))
            History.Add(item);
    }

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
}

public abstract class BindableBase : System.ComponentModel.INotifyPropertyChanged
{
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;
    protected bool SetProperty<T>(ref T storage, T value, string? name = null)
    {
        if (Equals(storage, value)) return false;
        storage = value;
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
        return true;
    }
}