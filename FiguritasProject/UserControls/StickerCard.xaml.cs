using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using FiguritasProject.Models;

namespace FiguritasProject.UserControls;

public enum StickerStatus
{
    NotTracked,
    Owned,
    Repeated,
    Missing
}

public partial class StickerCard
{
    public static readonly DependencyProperty StickerProperty =
        DependencyProperty.Register(nameof(Sticker), typeof(Sticker), typeof(StickerCard),
            new PropertyMetadata(null, OnStickerChanged));

    public static readonly DependencyProperty QuantityProperty =
        DependencyProperty.Register(nameof(Quantity), typeof(int), typeof(StickerCard),
            new PropertyMetadata(0, OnQuantityChanged));

    public Sticker? Sticker
    {
        get => (Sticker?)GetValue(StickerProperty);
        set => SetValue(StickerProperty, value);
    }

    public int Quantity
    {
        get => (int)GetValue(QuantityProperty);
        set => SetValue(QuantityProperty, value);
    }

    public StickerStatus Status { get; private set; } = StickerStatus.NotTracked;

    public event EventHandler<Sticker>? StickerClicked;
    public event EventHandler<Sticker>? MarkAsOwned;
    public event EventHandler<Sticker>? MarkAsMissing;
    public event EventHandler<Sticker>? MarkAsRepeated;
    public event EventHandler<Sticker>? RemoveFromCollection;
    public event EventHandler<Sticker>? IncrementQuantity;

    public StickerCard()
    {
        InitializeComponent();
        UpdateUI();
    }

    private static void OnStickerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StickerCard card)
            card.UpdateUI();
    }

    private static void OnQuantityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StickerCard card)
            card.UpdateUI();
    }

    private void UpdateUI()
    {
        if (Sticker == null) return;

        PlayerNameText.Text = Sticker.PlayerName;
        PositionText.Text = Sticker.Position ?? "N/A";

        // Determine status based on quantity
        if (Quantity <= 0)
        {
            Status = StickerStatus.NotTracked;
            CardBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC));
            CardBorder.Background = new SolidColorBrush(Color.FromRgb(0xF9, 0xF9, 0xF9));
            StatusBadge.Background = new SolidColorBrush(Color.FromRgb(0xAA, 0xAA, 0xAA));
            StatusText.Text = "Not tracked";
        }
        else if (Quantity == 1)
        {
            Status = StickerStatus.Owned;
            CardBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50));
            CardBorder.Background = new SolidColorBrush(Color.FromRgb(0xE8, 0xF5, 0xE9));
            StatusBadge.Background = new SolidColorBrush(Color.FromRgb(0x4C, 0xAF, 0x50));
            StatusText.Text = "✅ Owned";
        }
        else if (Quantity > 1)
        {
            Status = StickerStatus.Repeated;
            CardBorder.BorderBrush = new SolidColorBrush(Color.FromRgb(0xFF, 0xC1, 0x07));
            CardBorder.Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xF8, 0xE1));
            StatusBadge.Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xC1, 0x07));
            StatusText.Text = $"🟡 x{Quantity}";
        }
    }

    private void CardBorder_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (Sticker != null)
            StickerClicked?.Invoke(this, Sticker);
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        if (Sticker != null)
            IncrementQuantity?.Invoke(this, Sticker);
    }

    private void CardBorder_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (Sticker == null) return;

        var contextMenu = new ContextMenu();

        var menuOwned = new MenuItem { Header = "Mark as Owned (x1)" };
        menuOwned.Click += (_, _) => MarkAsOwned?.Invoke(this, Sticker);
        contextMenu.Items.Add(menuOwned);

        var menuRepeated = new MenuItem { Header = "Mark as Repeated (+1)" };
        menuRepeated.Click += (_, _) => MarkAsRepeated?.Invoke(this, Sticker);
        contextMenu.Items.Add(menuRepeated);

        var menuMissing = new MenuItem { Header = "Mark as Missing (need it)" };
        menuMissing.Click += (_, _) => MarkAsMissing?.Invoke(this, Sticker);
        contextMenu.Items.Add(menuMissing);

        contextMenu.Items.Add(new Separator());

        var menuRemove = new MenuItem { Header = "Remove from Collection" };
        menuRemove.Click += (_, _) => RemoveFromCollection?.Invoke(this, Sticker);
        contextMenu.Items.Add(menuRemove);

        contextMenu.IsOpen = true;
    }
}
