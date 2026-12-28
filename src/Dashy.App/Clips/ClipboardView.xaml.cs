using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Dashy.App.Shell;
using Dashy.Core.Clips;

namespace Dashy.App.Clips;

/// <summary>A strip of cards that look like what was copied, with a search and a filter by kind.</summary>
internal sealed partial class ClipboardView : UserControl
{
    private const string PauseGlyph = "\uE769";
    private const string ResumeGlyph = "\uE768";
    private const double KindWidth = 26;

    private static readonly (ClipKind Kind, string Glyph, string Name)[] KindTabs =
    [
        (ClipKind.Text, "\uE8D2", Strings.ClipTexts),
        (ClipKind.Link, "\uE71B", Strings.ClipLinks),
        (ClipKind.Image, "\uEB9F", Strings.ClipImages),
        (ClipKind.Color, "\uE790", Strings.ClipColors),
        (ClipKind.Files, "\uE8A5", Strings.ClipFiles),
    ];

    private readonly ClipHistory _history;
    private Dictionary<Guid, ClipCard> _cards = [];
    private ClipKind? _kind;
    private bool _isKeeping = true;
    private (ClipCard Card, Point Start)? _pressed;

    public ClipboardView(ClipHistory history)
    {
        _history = history;
        InitializeComponent();
        foreach (var (kind, glyph, name) in KindTabs)
        {
            AddKind(kind, glyph, name);
        }

        _history.Changed += (_, _) => Refresh();
        IsVisibleChanged += (_, _) => OnVisibilityChanged();
        ClearButton.Click += (_, _) => _history.Clear();
        KeepButton.Click += (_, _) => KeepToggled?.Invoke(this, EventArgs.Empty);
        SearchBox.TextChanged += (_, _) => OnFilterChanged();
        SearchBox.KeyDown += OnSearchKeyDown;
    }

    public event EventHandler<ClipCard>? CopyRequested;

    /// <summary>The user wants to stop, or to go back to, keeping what is copied.</summary>
    public event EventHandler? KeepToggled;

    /// <summary>A search began or ended.</summary>
    public event EventHandler? SearchToggled;

    public bool IsSearching { get; private set; }

    /// <summary>Null until the first time the card is shown.</summary>
    private ScrollViewer? Strip => Cards.Template.FindName("Strip", Cards) as ScrollViewer;

    public void ShowKeeping(bool isKeeping)
    {
        _isKeeping = isKeeping;
        KeepButton.Content = isKeeping ? PauseGlyph : ResumeGlyph;
        KeepButton.ToolTip = isKeeping ? Strings.ClipPause : Strings.ClipResume;
        AutomationProperties.SetName(KeepButton, isKeeping ? Strings.ClipPause : Strings.ClipResume);
        Refresh();
    }

    private void AddKind(ClipKind kind, string glyph, string name)
    {
        var tab = new RadioButton { Content = glyph, ToolTip = name, Tag = kind };
        tab.SetResourceReference(StyleProperty, "ModuleTab");
        (tab.Width, tab.Height, tab.Margin) = (KindWidth, 28, default);
        AutomationProperties.SetName(tab, name);
        tab.Click += (_, _) =>
        {
            // A second click on the same kind goes back to all of them.
            _kind = _kind == kind ? null : kind;
            tab.IsChecked = _kind == kind;
            OnFilterChanged();
        };
        Kinds.Children.Add(tab);
    }

    /// <summary>Each visit starts from the beginning, showing everything.</summary>
    private void OnVisibilityChanged()
    {
        if (!IsVisible)
        {
            _kind = null;
            SearchBox.Clear();
            foreach (RadioButton tab in Kinds.Children)
            {
                tab.IsChecked = false;
            }
        }

        Strip?.ScrollToHome();
        Refresh();
    }

    private void OnFilterChanged()
    {
        var isSearching = SearchBox.Text.Length > 0;
        Hint.Visibility = isSearching ? Visibility.Collapsed : Visibility.Visible;
        Strip?.ScrollToHome();
        Refresh();
        if (isSearching != IsSearching)
        {
            IsSearching = isSearching;
            SearchToggled?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Refresh()
    {
        // Also lets go of the pictures of what is gone, even while closed.
        _cards = _cards.Where(c => _history.Items.Exists(i => i.Id == c.Key)).ToDictionary();
        if (!IsVisible)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        List<ClipCard> found = [.. _history.Find(SearchBox.Text, _kind).Select(clip => CardOf(clip, now))];
        if (Cards.ItemsSource is not List<ClipCard> shown || !shown.SequenceEqual(found))
        {
            Cards.ItemsSource = found;
        }

        foreach (RadioButton tab in Kinds.Children)
        {
            tab.IsEnabled = _history.Items.Exists(i => i.Kind == (ClipKind)tab.Tag) || _kind == (ClipKind)tab.Tag;
        }

        ClearButton.IsEnabled = _history.Items.Exists(i => !i.IsPinned);
        EmptyText.Visibility = found.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyText.Text = !_history.Items.IsEmpty ? Strings.ClipNotFound : _isKeeping ? Strings.ClipEmpty : Strings.ClipPaused;
    }

    private ClipCard CardOf(Clip clip, DateTimeOffset now)
    {
        if (!_cards.TryGetValue(clip.Id, out var card))
        {
            card = new ClipCard(clip);
            _cards.Add(clip.Id, card);
        }

        card.Update(clip, clip.Id == _history.CurrentId, now);
        return card;
    }

    private static ClipCard CardOf(object sender) => (ClipCard)((FrameworkElement)sender).DataContext;

    private void OnSearchKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Cards.Items.Count > 0)
        {
            CopyRequested?.Invoke(this, (ClipCard)Cards.Items[0]!);
            e.Handled = true;
        }
    }

    private void OnWheel(object sender, MouseWheelEventArgs e)
    {
        Strip?.ScrollToHorizontalOffset(Strip.HorizontalOffset - e.Delta);
        e.Handled = true;
    }

    private void OnCardPressed(object sender, MouseButtonEventArgs e)
    {
        // A quick drag leaves the card before the first move arrives, so follow the mouse everywhere.
        _pressed = (CardOf(sender), e.GetPosition(this));
        ((UIElement)sender).CaptureMouse();
        e.Handled = true;
    }

    private void OnCardReleased(object sender, MouseButtonEventArgs e)
    {
        var pressed = _pressed;
        var card = (FrameworkElement)sender;
        card.ReleaseMouseCapture();
        if (pressed is not null && new Rect(card.RenderSize).Contains(e.GetPosition(card)))
        {
            CopyRequested?.Invoke(this, pressed.Value.Card);
        }
    }

    private void OnCardCaptureLost(object sender, MouseEventArgs e) => _pressed = null;

    private void OnCardDragged(object sender, MouseEventArgs e)
    {
        if (_pressed is not { } pressed)
        {
            return;
        }

        var distance = e.GetPosition(this) - pressed.Start;
        if (Math.Abs(distance.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(distance.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        ((UIElement)sender).ReleaseMouseCapture();
        var data = ClipData.Write(pressed.Card.Clip);
        data.SetData(FileDropTarget.OwnFormat, true);
        DragDrop.DoDragDrop(this, data, DragDropEffects.Copy | DragDropEffects.Link);
    }

    private void OnPinned(object sender, RoutedEventArgs e) => _history.TogglePin(CardOf(sender).Clip.Id);

    private void OnRemoved(object sender, RoutedEventArgs e) => _history.Remove(CardOf(sender).Clip.Id);
}
