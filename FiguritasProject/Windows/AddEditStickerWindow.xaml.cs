using System.Windows;
using System.Windows.Controls;
using FiguritasProject.Models;
using FiguritasProject.Services;

namespace FiguritasProject.Windows;

public partial class AddEditStickerWindow : Window
{
    private readonly DatabaseService _dbService;
    private readonly List<Team> _teams;
    private Sticker? _existingSticker;

    public Sticker? ResultSticker { get; private set; }

    public AddEditStickerWindow(DatabaseService dbService, List<Team> teams, Sticker? stickerToEdit = null)
    {
        InitializeComponent();
        _dbService = dbService;
        _teams = teams;
        _existingSticker = stickerToEdit;

        TeamCombo.ItemsSource = _teams;

        if (stickerToEdit != null)
        {
            Title = "Edit Sticker";
            PlayerNameBox.Text = stickerToEdit.PlayerName;

            // Select position
            foreach (ComboBoxItem item in PositionCombo.Items)
            {
                if (item.Content.ToString()?.StartsWith(stickerToEdit.Position ?? "") == true)
                {
                    PositionCombo.SelectedItem = item;
                    break;
                }
            }

            // Select team
            TeamCombo.SelectedItem = _teams.FirstOrDefault(t => t.Id == stickerToEdit.TeamId);
        }
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var playerName = PlayerNameBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(playerName))
        {
            MessageBox.Show("Player name is required.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var position = PositionCombo.SelectedItem is ComboBoxItem posItem
            ? posItem.Content.ToString()?.Split('-')[0].Trim()
            : null;

        if (TeamCombo.SelectedItem is not Team selectedTeam)
        {
            MessageBox.Show("Please select a team.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            if (_existingSticker != null)
            {
                await _dbService.UpdateStickerAsync(_existingSticker.Id, playerName, position, selectedTeam.Id);
                ResultSticker = new Sticker
                {
                    Id = _existingSticker.Id,
                    PlayerName = playerName,
                    Position = position,
                    TeamId = selectedTeam.Id,
                    Team = selectedTeam
                };
            }
            else
            {
                ResultSticker = await _dbService.CreateStickerAsync(playerName, position, selectedTeam.Id);
                ResultSticker.Team = selectedTeam;
            }

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving sticker: {ex.Message}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Pre-selects a team in the TeamCombo (used by StickerManagerWindow).
    /// </summary>
    public void SetSelectedTeam(Team team)
    {
        TeamCombo.SelectedItem = team;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
