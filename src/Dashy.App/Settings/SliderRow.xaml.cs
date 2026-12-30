using System.Globalization;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Dashy.App.Settings;

/// <summary>A number the user drags, with its name and value.</summary>
internal sealed partial class SliderRow : UserControl
{
    private string _format = "{0}";

    public SliderRow() => InitializeComponent();

    /// <param name="format">How the value reads, such as "{0} s".</param>
    public void Set(string label, string format, int smallest, int largest, int step, int value, Action<int> changed)
    {
        _format = format;
        LabelText.Text = label;
        AutomationProperties.SetName(Bar, label);
        (Bar.Minimum, Bar.Maximum, Bar.TickFrequency, Bar.SmallChange, Bar.LargeChange, Bar.Value) = (smallest, largest, step, step, step, value);
        ShowValue();
        Bar.ValueChanged += (_, _) =>
        {
            ShowValue();
            changed((int)Bar.Value);
        };
    }

    public void Show(int value) => Bar.Value = value;

    private void ShowValue() => ValueText.Text = string.Format(CultureInfo.InvariantCulture, _format, (int)Bar.Value);
}
