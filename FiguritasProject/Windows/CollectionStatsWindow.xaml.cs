using System.Windows;
using FiguritasProject.Services;

namespace FiguritasProject.Windows;

public partial class CollectionStatsWindow : Window
{
    public CollectionStatsWindow(int total, int owned, int repeated, int missing)
    {
        InitializeComponent();

        TotalText.Text = total.ToString();
        OwnedText.Text = owned.ToString();
        RepeatedText.Text = repeated.ToString();
        MissingText.Text = missing.ToString();

        var percentage = total > 0 ? (double)owned / total * 100 : 0;
        ProgressText.Text = $"{percentage:F1}% complete";
        ProgressBar.Value = percentage;
    }
}
