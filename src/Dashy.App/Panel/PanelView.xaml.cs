using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Dashy.Core.Notch;

namespace Dashy.App.Panel;

/// <summary>The open notch: clock and module icons on the left, the chosen module on the right.</summary>
internal sealed partial class PanelView : UserControl
{
    private readonly Dictionary<ModuleKind, (INotchModule Module, RadioButton Tab)> _modules = [];
    private ModuleKind? _shown;
    private UIElement? _cover;

    public PanelView()
    {
        InitializeComponent();
        PreviewMouseDown += (_, _) => Mascot.Wake();
        PreviewKeyDown += (_, _) => Mascot.Wake();
        if (TryFindResource("ThinScrollBar") is Style style)
        {
            Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), style);
        }
    }

    /// <summary>The module in view. Null when there is none.</summary>
    public ModuleKind? Shown => _shown;

    public void Add(INotchModule module)
    {
        var tab = new RadioButton { Content = module.Icon ?? (object)module.Glyph, ToolTip = module.Name };
        tab.SetResourceReference(StyleProperty, "ModuleTab");
        AutomationProperties.SetName(tab, module.Name);
        tab.Checked += (_, _) => Display(module.Kind);
        if (module.Kind == ModuleKind.Calendar)
        {
            tab.Click += (_, _) => React(MascotMood.Calendar);
        }

        _modules.Add(module.Kind, (module, tab));
        Tabs.Children.Add(tab);
        Refresh();
    }

    /// <summary>Shows a module, unless it is not available.</summary>
    public void Select(ModuleKind kind)
    {
        if (_modules.TryGetValue(kind, out var entry) && entry.Module.IsAvailable)
        {
            entry.Tab.IsChecked = true;
        }
    }

    /// <summary>Updates which modules are available, leaving one that is gone.</summary>
    public void Refresh()
    {
        foreach (var (module, tab) in _modules.Values)
        {
            tab.Visibility = module.IsAvailable ? Visibility.Visible : Visibility.Collapsed;
        }

        if (_shown is { } shown && _modules[shown].Module.IsAvailable)
        {
            return;
        }

        if (_shown is { } gone)
        {
            _modules[gone].Tab.IsChecked = false;
        }

        Display(null);
        if (_modules.Values.FirstOrDefault(m => m.Module.IsAvailable).Tab is { } first)
        {
            first.IsChecked = true;
        }
    }

    /// <summary>Shows the face for what is going on now.</summary>
    /// <param name="own">What the notch itself asks for, besides the modules.</param>
    public void ShowMood(MascotMood? own) =>
        Mascot.Show(_cover is not null ? MascotMood.Updating : MascotMoods.Choose([.. _modules.Values.Select(m => m.Module.Mood).Append(own).OfType<MascotMood>()]));

    /// <summary>Shows a face for a moment.</summary>
    public void React(MascotMood mood)
    {
        if (_cover is null)
        {
            Mascot.React(mood);
        }
    }

    /// <summary>Shows only this, with every module out of reach. Null brings them back as they were.</summary>
    public void Cover(UIElement? view)
    {
        _cover = view;
        Tabs.Visibility = view is null ? Visibility.Visible : Visibility.Hidden; // Its width keeps the mascot in place.
        Display(_shown);
    }

    public void ShowTime(DateTime now)
    {
        ClockText.Text = now.ToString("t", CultureInfo.CurrentCulture);
        DateText.Text = now.ToString("ddd, MMM d", Strings.Culture);
    }

    private void Display(ModuleKind? kind)
    {
        _shown = kind;
        ModuleArea.Content = _cover ?? (kind is { } k ? _modules[k].Module.View : null);
        EmptyText.Visibility = kind is null && _cover is null ? Visibility.Visible : Visibility.Collapsed;
    }
}
