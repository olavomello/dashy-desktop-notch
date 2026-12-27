using System.Windows.Controls;

namespace Dashy.App.Modules;

internal sealed partial class CalendarActivity : UserControl
{
    public CalendarActivity() => InitializeComponent();

    public void Show(string title, string countdown) => (TitleText.Text, CountdownText.Text) = (title, countdown);
}
