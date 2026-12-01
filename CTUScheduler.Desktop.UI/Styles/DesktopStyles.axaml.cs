using Avalonia.Markup.Xaml;
using AvaloniaStyles = Avalonia.Styling.Styles;

namespace CTUScheduler.Desktop.UI.Styles;

public class DesktopStyles : AvaloniaStyles
{
    public DesktopStyles()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
