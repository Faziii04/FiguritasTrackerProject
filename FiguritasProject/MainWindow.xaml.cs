using System.Windows;
using System.Windows.Controls;
using FiguritasProject.Models;
using FiguritasProject.Services;
using FiguritasProject.UserControls;
using FiguritasProject.Windows;

namespace FiguritasProject;

public partial class MainWindow : Window
{
    private readonly DatabaseService _dbService;
    private List<Sticker> _allStickers = new();
    private List<Team> _allTeams = new();
    private Dictionary<int, int> _userCollection = new(); // stickerId -> cantidad
    private readonly int _userId;
    private readonly string _username;
    private bool _isInitialized;

    public MainWindow(int userId, string username)
    {
        InitializeComponent();
        _dbService = new DatabaseService();
        _userId = userId;
        _username = username;
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await InitializeAppAsync();
    }

    private async Task InitializeAppAsync()
    {
        try
        {
            StatusBarText.Text = "Connecting to database...";

            UserInfoText.Text = $"Logged in as: {_username}";

            // Load teams
            _allTeams = await _dbService.GetAllTeamsAsync();

            // Temporarily detach SelectionChanged to avoid premature RenderStickers calls
            TeamFilterCombo.SelectionChanged -= TeamFilterCombo_SelectionChanged;

            // Populate team filter
            TeamFilterCombo.Items.Clear();
            TeamFilterCombo.Items.Add(new ComboBoxItem { Content = "All Teams", IsSelected = true });
            foreach (var team in _allTeams)
            {
                TeamFilterCombo.Items.Add(team);
            }

            // Re-attach and mark as initialized
            TeamFilterCombo.SelectionChanged += TeamFilterCombo_SelectionChanged;
            _isInitialized = true;

            // Load stickers and collection
            await LoadStickersAsync();

            StatusBarText.Text = $"Loaded {_allStickers.Count} stickers. Ready.";
        }
        catch (Exception ex)
        {
            StatusBarText.Text = $"Error: {ex.Message}";
            MessageBox.Show($"Failed to connect to database: {ex.Message}\n\n" +
                            "Make sure the PostgreSQL server is running and the password is set in DatabaseConnection.cs.",
                            "Connection Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async Task LoadStickersAsync()
    {
        _allStickers = await _dbService.GetAllStickersAsync();

        // Load user collection
        var collection = await _dbService.GetUserCollectionAsync(_userId);
        _userCollection = collection.ToDictionary(c => c.StickerId, c => c.Cantidad);

        RenderStickers();
    }

    private void RenderStickers()
    {
        // Guard: XAML elements may not be initialized yet if called from SelectionChanged during setup
        if (!_isInitialized) return;

        StickersPanel.Children.Clear();

        var stickersToShow = _allStickers.AsEnumerable();

        // Apply team filter
        if (TeamFilterCombo.SelectedItem is Team selectedTeam)
        {
            stickersToShow = stickersToShow.Where(s => s.TeamId == selectedTeam.Id);
        }

        // Apply name search filter
        var searchText = NameSearchBox?.Text?.Trim();
        if (!string.IsNullOrEmpty(searchText))
        {
            stickersToShow = stickersToShow.Where(s =>
                s.PlayerName.Contains(searchText, StringComparison.OrdinalIgnoreCase));
        }

        var filteredList = stickersToShow.ToList();

        foreach (var sticker in filteredList)
        {
            var card = new StickerCard
            {
                Sticker = sticker,
                Quantity = _userCollection.GetValueOrDefault(sticker.Id, 0)
            };

            card.StickerClicked += OnStickerClicked;
            card.MarkAsOwned += OnMarkAsOwned;
            card.MarkAsRepeated += OnMarkAsRepeated;
            card.MarkAsMissing += OnMarkAsMissing;
            card.RemoveFromCollection += OnRemoveFromCollection;
            card.IncrementQuantity += OnIncrementQuantity;

            StickersPanel.Children.Add(card);
        }

        StatusBarText.Text = $"Showing {filteredList.Count} stickers.";
    }

    private async void OnStickerClicked(object? sender, Sticker sticker)
    {
        // Quick toggle: owned -> not tracked, or not tracked -> owned
        var currentQty = _userCollection.GetValueOrDefault(sticker.Id, 0);
        if (currentQty > 0)
        {
            await UpdateCollection(sticker.Id, 0);
        }
        else
        {
            await UpdateCollection(sticker.Id, 1);
        }
    }

    private async void OnMarkAsOwned(object? sender, Sticker sticker)
    {
        await UpdateCollection(sticker.Id, 1);
    }

    private async void OnMarkAsRepeated(object? sender, Sticker sticker)
    {
        var currentQty = _userCollection.GetValueOrDefault(sticker.Id, 0);
        await UpdateCollection(sticker.Id, currentQty + 1);
    }

    private async void OnMarkAsMissing(object? sender, Sticker sticker)
    {
        // Mark as missing = cantidad = 0 (explicitly tracked as needed)
        await UpdateCollection(sticker.Id, 0);
    }

    private async void OnRemoveFromCollection(object? sender, Sticker sticker)
    {
        await UpdateCollection(sticker.Id, 0);
    }

    private async Task UpdateCollection(int stickerId, int cantidad)
    {
        try
        {
            await _dbService.UpsertCollectionAsync(_userId, stickerId, cantidad);

            // Update local cache
            if (cantidad > 0)
                _userCollection[stickerId] = cantidad;
            else
                _userCollection.Remove(stickerId);

            // Re-render the affected card
            RenderStickers();

            StatusBarText.Text = $"Collection updated.";
        }
        catch (Exception ex)
        {
            StatusBarText.Text = $"Error updating collection: {ex.Message}";
        }
    }

    private async void OnIncrementQuantity(object? sender, Sticker sticker)
    {
        var currentQty = _userCollection.GetValueOrDefault(sticker.Id, 0);
        await UpdateCollection(sticker.Id, currentQty + 1);
    }

    private async void StatsButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var stats = await _dbService.GetCollectionStatsAsync(_userId);
            var window = new CollectionStatsWindow(stats.totalStickers, stats.owned, stats.repeated, stats.missing);
            window.Owner = this;
            window.ShowDialog();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error loading stats: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SeedButton_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            "This will populate the database with 2026 World Cup teams and stickers.\n\n" +
            "Only run this once on first use. Continue?",
            "Seed Database",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return;

        try
        {
            StatusBarText.Text = "Seeding database...";
            SeedButton.IsEnabled = false;

            await SeedDataService.SeedAsync();

            StatusBarText.Text = "Database seeded successfully! Reloading...";
            await LoadStickersAsync();
        }
        catch (Exception ex)
        {
            StatusBarText.Text = $"Seed error: {ex.Message}";
            MessageBox.Show($"Error seeding database: {ex.Message}", "Seed Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            SeedButton.IsEnabled = true;
        }
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await LoadStickersAsync();
        StatusBarText.Text = "Refreshed.";
    }

    private async void TeamFilterCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        RenderStickers();
    }

    private void NameSearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        RenderStickers();
    }
}
