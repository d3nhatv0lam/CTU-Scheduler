using Avalonia.Markup.Xaml;
using AvaloniaStyles = Avalonia.Styling.Styles;

namespace CTUScheduler.Mobile.UI.Styles;

public class MobileAndroidStyles : AvaloniaStyles
{
    public MobileAndroidStyles()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
