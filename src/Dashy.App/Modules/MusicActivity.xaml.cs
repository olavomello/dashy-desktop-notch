using System.Windows.Controls;
using System.Windows.Media;

namespace Dashy.App.Modules;

internal sealed partial class MusicActivity : UserControl
{
    public MusicActivity() => InitializeComponent();

    public void Show(ImageSource? cover) =>
        Cover.Background = cover is null ? null : new ImageBrush(cover) { Stretch = Stretch.UniformToFill };
}
