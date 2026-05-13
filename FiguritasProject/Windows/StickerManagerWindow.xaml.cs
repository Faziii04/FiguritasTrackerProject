using System.Windows;
using System.Windows.Controls;
using FiguritasProject.Models;
using FiguritasProject.Services;

namespace FiguritasProject.Windows;

public partial class StickerManagerWindow : Window
{
    private readonly DatabaseService _dbService;
    private List<Team> _teams = new();
    private List<Sticker> _stickers = new();

    public StickerManagerWindow(DatabaseService dbService)
    {
        InitializeComponent();
        _dbService = dbService;
        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        try
        {
            StatusText.Text = "Loading data...";

            _teams = await _dbService.GetAllTeamsAsync();
            TeamsListBox.ItemsSource = _teams;

            var allStickers = await _dbService.GetAllStickersAsync();
            TeamCountText.Text = $"{_teams.Count} teams";
            StickerCountText.Text = $"{allStickers.Count} stickers";

            StatusText.Text = $"Loaded {_teams.Count} teams and {allStickers.Count} stickers.";
        }
        catch (System.Exception ex)
        {
            StatusText.Text = $"Error: {ex.Message}";
            MessageBox.Show($"Failed to load data: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void TeamsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (TeamsListBox.SelectedItem is not Team selectedTeam)
        {
            TeamInfoBar.Visibility = Visibility.Collapsed;
            StickersItemsControl.ItemsSource = null;
            return;
        }

        TeamInfoBar.Visibility = Visibility.Visible;
        TeamInfoText.Text = $"{selectedTeam.Name} — Group {selectedTeam.FifaGroup}";

        _stickers = await _dbService.GetStickersByTeamAsync(selectedTeam.Id);
        StickersItemsControl.ItemsSource = _stickers;
        AddStickerBtn.IsEnabled = true;
    }

    private async void AddTeamButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new InputDialog("Add Team", "Team Name:", "Country:", "FIFA Group (A-L):");
        if (dialog.ShowDialog() == true)
        {
            try
            {
                await _dbService.CreateTeamAsync(dialog.Value1, dialog.Value2, dialog.Value3);
                await LoadDataAsync();
                StatusText.Text = $"Team '{dialog.Value1}' added.";
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"Error adding team: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private async void AddStickerBtn_Click(object sender, RoutedEventArgs e)
    {
        if (TeamsListBox.SelectedItem is not Team selectedTeam)
        {
            MessageBox.Show("Please select a team first.", "Info", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var window = new AddEditStickerWindow(_dbService, _teams, null);
        window.Owner = this;

        // Pre-select the current team
        window.SetSelectedTeam(selectedTeam);

        if (window.ShowDialog() == true)
        {
            _stickers = await _dbService.GetStickersByTeamAsync(selectedTeam.Id);
            StickersItemsControl.ItemsSource = _stickers;
            var allStickers = await _dbService.GetAllStickersAsync();
            StickerCountText.Text = $"{allStickers.Count} stickers";
            StatusText.Text = $"Sticker added to {selectedTeam.Name}.";
        }
    }

    private async void DeleteStickerBtn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is int stickerId)
        {
            var result = MessageBox.Show("Delete this sticker?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    await _dbService.DeleteStickerAsync(stickerId);
                    if (TeamsListBox.SelectedItem is Team selectedTeam)
                    {
                        _stickers = await _dbService.GetStickersByTeamAsync(selectedTeam.Id);
                        StickersItemsControl.ItemsSource = _stickers;
                    }
                    var allStickers = await _dbService.GetAllStickersAsync();
                    StickerCountText.Text = $"{allStickers.Count} stickers";
                    StatusText.Text = "Sticker deleted.";
                }
                catch (System.Exception ex)
                {
                    MessageBox.Show($"Error deleting sticker: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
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
            StatusText.Text = "Seeding database...";
            await SeedDataService.SeedAsync();
            StatusText.Text = "Database seeded! Reloading...";
            await LoadDataAsync();
        }
        catch (System.Exception ex)
        {
            StatusText.Text = $"Seed error: {ex.Message}";
            MessageBox.Show($"Error: {ex.Message}", "Seed Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        await LoadDataAsync();
    }
}

/// <summary>
/// Simple input dialog for collecting multiple text values.
/// </summary>
public class InputDialog : Window
{
    private readonly TextBox _textBox1;
    private readonly TextBox _textBox2;
    private readonly TextBox _textBox3;

    public string Value1 => _textBox1.Text.Trim();
    public string Value2 => _textBox2.Text.Trim();
    public string Value3 => _textBox3.Text.Trim();

    public InputDialog(string title, string label1, string label2, string label3)
    {
        Title = title;
        Width = 400;
        Height = 300;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ResizeMode = ResizeMode.NoResize;

        var stack = new StackPanel { Margin = new Thickness(20) };

        stack.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 16)
        });

        stack.Children.Add(new TextBlock { Text = label1, Margin = new Thickness(0, 0, 0, 4) });
        _textBox1 = new TextBox { Margin = new Thickness(0, 0, 0, 10), Padding = new Thickness(8) };
        stack.Children.Add(_textBox1);

        stack.Children.Add(new TextBlock { Text = label2, Margin = new Thickness(0, 0, 0, 4) });
        _textBox2 = new TextBox { Margin = new Thickness(0, 0, 0, 10), Padding = new Thickness(8) };
        stack.Children.Add(_textBox2);

        stack.Children.Add(new TextBlock { Text = label3, Margin = new Thickness(0, 0, 0, 4) });
        _textBox3 = new TextBox { Margin = new Thickness(0, 0, 0, 16), Padding = new Thickness(8) };
        stack.Children.Add(_textBox3);

        var btnPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        var saveBtn = new Button
        {
            Content = "Save",
            Width = 100,
            Height = 35,
            Margin = new Thickness(0, 0, 8, 0),
            IsDefault = true
        };
        saveBtn.Click += (_, _) => { DialogResult = true; Close(); };
        btnPanel.Children.Add(saveBtn);

        var cancelBtn = new Button
        {
            Content = "Cancel",
            Width = 100,
            Height = 35,
            IsCancel = true
        };
        cancelBtn.Click += (_, _) => { DialogResult = false; Close(); };
        btnPanel.Children.Add(cancelBtn);

        stack.Children.Add(btnPanel);
        Content = stack;
    }
}
