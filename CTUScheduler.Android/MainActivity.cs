using AndroidX.Core.View;
using Avalonia.Android;
using AndroidBundle = global::Android.OS.Bundle;
using AndroidConfigChanges = global::Android.Content.PM.ConfigChanges;
using AndroidSoftInput = global::Android.Views.SoftInput;

namespace CTUScheduler.Android;

[global::Android.App.Activity(
    Label = "CTU Scheduler",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@mipmap/ic_launcher",
    MainLauncher = true,
    WindowSoftInputMode = AndroidSoftInput.AdjustResize,
    ConfigurationChanges = AndroidConfigChanges.Orientation
        | AndroidConfigChanges.ScreenSize
        | AndroidConfigChanges.UiMode
        | AndroidConfigChanges.ScreenLayout
        | AndroidConfigChanges.SmallestScreenSize)]
public class MainActivity : AvaloniaMainActivity
{
    protected override void OnCreate(AndroidBundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        if (Window is not null)
        {
            WindowCompat.SetDecorFitsSystemWindows(Window, false);
        }
    }
}
