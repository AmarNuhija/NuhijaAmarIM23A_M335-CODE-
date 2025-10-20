using NuhijaAmarIM23A.Services;

namespace NuhijaAmarIM23A.Pages;

public partial class HistoryPage : ContentPage
{
    public HistoryPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        // letzte 50 Einträge laden
        HistoryList.ItemsSource = await App.Database.GetRecentAsync(50);
    }
}