using System.Windows;
using System.Windows.Controls;
using FiguritasProject.Services;

namespace FiguritasProject.Windows;

public partial class LoginWindow : Window
{
    private readonly DatabaseService _dbService;

    public LoginWindow()
    {
        InitializeComponent();
        _dbService = new DatabaseService();
    }

    private void LoginTabButton_Click(object sender, RoutedEventArgs e)
    {
        LoginTabButton.Style = (Style)FindResource("PrimaryButton");
        LoginTabButton.Background = FindResource("PrimaryBrush") as System.Windows.Media.Brush;
        LoginTabButton.Foreground = System.Windows.Media.Brushes.White;
        RegisterTabButton.Style = (Style)FindResource("SecondaryButton");
        LoginPanel.Visibility = Visibility.Visible;
        RegisterPanel.Visibility = Visibility.Collapsed;
        LoginErrorText.Visibility = Visibility.Collapsed;
        RegisterErrorText.Visibility = Visibility.Collapsed;
    }

    private void RegisterTabButton_Click(object sender, RoutedEventArgs e)
    {
        RegisterTabButton.Style = (Style)FindResource("PrimaryButton");
        RegisterTabButton.Background = FindResource("PrimaryBrush") as System.Windows.Media.Brush;
        RegisterTabButton.Foreground = System.Windows.Media.Brushes.White;
        LoginTabButton.Style = (Style)FindResource("SecondaryButton");
        LoginPanel.Visibility = Visibility.Collapsed;
        RegisterPanel.Visibility = Visibility.Visible;
        LoginErrorText.Visibility = Visibility.Collapsed;
        RegisterErrorText.Visibility = Visibility.Collapsed;
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        var username = LoginUsernameBox.Text.Trim();
        var password = LoginPasswordBox.Password;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            LoginErrorText.Text = "Please enter both username and password.";
            LoginErrorText.Visibility = Visibility.Visible;
            return;
        }

        try
        {
            LoginButton.IsEnabled = false;
            LoginButton.Content = "Signing in...";

            var user = await _dbService.AuthenticateUserAsync(username, password);

            if (user != null)
            {
                OpenMainWindow(user.Id, user.Username);
            }
            else
            {
                LoginErrorText.Text = "Invalid username or password.";
                LoginErrorText.Visibility = Visibility.Visible;
                LoginButton.IsEnabled = true;
                LoginButton.Content = "Sign In";
            }
        }
        catch (System.Exception ex)
        {
            LoginErrorText.Text = $"Connection error: {ex.Message}";
            LoginErrorText.Visibility = Visibility.Visible;
            LoginButton.IsEnabled = true;
            LoginButton.Content = "Sign In";
        }
    }

    private async void RegisterButton_Click(object sender, RoutedEventArgs e)
    {
        var username = RegisterUsernameBox.Text.Trim();
        var password = RegisterPasswordBox.Password;
        var confirmPassword = RegisterConfirmPasswordBox.Password;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            RegisterErrorText.Text = "Please fill in all fields.";
            RegisterErrorText.Visibility = Visibility.Visible;
            return;
        }

        if (password != confirmPassword)
        {
            RegisterErrorText.Text = "Passwords do not match.";
            RegisterErrorText.Visibility = Visibility.Visible;
            return;
        }

        if (password.Length < 4)
        {
            RegisterErrorText.Text = "Password must be at least 4 characters.";
            RegisterErrorText.Visibility = Visibility.Visible;
            return;
        }

        try
        {
            RegisterButton.IsEnabled = false;
            RegisterButton.Content = "Creating account...";

            var user = await _dbService.CreateUserAsync(username, password);
            OpenMainWindow(user.Id, user.Username);
        }
        catch (System.Exception ex)
        {
            if (ex.Message.Contains("duplicate") || ex.Message.Contains("unique"))
            {
                RegisterErrorText.Text = "Username already exists. Please choose another.";
            }
            else
            {
                RegisterErrorText.Text = $"Error: {ex.Message}";
            }
            RegisterErrorText.Visibility = Visibility.Visible;
            RegisterButton.IsEnabled = true;
            RegisterButton.Content = "Create Account";
        }
    }

    private void StickerManagerButton_Click(object sender, RoutedEventArgs e)
    {
        var managerWindow = new StickerManagerWindow(_dbService);
        managerWindow.Owner = this;
        managerWindow.ShowDialog();
    }

    private void OpenMainWindow(int userId, string username)
    {
        var mainWindow = new MainWindow(userId, username);
        mainWindow.Show();
        Close();
    }
}
